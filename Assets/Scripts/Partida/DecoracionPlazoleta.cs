using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Decoración de la plazoleta (Saldaña): la calle de asfalto con andenes, el bebedero de piedra,
// arbustos y matas de hierba. Los modelos están en Resources/Decoracion y sus texturas en
// Resources/Decoracion/Texturas (con el mismo nombre del material).
// Se agrega sola en la escena del juego (la que tiene Bebedero y el edificio). Para mover algo,
// cambia las posiciones de abajo: x y z en metros del mundo; la altura se busca sola en el piso.
public class DecoracionPlazoleta : MonoBehaviour
{
    const string Carpeta = "Decoracion";

    [Header("Calle (sobre el camino oscuro frente a la fila)")]
    [Tooltip("Altura de la superficie del camino.")]
    public float alturaCalle = 0.185f;
    [Tooltip("Tramos de calle: x desde, x hasta, z del centro, ancho.")]
    public Vector4[] tramos =
    {
        new Vector4(181.75f, 214.5f, 50.0f, 5.5f),
        new Vector4(214.5f, 255.25f, 50.5f, 7.5f),
    };

    [Header("Zona de juego (barrera azul): x, z")]
    public Vector2 zonaMin = new Vector2(196f, 30f);
    public Vector2 zonaMax = new Vector2(262f, 66f);

    [Header("Pasto (textura del suelo verde)")]
    [Tooltip("Metros que mide cada repetición de la textura.")]
    public float metrosPorTextura = 4f;

    [Header("Adoquín (de la calle hacia la fila): x desde, x hasta, z desde, z hasta")]
    public Vector4 zonaAdoquin = new Vector4(181.75f, 262f, 52.75f, 72f);
    [Tooltip("Metros que mide cada repetición de la textura de adoquín.")]
    public float metrosPorAdoquin = 3f;

    [Header("Bosque alrededor (tapa el horizonte)")]
    [Tooltip("Hasta cuántos metros por fuera de la barrera hay árboles.")]
    public float alcanceBosque = 95f;
    [Tooltip("Metros entre árbol y árbol (más = menos árboles, más liviano).")]
    public float separacionArboles = 9f;
    [Tooltip("Ningún árbol más cerca que esto de la barrera (para no tapar la cámara isométrica).")]
    public float bosqueDesde = 15f;
    public int semillaBosque = 1234;

    [Header("Bebedero")]
    public float alturaBebedero = 1.05f;

    [Header("Arbustos: x, z, tamaño (1 = 0,9 m)")]
    public Vector3[] arbustos =
    {
        new Vector3(188.5f, 57f, 1.1f), new Vector3(193f, 57.5f, 1f), new Vector3(197.5f, 57f, 1.2f),
        new Vector3(202f, 57.5f, 1f), new Vector3(206f, 60f, 1.1f),
        new Vector3(258.5f, 57f, 1.2f), new Vector3(258.5f, 61f, 1f), new Vector3(262f, 58.5f, 1.1f),
        new Vector3(193f, 43f, 1.1f), new Vector3(197f, 42f, 1f), new Vector3(263f, 43f, 1.2f), new Vector3(267f, 41f, 1f),
    };

    [Header("Hierba: x, z, tamaño (1 = 2,4 m de ancho)")]
    public Vector3[] hierbas =
    {
        new Vector3(186f, 44.5f, 0.6f), new Vector3(204f, 44.5f, 0.7f), new Vector3(222f, 44f, 0.6f),
        new Vector3(240f, 44.5f, 0.7f), new Vector3(257f, 44.5f, 0.6f), new Vector3(266f, 44f, 0.7f),
        new Vector3(190f, 58.5f, 0.6f), new Vector3(199.5f, 59.5f, 0.7f), new Vector3(204f, 62f, 0.6f),
        new Vector3(260.5f, 63f, 0.7f), new Vector3(200f, 40f, 0.6f), new Vector3(260f, 38f, 0.7f),
        new Vector3(189f, 41.5f, 0.6f), new Vector3(269f, 47f, 0.6f),
    };

