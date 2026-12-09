// Estilo de "¡No te me colés!" (arte, Héctor): PBR estilizado al estilo Fortnite para personajes.
//  · Colores más vivos (saturación) y sin negros ni blancos puros.
//  · Degradado vertical opcional en los pies (_TintePies; blanco = apagado).
//  · Luz del sol suave (envuelta). La sombra se compensa con un tono cálido: la fila está bajo el
//    techo y ahí solo ilumina el cielo (azul en el estilo); así se ve el color real de ropa y piel.
//  · Contorno iluminado (Fresnel / rim light) cálido y suave que despega la silueta del fondo.
// Solo usa la luz principal (el sol); proyecta y recibe sombras.
// Los valores por defecto son los que ajustó Saldaña viendo el juego: los usan TODOS los personajes
// (protagonista, estudiantes, aliados, globo). Para retocar el look, cambiarlos aquí y solo aquí.
Shader "NoTeMeColes/PersonajeEstilizado"
{
    Properties
    {
        [MainTexture] _BaseMap ("Textura", 2D) = "white" {}
        [MainColor] _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Saturacion ("Saturación", Range(0, 2)) = 1.25
        _Brillo ("Brillo de la textura", Range(0.5, 2)) = 1.15
        _TintePies ("Tinte de los pies", Color) = (1, 1, 1, 1)
        _AlturaDegradado ("Altura del degradado (m)", Float) = 1.7
        _Envoltura ("Suavidad de la luz", Range(0, 1)) = 0.45
        _ColorSombra ("Color de la sombra", Color) = (1.45, 1.15, 0.88, 1)
        _Especular ("Brillo especular", Range(0, 1)) = 0.12
        _ColorContorno ("Color del contorno", Color) = (1, 0.97, 0.92, 1)
        _PotenciaContorno ("Potencia del contorno", Range(1, 10)) = 3.5
        _IntensidadContorno ("Intensidad del contorno", Range(0, 2)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Saturacion;
            half _Brillo;
            half4 _TintePies;
            float _AlturaDegradado;
            half _Envoltura;
            half4 _ColorSombra;
            half _Especular;
            half4 _ColorContorno;
            half _PotenciaContorno;
            half _IntensidadContorno;
        CBUFFER_END

        // Altura del piso de la plazoleta (la pone EstiloVisual.cs).
        float _NTMC_PisoY;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;

                // Colores vivos, pero entre 4 % y 90 % para que la luz tenga margen.
                half lum = dot(albedo, half3(0.2126h, 0.7152h, 0.0722h));
                albedo = clamp(lerp(lum.xxx, albedo, _Saturacion) * _Brillo, 0.04h, 0.9h);

                // Degradado vertical: los pies más fríos y oscuros.
                half alto = saturate((i.positionWS.y - _NTMC_PisoY) / max(0.1, _AlturaDegradado));
                albedo *= lerp(_TintePies.rgb, half3(1, 1, 1), smoothstep(0.0h, 0.6h, alto));

                float3 n = normalize(i.normalWS);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light sol = GetMainLight(TransformWorldToShadowCoord(i.positionWS));

                // Luz envuelta: la transición de luz a sombra es amplia y suave.
                half ndl = dot(n, sol.direction);
                half envuelta = saturate((ndl + _Envoltura) / (1.0h + _Envoltura));
                half luz = envuelta * sol.shadowAttenuation * sol.distanceAttenuation;

                // Lo que no ilumina el sol lo ilumina el cielo, teñido de azul.
                half3 cielo = SampleSH(n) * lerp(_ColorSombra.rgb, half3(1, 1, 1), luz);
                half3 color = albedo * (sol.color * luz + cielo);

                // Brillo suave (nada de puntos blancos de plástico).
                float3 h = SafeNormalize(sol.direction + v);
                color += sol.color * pow(saturate(dot(n, h)), 24.0) * _Especular * luz;

                // Contorno iluminado, más fuerte en la parte de arriba.
                half fresnel = pow(1.0h - saturate(dot(n, v)), _PotenciaContorno);
                half arriba = 0.6h + 0.4h * saturate(n.y);
                color += _ColorContorno.rgb * fresnel * _IntensidadContorno * arriba;

                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex VertSombra
            #pragma fragment FragSombra
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct AttributesSombra
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 VertSombra(AttributesSombra i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 p = TransformObjectToWorld(i.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(i.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 dir = normalize(_LightPosition - p);
            #else
                float3 dir = _LightDirection;
            #endif
                float4 c = TransformWorldToHClip(ApplyShadowBias(p, n, dir));
            #if UNITY_REVERSED_Z
                c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
            #else
                c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                return c;
            }

            half4 FragSombra() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex VertProfundidad
            #pragma fragment FragProfundidad
            #pragma multi_compile_instancing

            struct AttributesProfundidad
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 VertProfundidad(AttributesProfundidad i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                return TransformObjectToHClip(i.positionOS.xyz);
            }

            half FragProfundidad() : SV_Target { return 0; }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
