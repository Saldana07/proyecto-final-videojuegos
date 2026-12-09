using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Animaciones del protagonista (arte, Héctor), hechas con Mixamo: quieto, caminar y correr en
// cuatro direcciones, lanzar (globos de agua) y gritar (grito y silbato; completa cuando
// la fila te saca). Se mezclan en código con un PlayableGraph, sin Animator Controller:
//  · Capa 0: quieto → caminar → correr según la velocidad, y adelante/atrás/izquierda/derecha
//    según hacia dónde se mueve respecto a donde apunta (el personaje siempre mira al cursor).
//    Si falta una dirección: atrás usa la de adelante en reversa y los lados usan la de adelante.
//  · Capa 1: la acción de la herramienta, solo de la cintura para arriba, así sigue caminando.
// La agrega ModeloJugador cuando encuentra el modelo con esqueleto.
public class AnimacionJugador : MonoBehaviour
{
    [Tooltip("Velocidad (m/s) a la que la animación de caminar no patina.")]
    public float velocidadCaminar = 1.5f;
    [Tooltip("Velocidad (m/s) a la que la animación de correr no patina (el jugador va a 4).")]
    public float velocidadCorrer = 4f;

    [Header("Acciones (segundos dentro de cada animación)")]
    [Tooltip("Desde el impulso hacia atrás; suelta el globo a los 0,8 s del clip (0,25 s después del clic).")]
    public float lanzarDesde = 0.35f;
    public float lanzarVelocidad = 1.8f;
    [Tooltip("La animación de gritar empieza agachado y termina sentado: aquí está de pie.")]
    public float gritarDesde = 0.9f;
    public float gritarHasta = 2.6f;
    public float gritarVelocidad = 1.3f;

    JugadorIsometrico jugador;
    CinturonHerramientas cinturon;
    PartidaManager partida;

    PlayableGraph grafo;
    AnimationLayerMixerPlayable capas;
    AnimationMixerPlayable locomocion, acciones;
    AnimationClipPlayable pQuieto, pLanzar, pGritar;
    AnimationClip quieto, lanzar, gritar;

    // Una dirección de caminar o correr: su animación y si se reproduce en reversa (atrás sin animación propia).
    class Direccion { public AnimationClip clip; public bool reversa; public AnimationClipPlayable p; public int entrada; }
    static readonly string[] Lados = { "", "Atras", "Izquierda", "Derecha" };   // adelante, atrás, izquierda, derecha
    readonly Direccion[] caminar = new Direccion[4];
    readonly Direccion[] correr = new Direccion[4];
    readonly float[] pesoLado = new float[4];
    Vector2 dirSuave = Vector2.up;
    AvatarMask mascaraArriba, mascaraTodo;

    float tQuieto, fasePaso, rapidez;
    // Acción en curso
    AnimationClipPlayable pAccion;
    float accionT, accionHasta, accionVel, pesoAccion;
    bool enAccion, sostener;

    // false si faltan las animaciones básicas (ModeloJugador sigue con el balanceo).
    public bool Iniciar(JugadorIsometrico j, string carpeta)
    {
        jugador = j;
        quieto = Cargar(carpeta + "/Quieto");
        lanzar = Cargar(carpeta + "/Lanzar");
        gritar = Cargar(carpeta + "/Gritar");
        bool hayCaminar = Direcciones(carpeta + "/Caminar", caminar);
        bool hayCorrer = Direcciones(carpeta + "/Correr", correr);
        if (quieto == null || !hayCaminar || !hayCorrer)
        {
            Debug.LogWarning($"AnimacionJugador: faltan Quieto, Caminar o Correr en Resources/{carpeta}.", this);
            return false;
        }

        var animator = GetComponent<Animator>();
        if (animator == null) animator = gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // El tiempo lo damos nosotros: así respira en la intro y se mueve en la derrota (timeScale 0).
        grafo = PlayableGraph.Create("Protagonista");
        grafo.SetTimeUpdateMode(DirectorUpdateMode.Manual);

        // Entradas: 0 quieto, 1–4 caminar (adelante, atrás, izquierda, derecha), 5–8 correr.
        locomocion = AnimationMixerPlayable.Create(grafo, 9);
        pQuieto = Clip(quieto, locomocion, 0);
        for (int i = 0; i < 4; i++)
        {
            caminar[i].entrada = 1 + i;
            caminar[i].p = Clip(caminar[i].clip, locomocion, caminar[i].entrada);
            correr[i].entrada = 5 + i;
            correr[i].p = Clip(correr[i].clip, locomocion, correr[i].entrada);
        }

        acciones = AnimationMixerPlayable.Create(grafo, 2);
        if (lanzar != null) pLanzar = Clip(lanzar, acciones, 0);
        if (gritar != null) pGritar = Clip(gritar, acciones, 1);

        capas = AnimationLayerMixerPlayable.Create(grafo, 2);
        grafo.Connect(locomocion, 0, capas, 0);
        grafo.Connect(acciones, 0, capas, 1);
        capas.SetInputWeight(0, 1f);
        capas.SetInputWeight(1, 0f);

        mascaraArriba = Mascara(true);
        mascaraTodo = Mascara(false);
        capas.SetLayerMaskFromAvatarMask(1, mascaraArriba);

        AnimationPlayableOutput.Create(grafo, "Animación", animator).SetSourcePlayable(capas);
        grafo.Play();

        cinturon = j.GetComponent<CinturonHerramientas>();
        if (cinturon != null) cinturon.UsoIntentado += AlUsar;
        partida = PartidaManager.Instancia;
        if (partida != null) partida.EstadoCambiado += AlEstado;
        return true;
    }