    static readonly Dictionary<string, Material> materiales = new Dictionary<string, Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() => materiales.Clear();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    // El proyecto entra a Play sin recargar la escena: ahí no llega sceneLoaded, así que
    // también se revisa justo después de entrar.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AlEntrar() => AlCargarEscena(default, LoadSceneMode.Single);

    // En cada carga (también al reiniciar el día): solo en la escena del juego.
    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (FindAnyObjectByType<DecoracionPlazoleta>() != null) return;
        if (FindAnyObjectByType<Bebedero>() == null || GameObject.Find("Edificio_Univalle") == null) return;
        new GameObject("Decoración (Saldaña)").AddComponent<DecoracionPlazoleta>();
    }

    void Start()
    {
        PonerPasto();
        PonerAdoquin();
        PonerBarrera();
        PonerCalle();
        // Edificios lejanos, suelo hasta el horizonte y nubes (antes que los árboles).
        var suelo = GameObject.Find("Suelo");
        float pisoPasto = suelo != null && suelo.TryGetComponent(out Renderer rs) ? rs.bounds.max.y : -0.108f;
        gameObject.AddComponent<EntornoCampus>().Construir(pisoPasto);
        PonerBosque();
        PonerBebedero();
        var raizArbustos = Grupo("Arbustos");
        foreach (var a in arbustos)
        {
            var go = Poner("Arbusto", raizArbustos, a.x, a.y, 0.9f * Mathf.Max(0.3f, a.z), Random.Range(0f, 360f));
            if (go == null) continue;
            // Los estudiantes lo rodean en vez de atravesarlo.
            Obstaculo(go.transform.position, 0.45f * Mathf.Max(0.3f, a.z), raizArbustos);
        }
        var raizHierba = Grupo("Hierba");
        foreach (var h in hierbas)
        {
            var go = Poner("Hierba", raizHierba, h.x, h.y, 0f, Random.Range(0f, 360f), 2.4f * Mathf.Max(0.2f, h.z));
            if (go != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }
    }

    Transform Grupo(string nombre)
    {
        var t = new GameObject(nombre).transform;
        t.SetParent(transform, false);
        return t;
    }

    // ============================== Pasto ==============================

    // El suelo verde ("Suelo") pasa de color plano a una textura de pasto que se repite.
    void PonerPasto()
    {
        var tex = Resources.Load<Texture2D>(Carpeta + "/Texturas/Pasto");
        var suelo = GameObject.Find("Suelo");
        if (tex == null || suelo == null || !suelo.TryGetComponent(out Renderer r)) return;
        tex.anisoLevel = 8;
        tex.wrapMode = TextureWrapMode.Repeat;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) return;
        var m = new Material(shader) { name = "Pasto (decoración)" };
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", new Color(0.95f, 1f, 0.92f));
        m.SetFloat("_Smoothness", 0.05f);
        // El plano de Unity mide 10 x 10 sin escalar.
        Vector3 tam = Vector3.Scale(r.bounds.size, Vector3.one);
        m.mainTextureScale = new Vector2(tam.x / metrosPorTextura, tam.z / metrosPorTextura);
        r.sharedMaterial = m;
    }

    // ============================== Adoquín ==============================

    // Piso de adoquín entre la calle y la fila (la plazoleta); lo de afuera sigue siendo pasto.
    // Es un plano apenas encima del pasto, sin colisión: no cambia el NavMesh ni la altura de nada.
    void PonerAdoquin()
    {
        var tex = Resources.Load<Texture2D>(Carpeta + "/Texturas/Baldosa");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (tex == null || shader == null) return;
        tex.anisoLevel = 8;
        tex.wrapMode = TextureWrapMode.Repeat;
        var z = zonaAdoquin;
        float ancho = z.y - z.x, largo = z.w - z.z;
        // A la altura del pasto (el plano "Suelo"), no de los caminos que van encima.
        var suelo = GameObject.Find("Suelo");
        float piso = suelo != null && suelo.TryGetComponent(out Renderer rs) ? rs.bounds.max.y : -0.108f;

        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Adoquín";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(new Vector3(z.x + ancho / 2f, piso + 0.012f, z.z + largo / 2f), Quaternion.Euler(90f, 0f, 0f));
        go.transform.localScale = new Vector3(ancho, largo, 1f);

        var m = new Material(shader) { name = "Adoquín (decoración)" };
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.18f);
        m.mainTextureScale = new Vector2(ancho / metrosPorAdoquin, largo / metrosPorAdoquin);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ============================== Bosque ==============================

    // Árboles alrededor de la zona de juego para cerrar el horizonte y hortensias junto a la barrera.
    // Cerca: árbol de selva (5.000 triángulos) y árbol redondo; lejos: árbol de selva liviano
    // (1.500) sin sombra. No se ponen sobre el edificio ni fuera del pasto.
    void PonerBosque()
    {
        var raiz = Grupo("Bosque");
        var azar = new System.Random(semillaBosque);
        float R() => (float)azar.NextDouble();
        Bounds suelo = new Bounds(Vector3.zero, Vector3.zero);
        var s = GameObject.Find("Suelo");
        bool haySuelo = s != null && s.TryGetComponent(out Renderer rs) && (suelo = rs.bounds).size.x > 0f;

        // Hortensias pegadas a la barrera, por fuera.
        float per = 2f * ((zonaMax.x - zonaMin.x) + (zonaMax.y - zonaMin.y));
        for (float d = 0f; d < per; d += 4.5f + R() * 3f)
        {
            Vector2 p = PuntoEnBorde(d, 2f + R() * 2.5f);
            if (!Libre(p.x, p.y, suelo, haySuelo)) continue;
            Poner("Hortensia", raiz, p.x, p.y, 0.8f + R() * 0.35f, R() * 360f);
        }

        // Árboles en una cuadrícula desordenada.
        for (float x = zonaMin.x - alcanceBosque; x <= zonaMax.x + alcanceBosque; x += separacionArboles)
            for (float z = zonaMin.y - alcanceBosque; z <= zonaMax.y + alcanceBosque; z += separacionArboles)
            {
                float px = x + (R() - 0.5f) * separacionArboles * 0.8f;
                float pz = z + (R() - 0.5f) * separacionArboles * 0.8f;
                float fuera = DistanciaAfuera(px, pz);
                // Hacia el suroeste está la cámara isométrica: ahí empiezan un poco más lejos.
                float minimo = bosqueDesde + ((px < zonaMin.x + 10f || pz < zonaMin.y + 10f) ? 4f : 0f);
                if (fuera < minimo || fuera > alcanceBosque) { R(); R(); continue; }
                float prob = fuera < 40f ? 0.5f : 0.85f;
                float tirar = R(), tipo = R();
                if (tirar > prob || !Libre(px, pz, suelo, haySuelo)) continue;
                GameObject go;
                bool lejos = fuera > 45f;
                if (tipo < (lejos ? 0.15f : 0.3f))
                {
                    go = Poner("ArbolMesa", raiz, px, pz, 6f + R() * 3f, R() * 360f);
                    // La base de tierra del modelo queda enterrada.
                    if (go != null) go.transform.position += Vector3.down * 0.08f * Limites(go).size.y;
                }
                else go = Poner(lejos ? "ArbolJunglaLejos" : "ArbolJungla", raiz, px, pz, 8f + R() * 5f, R() * 360f);
                if (go != null && lejos)
                    foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            }
    }

    // Punto a 'afuera' metros por fuera del borde de la zona, recorriendo el perímetro 'd' metros.
    Vector2 PuntoEnBorde(float d, float afuera)
    {
        float w = zonaMax.x - zonaMin.x, h = zonaMax.y - zonaMin.y;
        if (d < w) return new Vector2(zonaMin.x + d, zonaMin.y - afuera);
        d -= w;
        if (d < h) return new Vector2(zonaMax.x + afuera, zonaMin.y + d);
        d -= h;
        if (d < w) return new Vector2(zonaMax.x - d, zonaMax.y + afuera);
        d -= w;
        return new Vector2(zonaMin.x - afuera, zonaMax.y - d);
    }

    float DistanciaAfuera(float x, float z)
    {
        float dx = Mathf.Max(zonaMin.x - x, 0f, x - zonaMax.x);
        float dz = Mathf.Max(zonaMin.y - z, 0f, z - zonaMax.y);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // Hay pasto a la vista: dentro del plano del suelo y sin edificio ni techo encima.
    static bool Libre(float x, float z, Bounds suelo, bool haySuelo)
    {
        if (haySuelo && (x < suelo.min.x + 3f || x > suelo.max.x - 3f || z < suelo.min.z + 3f || z > suelo.max.z - 3f)) return false;
        if (!Physics.Raycast(new Vector3(x, 60f, z), Vector3.down, out RaycastHit h, 80f, ~(1 << 2), QueryTriggerInteraction.Ignore)) return false;
        return h.point.y < 0.35f;   // pasto o camino; si golpea techo o pared, hay edificio
    }

    // ============================== Barrera ==============================

    void PonerBarrera()
    {
        var b = new GameObject("Barrera de la zona").AddComponent<BarreraZona>();
        b.transform.SetParent(transform, false);
        b.min = zonaMin;
        b.max = zonaMax;
        b.Construir(Piso((zonaMin.x + zonaMax.x) / 2f, zonaMin.y + 1f) - 0.3f);
    }

    // ============================== Calle ==============================

    void PonerCalle()
    {
        var prefab = Resources.Load<GameObject>(Carpeta + "/Calle");
        if (prefab == null) return;
        var raiz = Grupo("Calle");
        foreach (var t in tramos)
        {
            float largoTramo = t.y - t.x;
            int piezas = Mathf.Max(1, Mathf.RoundToInt(largoTramo / 11.8f));
            float largo = largoTramo / piezas;
            for (int i = 0; i < piezas; i++)
            {
                var go = Instantiate(prefab, raiz);
                go.name = "Calle " + (raiz.childCount);
                VestirModelo(go);
                // Medir en su orientación original y girarlo para que lo largo quede en X.
                Bounds b = Limites(go);
                if (b.size.z > b.size.x) { go.transform.rotation = Quaternion.Euler(0f, 90f, 0f); b = Limites(go); }
                go.transform.localScale = Vector3.Scale(go.transform.localScale,
                    new Vector3(largo / Mathf.Max(0.01f, b.size.x), 1f, t.w / Mathf.Max(0.01f, b.size.z)));
                b = Limites(go);
                // El asfalto queda 0,2 m por encima de la base del modelo.
                Vector3 objetivo = new Vector3(t.x + largo * (i + 0.5f), alturaCalle - 0.2f, t.z);
                go.transform.position += objetivo - new Vector3(b.center.x, b.min.y, b.center.z);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }

    // ============================== Bebedero ==============================

    void PonerBebedero()
    {
        var bebedero = FindAnyObjectByType<Bebedero>();
        if (bebedero == null) return;
        var p = bebedero.transform.position;
        var go = Poner("Bebedero", transform, p.x, p.z, alturaBebedero, 0f);
        if (go == null) return;
        // El cilindro azul de prueba ya no se dibuja (su zona para recargar sigue igual).
        if (bebedero.TryGetComponent(out Renderer viejo)) viejo.enabled = false;
        Obstaculo(go.transform.position, 0.4f, transform);
    }

    // Obstáculo del NavMesh en un objeto aparte, sin escala: los modelos importados traen escalas
    // grandes (x100) y un obstáculo dentro de ellos abría un hueco enorme en el NavMesh (los
    // estudiantes quedaban sin piso para caminar).
    static void Obstaculo(Vector3 pos, float radio, Transform padre)
    {
        var go = new GameObject("Obstáculo");
        go.transform.SetParent(padre, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.identity);
        go.transform.localScale = Vector3.one;
        var obs = go.AddComponent<NavMeshObstacle>();
        obs.shape = NavMeshObstacleShape.Capsule;
        obs.radius = radio;
        obs.height = 1f;
        obs.center = Vector3.up * 0.5f;
        obs.carving = true;
    }

    // ============================== Utilidades ==============================

    // Pone un modelo apoyado en el piso. Escala por alto (alto > 0) o por ancho.
    GameObject Poner(string modelo, Transform padre, float x, float z, float alto, float giro, float ancho = 0f)
    {
        var prefab = Resources.Load<GameObject>(Carpeta + "/" + modelo);
        if (prefab == null) return null;
        var go = Instantiate(prefab, padre);
        go.name = modelo;
        VestirModelo(go);
        go.transform.rotation = Quaternion.Euler(0f, giro, 0f) * go.transform.rotation;
        Bounds b = Limites(go);
        float escala = alto > 0f ? alto / Mathf.Max(0.01f, b.size.y) : ancho / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z));
        go.transform.localScale *= escala;
        b = Limites(go);
        float piso = Piso(x, z);
        go.transform.position += new Vector3(x, piso, z) - new Vector3(b.center.x, b.min.y, b.center.z);
        return go;
    }

    // Para otros sistemas (aliados, conos): un modelo de Resources/Decoracion, vestido, escalado a
    // 'alto' metros, con los pies en 'pies' y girado 'giro' grados. null si no está el modelo.
    public static GameObject Modelo(string recurso, Vector3 pies, float alto, float giro, Transform padre = null)
    {
        var prefab = Resources.Load<GameObject>(Carpeta + "/" + recurso);
        if (prefab == null) return null;
        var go = Instantiate(prefab);
        go.name = recurso;
        VestirModelo(go);
        go.transform.rotation = Quaternion.Euler(0f, giro, 0f) * go.transform.rotation;
        Bounds b = Limites(go);
        go.transform.localScale *= alto / Mathf.Max(0.01f, b.size.y);
        b = Limites(go);
        go.transform.position += pies - new Vector3(b.center.x, b.min.y, b.center.z);
        if (padre != null) go.transform.SetParent(padre, true);
        return go;
    }

    // Un modelo de Resources/Decoracion de 'alto' metros, girado 'euler' y con el centro de sus
    // límites en el origen del mundo, sin padre. Quien lo use lo pone con SetParent(padre, false)
    // y le suma la posición local que quiera. null si no está el modelo.
    public static GameObject ModeloCentrado(string recurso, float alto, Vector3 euler)
    {
        var go = Modelo(recurso, Vector3.zero, alto, 0f);
        if (go == null) return null;
        go.transform.rotation = Quaternion.Euler(euler) * go.transform.rotation;
        go.transform.position -= Limites(go).center;
        return go;
    }

    static float Piso(float x, float z)
    {
        var golpes = Physics.RaycastAll(new Vector3(x, 10f, z), Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore);
        float mejor = float.MinValue;
        foreach (var g in golpes)
        {
            if (g.collider.attachedRigidbody != null) continue;
            if (g.point.y > mejor && g.point.y < 2f) mejor = g.point.y;   // por debajo de techos y aleros
        }
        return mejor > float.MinValue ? mejor : 0f;
    }

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // Materiales URP con la textura del mismo nombre que el material del modelo.
    public static void VestirModelo(GameObject go)
    {
        foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = MaterialDe(mats[i]);
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
        }
    }

    static Material MaterialDe(Material original)
    {
        string nombre = original != null ? original.name.Replace(" (Instance)", "") : "sin nombre";
        if (materiales.TryGetValue(nombre, out var m) && m != null) return m;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) return original;
        m = new Material(shader) { name = nombre + " (decoración)" };
        var tex = Resources.Load<Texture2D>(Carpeta + "/Texturas/" + nombre);
        if (tex != null)
        {
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
        }
        else
        {
            // El agua del bebedero (y cualquiera sin textura): su color original.
            Color c = original != null && original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor")
                    : original != null && original.HasProperty("_Color") ? original.color : Color.gray;
            m.SetColor("_BaseColor", c);
            if (nombre.ToLower().Contains("water")) m.SetFloat("_Smoothness", 0.85f);
        }
        if (tex != null) m.SetFloat("_Smoothness", 0.12f);
        materiales[nombre] = m;
        return m;
    }
}
