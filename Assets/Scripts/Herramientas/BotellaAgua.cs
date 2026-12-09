using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Globos de agua (GDD 8, antes botella de agua): se lanzan en arco hasta donde apunta el mouse,
// con un alcance máximo (datos.alcance). 6 globos que se rellenan en el bebedero.
// Al reventar mojan a todos los que estén dentro de la salpicadura (datos.radioRayo):
// expulsa al instante a quien sea débil al agua y al resto lo frena 1 s (eso lo decide el
// Estudiante según su FacultadData). Cuidado: también moja inocentes.
//  · Con la herramienta elegida se ve la trayectoria y dónde va a caer (naranja = fuera de alcance).
//  · El globo sale de la mano a los 0,25 s (la animación de lanzar de AnimacionJugador).
//  · Choca con lo que encuentre en el camino: una pared o la maqueta de Artes lo revientan antes.
//  · Puntería: si el mouse está sobre un estudiante, el globo va a sus pies (en isométrico el piso
//    bajo el cursor queda detrás de él y el globo le pasaba por encima). La guía se pone verde.
// La clase conserva el nombre BotellaAgua para no romper la escena ni los assets.
public class BotellaAgua : Herramienta
{
    [Tooltip("Qué detiene el globo además de los estudiantes. Se ignora siempre la capa Jugador.")]
    public LayerMask obstaculos = ~0;

    [Header("Globo de agua")]
    [Tooltip("Segundos desde el clic hasta que el globo sale de la mano.")]
    public float retrasoLanzamiento = 0.25f;
    [Tooltip("Metros por segundo del vuelo (en horizontal).")]
    public float velocidadVuelo = 9f;
    [Tooltip("Altura del arco: base + un poco más por cada metro de distancia.")]
    public float alturaArco = 0.6f;
    public float alturaPorMetro = 0.12f;
    public float alcanceMinimo = 1.2f;
    public bool mostrarTrayectoria = true;

    const int PuntosArco = 24;
    static readonly RaycastHit[] golpesMouse = new RaycastHit[16];
    // Si el último Destino() apuntó a un estudiante (la guía se pinta de verde).
    public bool ApuntaAEstudiante { get; private set; }
    CinturonHerramientas cinturon;
    LineRenderer arco, aro;
    MaterialPropertyBlock bloque;
    static readonly int IdBaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int IdColor = Shader.PropertyToID("_Color");

    // Lo sigue usando la cámara del celular: rayo recto que se corta con el primer obstáculo.
    // Devuelve el collider alcanzado (o null) y el punto donde termina el rayo.
    public static Collider Chorro(Vector3 origen, Vector3 direccion, float alcance, float radio,
                                  int mascaraObjetivos, int mascaraObstaculos, out Vector3 fin)
    {
        fin = origen + direccion * alcance;
        int mascara = (mascaraObjetivos | mascaraObstaculos) & ~Capas.MascaraJugador;
        var hits = Physics.SphereCastAll(origen, radio, direccion, alcance, mascara, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var h in hits)
        {
            bool esObjetivo = ((1 << h.collider.gameObject.layer) & mascaraObjetivos) != 0
                              && h.collider.GetComponentInParent<IReceptorHerramienta>() != null;
            if (esObjetivo)
            {
                fin = h.distance > 0f ? h.point : h.collider.bounds.center;
                return h.collider;
            }
            if (h.collider.isTrigger) continue;   // bebederos, zonas: el agua pasa
            fin = h.distance > 0f ? h.point : origen;
            return null;                          // pared, columna, maqueta...
        }
        return null;
    }

    protected override void Awake()
    {
        base.Awake();
        cinturon = GetComponentInParent<CinturonHerramientas>();
    }

    protected override void Ejecutar(Vector3 origen, Vector3 direccion, GameObject usuario)
    {
        Vector3 destino = Destino(usuario != null ? usuario.transform : transform, origen, direccion, out _);
        GloboAgua.Lanzar(this, usuario, destino, retrasoLanzamiento);
    }