    void OnDestroy()
    {
        if (cinturon != null) cinturon.UsoIntentado -= AlUsar;
        if (partida != null) partida.EstadoCambiado -= AlEstado;
        if (grafo.IsValid()) grafo.Destroy();
    }

    // =============================== Cada cuadro ===============================

    void LateUpdate()
    {
        if (!grafo.IsValid()) return;
        float dt = DeltaTiempo();

        // Locomoción: quieto → caminar → correr.
        Vector3 v = jugador != null && Jugando ? jugador.Velocidad : Vector3.zero;
        v.y = 0f;
        rapidez = Mathf.MoveTowards(rapidez, v.magnitude, dt * 12f);
        float aCaminar = Mathf.InverseLerp(0.1f, velocidadCaminar, rapidez);
        float aCorrer = Mathf.InverseLerp(velocidadCaminar, velocidadCorrer, rapidez);
        locomocion.SetInputWeight(0, 1f - aCaminar);

        // Dirección respecto a donde mira el jugador (x = derecha, y = adelante), suavizada.
        if (v.sqrMagnitude > 0.01f && jugador != null)
        {
            Vector3 local = jugador.transform.InverseTransformDirection(v.normalized);
            dirSuave = Vector2.Lerp(dirSuave, new Vector2(local.x, local.z), 1f - Mathf.Exp(-12f * dt));
        }
        Vector2 d = dirSuave.sqrMagnitude > 0.0001f ? dirSuave.normalized : Vector2.up;
        pesoLado[0] = Mathf.Max(0f, d.y);
        pesoLado[1] = Mathf.Max(0f, -d.y);
        pesoLado[2] = Mathf.Max(0f, -d.x);
        pesoLado[3] = Mathf.Max(0f, d.x);
        float suma = pesoLado[0] + pesoLado[1] + pesoLado[2] + pesoLado[3];
        for (int i = 0; i < 4; i++) pesoLado[i] /= suma;

        // Una sola fase para todas: los pies no se cruzan al mezclar direcciones ni velocidades.
        float ciclosCaminar = 0f, ciclosCorrer = 0f;
        for (int i = 0; i < 4; i++)
        {
            ciclosCaminar += pesoLado[i] / caminar[i].clip.length;
            ciclosCorrer += pesoLado[i] / correr[i].clip.length;
        }
        float ciclos = Mathf.Lerp(ciclosCaminar, ciclosCorrer, aCorrer);
        float ritmo = Mathf.Clamp(rapidez / Mathf.Lerp(velocidadCaminar, velocidadCorrer, aCorrer), 0.6f, 1.3f);
        fasePaso = Mathf.Repeat(fasePaso + dt * ciclos * ritmo, 1f);
        for (int i = 0; i < 4; i++)
        {
            Poner(caminar[i], aCaminar * (1f - aCorrer) * pesoLado[i]);
            Poner(correr[i], aCaminar * aCorrer * pesoLado[i]);
        }
        tQuieto = Mathf.Repeat(tQuieto + dt, quieto.length);
        pQuieto.SetTime(tQuieto);

        // Acción encima (entra rápido, sale suave).
        if (enAccion)
        {
            accionT += dt * accionVel;
            if (accionT >= accionHasta)
            {
                accionT = accionHasta;
                if (!sostener) enAccion = false;
            }
            pAccion.SetTime(accionT);
        }
        pesoAccion = Mathf.MoveTowards(pesoAccion, enAccion ? 1f : 0f, dt / (enAccion ? 0.12f : 0.25f));
        capas.SetInputWeight(1, pesoAccion);

        grafo.Evaluate(0f);
    }

