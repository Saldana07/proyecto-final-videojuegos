using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Estilo visual del juego (arte, Héctor): PBR estilizado parecido a Fortnite.
//  · Sol cálido y cielo azul: las sombras quedan azuladas, nunca grises ni negras.
//  · Posproceso: tonemapping ACES, colores más vivos, bloom suave y sombras frías.
//  · Personajes (protagonista, estudiantes, aliados y globo) con el shader NoTeMeColes/PersonajeEstilizado:
//    colores vivos, luz suave, sombra cálida (bajo el techo) y contorno iluminado. Todos usan los
//    mismos valores (los del shader), así se ven iguales.
// Todo se aplica al empezar, sobre una copia del perfil del Volume: los assets no se modifican.
// El PartidaManager lo agrega solo.
public class EstiloVisual : MonoBehaviour
{
    [Header("Sol")]
    public Color colorSol = new Color(1f, 0.957f, 0.84f);          // #FFF4D6
    public float intensidadSol = 2.2f;

    [Header("Cielo (luz ambiental)")]
    public Color cieloArriba = new Color(0.42f, 0.58f, 0.86f);
    public Color cieloHorizonte = new Color(0.58f, 0.72f, 0.84f);
    public Color cieloSuelo = new Color(0.30f, 0.31f, 0.45f);

    [Header("Posproceso")]
    [Range(-100f, 100f)] public float saturacion = 18f;
    [Range(-100f, 100f)] public float contraste = 8f;
    public float exposicion = 0.2f;
    public float umbralBloom = 1.1f;
    public float intensidadBloom = 0.25f;
    [Tooltip("Tinte de las zonas oscuras (x, y, z = RGB).")]
    public Vector4 tinteSombras = new Vector4(0.9f, 0.95f, 1.15f, 0f);

    [Header("Estudiantes")]
    public bool estilizarEstudiantes = true;

    public const string RecursoShader = "Estilo/PersonajeEstilizado";
    static readonly int IdPisoY = Shader.PropertyToID("_NTMC_PisoY");
    static Shader shader;
    static Material materialEstudiante;
    static readonly Dictionary<Color, Material> porColor = new Dictionary<Color, Material>();

    readonly HashSet<Estudiante> estilizados = new HashSet<Estudiante>();
    Transform jugador;
    float proxima;

    void Start()
    {
        var j = FindAnyObjectByType<JugadorIsometrico>();
        jugador = j != null ? j.transform : null;
        Shader.SetGlobalFloat(IdPisoY, jugador != null ? jugador.position.y : 0f);
        AplicarLuz();
        AplicarPosproceso();
    }

    void Update()
    {
        if (Time.unscaledTime < proxima) return;
        proxima = Time.unscaledTime + 0.5f;
        if (jugador != null) Shader.SetGlobalFloat(IdPisoY, jugador.position.y);
        if (!estilizarEstudiantes) return;
        // Los estudiantes aparecen durante la partida: se revisan dos veces por segundo.
        var mat = MaterialEstudiante();
        if (mat == null) return;
        estilizados.RemoveWhere(e => e == null);
        foreach (var e in FindObjectsByType<Estudiante>())
        {
            if (e == null || e.cuerpo == null || !estilizados.Add(e)) continue;
            e.cuerpo.sharedMaterial = mat;   // el color de la facultad llega por MaterialPropertyBlock (_BaseColor)
        }
    }

    // =============================== Luz ===============================

    void AplicarLuz()
    {
        Light sol = RenderSettings.sun;
        if (sol == null)
            foreach (var l in FindObjectsByType<Light>())
                if (l.type == LightType.Directional) { sol = l; break; }
        if (sol != null)
        {
            sol.color = colorSol;
            sol.intensity = intensidadSol;
            sol.shadows = LightShadows.Soft;
        }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = cieloArriba;
        RenderSettings.ambientEquatorColor = cieloHorizonte;
        RenderSettings.ambientGroundColor = cieloSuelo;
        RenderSettings.ambientIntensity = 1f;
    }

    // =============================== Posproceso ===============================

    void AplicarPosproceso()
    {
        var cam = Camera.main;
        if (cam != null && cam.TryGetComponent(out UniversalAdditionalCameraData datos)) datos.renderPostProcessing = true;

        Volume volumen = null;
        foreach (var v in FindObjectsByType<Volume>()) if (v.isGlobal) { volumen = v; break; }
        if (volumen == null)
        {
            volumen = new GameObject("Volumen (estilo)").AddComponent<Volume>();
            volumen.isGlobal = true;
            volumen.sharedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        }
        VolumeProfile perfil = volumen.profile;   // copia en memoria: el asset no cambia

        Obtener<Tonemapping>(perfil).mode.Override(TonemappingMode.ACES);

        var bloom = Obtener<Bloom>(perfil);
        bloom.threshold.Override(umbralBloom);
        bloom.intensity.Override(intensidadBloom);
        bloom.scatter.Override(0.6f);

        var color = Obtener<ColorAdjustments>(perfil);
        color.saturation.Override(saturacion);
        color.contrast.Override(contraste);
        color.postExposure.Override(exposicion);

        Obtener<ShadowsMidtonesHighlights>(perfil).shadows.Override(tinteSombras);

        if (perfil.TryGet(out Vignette vineta)) vineta.intensity.Override(Mathf.Min(vineta.intensity.value, 0.15f));
    }

    static T Obtener<T>(VolumeProfile perfil) where T : VolumeComponent
    {
        if (!perfil.TryGet(out T c)) c = perfil.Add<T>(true);
        c.active = true;
        return c;
    }

    // =============================== Materiales ===============================

    public static Shader ShaderEstilo
    {
        get
        {
            if (shader == null) shader = Resources.Load<Shader>(RecursoShader);
            if (shader == null || !shader.isSupported) shader = Shader.Find("Universal Render Pipeline/Lit");
            return shader;
        }
    }

    // Material del estilo con una textura (el protagonista).
    public static Material MaterialPersonaje(Texture textura, string nombre)
    {
        if (ShaderEstilo == null) return null;
        var m = new Material(ShaderEstilo) { name = $"{nombre} (estilo)" };
        if (textura != null) m.SetTexture("_BaseMap", textura);
        m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);   // si cayó en URP/Lit
        return m;
    }

    // Material del estilo de un solo color (aliados y figuras simples).
    public static Material MaterialColor(Color color)
    {
        if (porColor.TryGetValue(color, out var m) && m != null) return m;
        m = MaterialPersonaje(null, "Color");
        if (m == null) return null;
        m.SetColor("_BaseColor", color);
        porColor[color] = m;
        return m;
    }

    static Material MaterialEstudiante()
    {
        if (materialEstudiante != null) return materialEstudiante;
        materialEstudiante = MaterialPersonaje(null, "Estudiante");
        if (materialEstudiante != null && materialEstudiante.HasProperty("_Saturacion")) materialEstudiante.SetFloat("_Saturacion", 1.1f);
        return materialEstudiante;
    }
}
