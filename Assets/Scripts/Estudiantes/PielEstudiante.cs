using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

// Apariencia de los estudiantes (Saldaña). Al aparecer, cada estudiante puede tomar al azar uno de
// los modelos 3D de Resources/Estudiantes/Skins. Todos usan modelo; la cápsula solo se ve si
// no hay ningún modelo en esa carpeta. Para agregar un diseño nuevo basta con poner su FBX
// de Mixamo ("With Skin") en esa carpeta: entra solo al sorteo.
// Las animaciones (Resources/Estudiantes/Animaciones: Quieto y Caminar, rig Humanoid) sirven para
// todos los diseños. Se mezclan en código según qué tan rápido se mueve, como AnimacionJugador.
// La agrega Estudiante en su Awake.
public class PielEstudiante : MonoBehaviour
{
    const string CarpetaSkins = "Estudiantes/Skins";
    const string CarpetaAnimaciones = "Estudiantes/Animaciones";

    [Tooltip("Altura del modelo en metros (la cápsula mide 1,8).")]
    public float altura = 1.75f;
    [Tooltip("Velocidad (m/s) a la que la animación de caminar no patina.")]
    public float velocidadCaminar = 1.5f;

    // Se cargan una vez para todos los estudiantes.
    static GameObject[] skins;
    static AnimationClip quieto, caminar;
    static readonly Dictionary<Texture, Material> materiales = new Dictionary<Texture, Material>();
    static readonly Dictionary<string, Texture[]> variantesPorDiseno = new Dictionary<string, Texture[]>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstaticos()
    {
        skins = null;
        quieto = null;
        caminar = null;
        materiales.Clear();
        variantesPorDiseno.Clear();
    }

    Estudiante estudiante;
    Renderer[] renderers;
    PlayableGraph grafo;
    AnimationMixerPlayable mezcla;
    AnimationClipPlayable pQuieto, pCaminar;
    Vector3 posAnterior;
    float rapidez, tQuieto, fasePaso;

    // Pies en el piso: después de animar se mide el pie más bajo y se sube o baja el modelo
    // hasta que toque el suelo real (raycast), así no flota ni se hunde en ninguna parte.
    Transform modelo;
    Vector3 baseModelo;
    Transform[] pies;
    float suela, ajusteY;
    static readonly RaycastHit[] golpes = new RaycastHit[8];

    void Start()
    {
        estudiante = GetComponent<Estudiante>();
        CargarRecursos();
        if (skins.Length == 0) { enabled = false; return; }

        var prefab = ElegirDiseno();
        var go = Instantiate(prefab, transform);
        go.name = "Modelo";
        foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);

        renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) { Destroy(go); enabled = false; return; }

        // Escala a la altura de una persona, con los pies en el piso y centrado.
        Bounds b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        float escala = altura / Mathf.Max(0.001f, b.size.y);
        go.transform.localScale *= escala;
        Vector3 bajo = transform.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z));
        go.transform.localPosition -= bajo * escala;

        var mats = MaterialesDe(prefab, renderers);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (mats[i] != null) renderers[i].sharedMaterial = mats[i];
            renderers[i].shadowCastingMode = ShadowCastingMode.On;
            if (renderers[i] is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
        }
        if (estudiante != null) estudiante.UsarPiel(renderers);

        modelo = go.transform;
        baseModelo = modelo.localPosition;
        IniciarAnimacion(go);
        posAnterior = transform.position;
    }

    // Los de Deportes salen con el diseño "Deportista" (ropa deportiva: así se reconocen);
    // los demás, con cualquiera de los otros diseños.
    GameObject ElegirDiseno()
    {
        bool deportes = estudiante != null && estudiante.facultad != null && estudiante.facultad.nombre == "Deportes";
        var lista = new List<GameObject>();
        foreach (var s in skins)
            if ((s.name == "Deportista") == deportes) lista.Add(s);
        if (lista.Count == 0) lista.AddRange(skins);
        return lista[Random.Range(0, lista.Count)];
    }

    static void CargarRecursos()
    {
        if (skins != null) return;
        var lista = new List<GameObject>();
        foreach (var g in Resources.LoadAll<GameObject>(CarpetaSkins))
            if (g != null && g.transform.parent == null && g.GetComponentInChildren<Renderer>() != null) lista.Add(g);
        skins = lista.ToArray();
        quieto = Cargar(CarpetaAnimaciones + "/Quieto");
        caminar = Cargar(CarpetaAnimaciones + "/Caminar");
    }

    static AnimationClip Cargar(string ruta)
    {
        foreach (var c in Resources.LoadAll<AnimationClip>(ruta))
            if (c != null && !c.name.StartsWith("__preview__")) return c;
        return null;
    }

    // Material del estilo del juego (EstiloVisual) con la textura de cada parte del modelo.
    // Si el diseño tiene texturas en Skins/Texturas/<diseño> (variantes de color de ropa),
    // cada estudiante toma una al azar: así no salen todos vestidos igual.
    static Material[] MaterialesDe(GameObject prefab, Renderer[] rs)
    {
        var variantes = Variantes(prefab.name);
        Texture variante = variantes.Length > 0 ? variantes[Random.Range(0, variantes.Length)] : null;
        var m = new Material[rs.Length];
        for (int i = 0; i < rs.Length; i++)
        {
            var original = rs[i].sharedMaterial;
            Texture tex = variante;
            if (tex == null && original != null)
                tex = original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap") : original.mainTexture;
            if (tex == null && original != null && original.HasProperty("_MainTex")) tex = original.GetTexture("_MainTex");
            m[i] = MaterialCon(tex, prefab.name) ?? original;
        }
        return m;
    }

    static Texture[] Variantes(string diseno)
    {
        if (variantesPorDiseno.TryGetValue(diseno, out var v)) return v;
        var lista = new List<Texture>();
        foreach (var t in Resources.LoadAll<Texture2D>(CarpetaSkins + "/Texturas/" + diseno))
            if (t != null) lista.Add(t);
        v = lista.ToArray();
        variantesPorDiseno[diseno] = v;
        return v;
    }

    // Un material por textura, compartido por todos los que usan esa variante.
    static Material MaterialCon(Texture tex, string nombre)
    {
        if (tex == null) return null;
        if (materiales.TryGetValue(tex, out var m) && m != null) return m;
        m = EstiloVisual.MaterialPersonaje(tex, nombre);
        if (m != null)
        {
            // La fila está bajo el techo: ahí solo los ilumina el cielo, que en el estilo es azul
            // y el shader además tiñe la sombra de azul. Para los estudiantes se compensa con una
            // sombra cálida, así se ve el color real de la ropa y la piel.
            Poner(m, "_ColorSombra", new Color(1.45f, 1.15f, 0.88f));
            Poner(m, "_TintePies", Color.white);
            Poner(m, "_ColorContorno", new Color(1f, 0.97f, 0.92f));
            if (m.HasProperty("_IntensidadContorno")) m.SetFloat("_IntensidadContorno", 0.2f);
            if (m.HasProperty("_Brillo")) m.SetFloat("_Brillo", 1.15f);
        }
        materiales[tex] = m;
        return m;
    }

    static void Poner(Material m, string propiedad, Color c)
    {
        if (m.HasProperty(propiedad)) m.SetColor(propiedad, c);
    }

    void IniciarAnimacion(GameObject go)
    {
        var animator = go.GetComponent<Animator>();
        if (animator == null || animator.avatar == null || quieto == null) return;
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        grafo = PlayableGraph.Create("Estudiante");
        grafo.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        mezcla = AnimationMixerPlayable.Create(grafo, 2);
        pQuieto = Clip(quieto, 0);
        if (caminar != null) pCaminar = Clip(caminar, 1);
        mezcla.SetInputWeight(0, 1f);
        AnimationPlayableOutput.Create(grafo, "Animación", animator).SetSourcePlayable(mezcla);
        grafo.Play();

        // Distancia del hueso del pie a la suela, medida en la pose original (pies en el origen).
        var lista = new List<Transform>();
        foreach (var hueso in new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightToes })
        {
            var t = animator.GetBoneTransform(hueso);
            if (t != null) lista.Add(t);
        }
        pies = lista.ToArray();
        if (pies.Length > 0) suela = PieMasBajo() - transform.position.y;

        // Cada uno empieza en un momento distinto: así la fila no respira al unísono.
        tQuieto = Random.value * quieto.length;
        fasePaso = Random.value;
    }

    AnimationClipPlayable Clip(AnimationClip clip, int entrada)
    {
        var p = AnimationClipPlayable.Create(grafo, clip);
        p.SetSpeed(0);   // el tiempo lo ponemos a mano con SetTime
        p.SetApplyFootIK(false);
        grafo.Connect(p, 0, mezcla, entrada);
        mezcla.SetInputWeight(entrada, 0f);
        return p;
    }

    void LateUpdate()
    {
        if (!grafo.IsValid()) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // Rapidez por cuánto se movió (sirve igual con NavMeshAgent o moviéndolo a mano en la fila).
        Vector3 d = transform.position - posAnterior;
        d.y = 0f;
        posAnterior = transform.position;
        rapidez = Mathf.MoveTowards(rapidez, d.magnitude / dt, dt * 10f);

        // Si nadie lo ve no hace falta calcular la pose.
        bool visible = false;
        foreach (var r in renderers) if (r != null && r.isVisible) { visible = true; break; }
        if (!visible) return;

        float aCaminar = caminar != null ? Mathf.InverseLerp(0.1f, velocidadCaminar, rapidez) : 0f;
        mezcla.SetInputWeight(0, 1f - aCaminar);
        tQuieto = Mathf.Repeat(tQuieto + dt, quieto.length);
        pQuieto.SetTime(tQuieto);
        if (caminar != null)
        {
            mezcla.SetInputWeight(1, aCaminar);
            float ritmo = Mathf.Clamp(rapidez / velocidadCaminar, 0.6f, 2f);
            fasePaso = Mathf.Repeat(fasePaso + dt * ritmo / caminar.length, 1f);
            pCaminar.SetTime(fasePaso * caminar.length);
        }
        grafo.Evaluate(0f);
        PisarElSuelo(dt);
    }

    float PieMasBajo()
    {
        float y = float.MaxValue;
        foreach (var p in pies) if (p != null && p.position.y < y) y = p.position.y;
        return y;
    }

    void PisarElSuelo(float dt)
    {
        if (pies == null || pies.Length == 0 || modelo == null) return;
        float error = AlturaSuelo() - (PieMasBajo() - suela);
        ajusteY = Mathf.Clamp(ajusteY + error * (1f - Mathf.Exp(-15f * dt)), -0.4f, 0.4f);
        modelo.localPosition = baseModelo + Vector3.up * ajusteY;
    }

    // Altura del piso debajo del estudiante (sin contar a otros estudiantes ni al jugador).
    float AlturaSuelo()
    {
        Vector3 origen = transform.position + Vector3.up * 0.6f;
        int n = Physics.RaycastNonAlloc(origen, Vector3.down, golpes, 1.5f, ~0, QueryTriggerInteraction.Ignore);
        float mejor = float.MinValue;
        for (int i = 0; i < n; i++)
        {
            var c = golpes[i].collider;
            if (c.attachedRigidbody != null || c.GetComponentInParent<Estudiante>() != null) continue;
            if (golpes[i].point.y > mejor) mejor = golpes[i].point.y;
        }
        return mejor > float.MinValue ? mejor : transform.position.y;
    }

    void OnDestroy()
    {
        if (grafo.IsValid()) grafo.Destroy();
    }
}