    void Poner(Direccion dir, float peso)
    {
        locomocion.SetInputWeight(dir.entrada, peso);
        float f = dir.reversa ? 1f - fasePaso : fasePaso;
        dir.p.SetTime(f * dir.clip.length);
    }

    bool Jugando => partida == null || partida.Estado == EstadoPartida.Jugando;

    float DeltaTiempo()
    {
        if (partida == null) return Time.deltaTime;
        switch (partida.Estado)
        {
            case EstadoPartida.Pausa: return 0f;
            case EstadoPartida.Jugando: return Time.deltaTime;
            default: return Time.unscaledDeltaTime;   // intro y resultados: el tiempo está en pausa
        }
    }

    // =============================== Acciones ===============================

    void AlUsar(Herramienta h, bool ok)
    {
        if (!ok || h == null || h.datos == null || !Jugando) return;
        switch (h.Tipo)
        {
            case TipoHerramienta.Agua:
                if (lanzar != null) Accion(pLanzar, 0, lanzarDesde, lanzar.length, lanzarVelocidad, false, mascaraArriba);
                break;
            case TipoHerramienta.Megafono:
            case TipoHerramienta.Silbato:
                if (gritar != null) Accion(pGritar, 1, gritarDesde, gritarHasta, gritarVelocidad, false, mascaraArriba);
                break;
        }
    }

    // La fila te saca: grita, se agarra la cara y se sienta derrotado.
    void AlEstado(EstadoPartida estado)
    {
        if (estado == EstadoPartida.Terminada && partida != null && partida.Derrota && gritar != null)
            Accion(pGritar, 1, gritarDesde, gritar.length, 1f, true, mascaraTodo);
    }

    void Accion(AnimationClipPlayable p, int entrada, float desde, float hasta, float velocidad, bool quedarse, AvatarMask mascara)
    {
        if (!p.IsValid()) return;
        acciones.SetInputWeight(0, entrada == 0 ? 1f : 0f);
        acciones.SetInputWeight(1, entrada == 1 ? 1f : 0f);
        capas.SetLayerMaskFromAvatarMask(1, mascara);
        pAccion = p;
        accionT = desde;
        accionHasta = Mathf.Max(desde, hasta);
        accionVel = velocidad;
        sostener = quedarse;
        enAccion = true;
    }

    // =============================== Utilidades ===============================

    AnimationClipPlayable Clip(AnimationClip clip, AnimationMixerPlayable mezcla, int entrada)
    {
        var p = AnimationClipPlayable.Create(grafo, clip);
        p.SetSpeed(0);              // el tiempo lo ponemos a mano con SetTime
        p.SetApplyFootIK(false);
        grafo.Connect(p, 0, mezcla, entrada);
        mezcla.SetInputWeight(entrada, 0f);
        return p;
    }

    // Carga Caminar, CaminarAtras, CaminarIzquierda y CaminarDerecha (o las de Correr).
    // false si no está ni la de adelante.
    static bool Direcciones(string baseRuta, Direccion[] destino)
    {
        var adelante = Cargar(baseRuta);
        if (adelante == null) return false;
        for (int i = 0; i < 4; i++)
        {
            var clip = i == 0 ? adelante : Cargar(baseRuta + Lados[i]);
            destino[i] = new Direccion { clip = clip != null ? clip : adelante, reversa = clip == null && i == 1 };
        }
        return true;
    }

    static AnimationClip Cargar(string ruta)
    {
        foreach (var c in Resources.LoadAll<AnimationClip>(ruta))
            if (c != null && !c.name.StartsWith("__preview__")) return c;
        return null;
    }

    // Máscara por huesos (rig Generic): "arriba" es desde mixamorig:Spine hacia arriba.
    AvatarMask Mascara(bool soloArriba)
    {
        var rutas = new List<string> { "" };
        var activos = new List<bool> { !soloArriba };
        Recorrer(transform, "", false, soloArriba, rutas, activos);
        var m = new AvatarMask { name = soloArriba ? "Arriba" : "Todo", transformCount = rutas.Count };
        for (int i = 0; i < rutas.Count; i++)
        {
            m.SetTransformPath(i, rutas[i]);
            m.SetTransformActive(i, activos[i]);
        }
        return m;
    }

    static void Recorrer(Transform t, string ruta, bool arriba, bool soloArriba, List<string> rutas, List<bool> activos)
    {
        foreach (Transform hijo in t)
        {
            string r = ruta.Length == 0 ? hijo.name : ruta + "/" + hijo.name;
            bool esArriba = arriba || hijo.name.EndsWith("Spine");
            rutas.Add(r);
            activos.Add(!soloArriba || esArriba);
            Recorrer(hijo, r, esArriba, soloArriba, rutas, activos);
        }
    }
}