    // =============================== Trayectoria ===============================

    // Punto de caída: donde apunta el mouse, recortado al alcance. fuera = el mouse estaba más lejos.
    public Vector3 Destino(Transform lanzador, Vector3 origen, Vector3 direccion, out bool fuera)
    {
        var apuntador = lanzador.GetComponent<IApuntadorJugador>();
        ApuntaAEstudiante = EstudianteBajoMouse(out Vector3 pies);
        Vector3 objetivo = ApuntaAEstudiante ? pies : apuntador != null ? apuntador.PuntoApuntado : origen + direccion * datos.alcance;
        Vector3 desde = lanzador.position;
        Vector3 plano = objetivo - desde;
        plano.y = 0f;
        float d = plano.magnitude;
        Vector3 dir = d > 0.01f ? plano / d : Plano(lanzador.forward);
        fuera = d > datos.alcance;
        float metros = Mathf.Clamp(d, alcanceMinimo, datos.alcance);
        Vector3 p = desde + dir * metros;
        p.y = apuntador != null || ApuntaAEstudiante ? objetivo.y : desde.y;
        return p;
    }

    // El estudiante que está bajo el cursor (el más cercano a la cámara), con un margen generoso.
    bool EstudianteBajoMouse(out Vector3 pies)
    {
        pies = default;
        var cam = Camera.main;
        if (cam == null || Mouse.current == null) return false;
        // Con la cámara al hombro el mouse está capturado: se apunta con la mira del centro.
        Ray rayo = CamaraHombro.Activa ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
                                       : cam.ScreenPointToRay(Mouse.current.position.ReadValue());
        int n = Physics.SphereCastNonAlloc(rayo, 0.3f, golpesMouse, 300f, datos.MascaraObjetivos, QueryTriggerInteraction.Collide);
        float mejor = float.MaxValue;
        bool hay = false;
        for (int i = 0; i < n; i++)
        {
            var receptor = golpesMouse[i].collider.GetComponentInParent<IReceptorHerramienta>() as Component;
            if (receptor == null || golpesMouse[i].distance >= mejor) continue;
            mejor = golpesMouse[i].distance;
            pies = receptor.transform.position;
            hay = true;
        }
        return hay;
    }

    // De dónde sale el globo: la mano derecha arriba del hombro (momento de soltar en la animación).
    public static Vector3 Mano(Transform lanzador) =>
        lanzador.position + Vector3.up * 1.6f + lanzador.forward * 0.35f + lanzador.right * 0.2f;

    public float AlturaArco(Vector3 a, Vector3 b) => alturaArco + alturaPorMetro * Vector3.Distance(Plano(a), Plano(b));

    public float Duracion(Vector3 a, Vector3 b) => Mathf.Max(0.3f, Vector3.Distance(Plano(a), Plano(b)) / Mathf.Max(1f, velocidadVuelo));

    // Parábola de a hasta b que sube 'altura' por encima de la recta entre los dos.
    public static Vector3 PuntoArco(Vector3 a, Vector3 b, float altura, float t) =>
        Vector3.Lerp(a, b, t) + Vector3.up * (4f * altura * t * (1f - t));

    static Vector3 Plano(Vector3 v) { v.y = 0f; return v; }

    void Update()
    {
        bool ver = mostrarTrayectoria && datos != null && cinturon != null && cinturon.enabled && cinturon.Actual == this;
        if (!ver)
        {
            if (arco != null && arco.enabled) { arco.enabled = false; aro.enabled = false; }
            return;
        }
        if (arco == null) CrearGuias();

        Transform lanzador = cinturon.transform;
        Vector3 inicio = Mano(lanzador);
        Vector3 destino = Destino(lanzador, inicio, lanzador.forward, out bool fuera);
        float h = AlturaArco(inicio, destino);
        for (int i = 0; i < PuntosArco; i++) arco.SetPosition(i, PuntoArco(inicio, destino, h, i / (PuntosArco - 1f)));

        float r = datos.radioRayo;
        Vector3 piso = destino + Vector3.up * 0.06f;
        for (int i = 0; i < aro.positionCount; i++)
        {
            float a = i * Mathf.PI * 2f / aro.positionCount;
            aro.SetPosition(i, piso + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r);
        }

        // Verde = apuntando a un estudiante; azul = listo; naranja = más lejos del alcance; gris = recargando o sin globos.
        Color c = !Lista ? new Color(0.6f, 0.6f, 0.65f, 0.5f) : fuera ? new Color(1f, 0.55f, 0.15f, 0.9f)
                : ApuntaAEstudiante ? new Color(0.22f, 0.85f, 0.42f, 1f) : datos.color;
        Pintar(arco, c);
        Pintar(aro, c);
        arco.enabled = aro.enabled = true;
    }

    void CrearGuias()
    {
        arco = Guia("Trayectoria del globo", PuntosArco, false, 0.05f);
        aro = Guia("Caída del globo", 40, true, 0.06f);
    }

    LineRenderer Guia(string nombre, int puntos, bool cerrada, float ancho)
    {
        var lr = new GameObject(nombre).AddComponent<LineRenderer>();
        lr.transform.SetParent(transform, false);
        lr.useWorldSpace = true;
        lr.positionCount = puntos;
        lr.loop = cerrada;
        lr.widthMultiplier = ancho;
        lr.numCapVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        if (datos.materialEfecto != null) lr.sharedMaterial = datos.materialEfecto;
        else lr.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        lr.enabled = false;
        return lr;
    }

    void Pintar(LineRenderer lr, Color c)
    {
        lr.startColor = lr.endColor = c;
        bloque ??= new MaterialPropertyBlock();
        bloque.SetColor(IdBaseColor, c);
        bloque.SetColor(IdColor, c);
        lr.SetPropertyBlock(bloque);
    }

    // =============================== Al reventar ===============================

    // Lo llama el GloboAgua al chocar o al llegar al piso. 'directo' es a quien le pegó (o null).
    public void Reventar(Vector3 punto, Collider directo, GameObject usuario, Vector3 origen)
    {
        if (datos == null) return;
        var alcanzados = new HashSet<IReceptorHerramienta>();
        int mojados = 0;
        if (directo != null && Impactar(directo, origen, usuario, alcanzados)) mojados++;
        foreach (var c in Physics.OverlapSphere(punto, datos.radioRayo, datos.MascaraObjetivos, QueryTriggerInteraction.Collide))
            if (Impactar(c, origen, usuario, alcanzados)) mojados++;

        Sonar2D(datos.sonidoImpacto, datos.volumen);

        // Salpicadura: gotas que saltan, una onda que se abre en el piso y un charco que se seca.
        int mascaraPiso = obstaculos.value & ~Capas.MascaraJugador & ~datos.MascaraObjetivos;
        Vector3 piso = Physics.Raycast(punto + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 4f, mascaraPiso, QueryTriggerInteraction.Ignore)
            ? hit.point : new Vector3(punto.x, usuario != null ? usuario.transform.position.y : punto.y, punto.z);
        EfectosHerramienta.Chispas(punto + Vector3.up * 0.15f, datos.color, 18, 3.2f, 0.55f, datos.materialEfecto, 0.09f);
        EfectosHerramienta.Chispas(punto + Vector3.up * 0.15f, Color.white, 6, 2.2f, 0.4f, datos.materialEfecto, 0.06f);
        EfectosHerramienta.Onda(piso + Vector3.up * 0.05f, Vector3.forward, datos.radioRayo * 1.3f, 360f, datos.color, 0.45f, 0f, datos.materialEfecto);
        CharcoAgua.Crear(piso, datos.radioRayo * 0.8f, datos.color, 2.5f);
        if (mojados > 0) CamaraIsometrica.Sacudir(0.06f + 0.03f * Mathf.Min(mojados, 4), 0.18f);
    }
}
