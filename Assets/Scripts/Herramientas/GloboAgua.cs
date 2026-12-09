using UnityEngine;

// El globo de agua en el aire (Globos de agua, GDD 8). Lo crea BotellaAgua al lanzar:
// espera a que salga de la mano, vuela en arco y revienta con lo primero que toque
// (un estudiante, una pared) o al llegar al piso. Provisional: una esfera azul que se bambolea.
public class GloboAgua : MonoBehaviour
{
    const float Radio = 0.12f;          // tamaño del globo y choque con paredes
    const float RadioObjetivo = 0.35f;  // choque con estudiantes: generoso, que no "pase rozando"

    BotellaAgua botella;
    GameObject usuario;
    Transform lanzador;
    Vector3 inicio, destino, anterior;
    float altura, duracion, t, espera;
    bool enVuelo;
    Renderer cuerpo;

    public static void Lanzar(BotellaAgua botella, GameObject usuario, Vector3 destino, float retraso)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Globo de agua";
        Destroy(go.GetComponent<Collider>());
        go.transform.localScale = Vector3.one * Radio * 2f;
        var r = go.GetComponent<Renderer>();
        var mat = EstiloVisual.MaterialColor(botella.datos.color);
        if (mat != null) r.sharedMaterial = mat;
        // Saldaña: un globo de verdad (gota con nudo) en vez de la esfera, del mismo color.
        var modelo = DecoracionPlazoleta.ModeloCentrado("Globo", 1f, Vector3.zero);
        if (modelo != null)
        {
            modelo.transform.SetParent(go.transform, false);   // hereda la escala y el bamboleo
            foreach (var mr in modelo.GetComponentsInChildren<Renderer>())
            {
                if (mat != null) mr.sharedMaterial = mat;
                mr.enabled = false;
            }
            r.forceRenderingOff = true;   // la esfera ya no se dibuja (el código sigue usando su Renderer)
        }
        r.enabled = false;   // aparece cuando sale de la mano

        var g = go.AddComponent<GloboAgua>();
        g.botella = botella;
        g.usuario = usuario;
        g.lanzador = usuario != null ? usuario.transform : botella.transform;
        g.destino = destino;
        g.espera = retraso;
        g.cuerpo = r;
        go.transform.position = BotellaAgua.Mano(g.lanzador);
    }

    void Update()
    {
        if (botella == null) { Destroy(gameObject); return; }
        if (!enVuelo)
        {
            espera -= Time.deltaTime;
            transform.position = BotellaAgua.Mano(lanzador);
            if (espera > 0f) return;
            inicio = anterior = transform.position;
            altura = botella.AlturaArco(inicio, destino);
            duracion = botella.Duracion(inicio, destino);
            cuerpo.enabled = true;
            foreach (var mr in GetComponentsInChildren<Renderer>()) mr.enabled = true;
            enVuelo = true;
        }

        t = Mathf.Min(1f, t + Time.deltaTime / duracion);
        Vector3 p = BotellaAgua.PuntoArco(inicio, destino, altura, t);
        if (Choque(anterior, p, out Vector3 punto, out Collider col)) { Reventar(punto, col); return; }
        anterior = p;
        transform.position = p;
        // Bamboleo de globo lleno de agua.
        float s = Mathf.Sin(Time.time * 30f) * 0.12f;
        transform.localScale = new Vector3(1f + s, 1f - s, 1f + s) * Radio * 2f;
        if (t >= 1f) Reventar(destino, null);
    }

    // Lo primero que toca en el tramo: un estudiante (objetivo) o algo sólido. Los triggers no lo frenan.
    bool Choque(Vector3 a, Vector3 b, out Vector3 punto, out Collider col)
    {
        punto = b;
        col = null;
        Vector3 d = b - a;
        float largo = d.magnitude;
        if (largo < 1e-4f) return false;
        Vector3 dir = d / largo;
        int objetivos = botella.datos.MascaraObjetivos;
        float distancia = float.MaxValue;

        // Estudiantes (radio generoso).
        foreach (var h in Physics.SphereCastAll(a, RadioObjetivo, dir, largo, objetivos & ~Capas.MascaraJugador, QueryTriggerInteraction.Collide))
            if (h.distance < distancia && h.collider.GetComponentInParent<IReceptorHerramienta>() != null)
            {
                distancia = h.distance;
                punto = h.distance > 0f ? h.point : h.collider.bounds.center;
                col = h.collider;
            }

        // Paredes y piso (radio del globo). Los triggers no lo frenan.
        int solidos = botella.obstaculos.value & ~Capas.MascaraJugador & ~objetivos;
        foreach (var h in Physics.SphereCastAll(a, Radio, dir, largo, solidos, QueryTriggerInteraction.Ignore))
            if (h.distance < distancia)
            {
                distancia = h.distance;
                punto = h.distance > 0f ? h.point : a;
                col = null;
            }
        return distancia < float.MaxValue;
    }

    void Reventar(Vector3 punto, Collider directo)
    {
        botella.Reventar(punto, directo, usuario, inicio);
        Destroy(gameObject);
    }
}

// Charco que deja el globo: un disco azul en el piso que se encoge hasta secarse.
public class CharcoAgua : MonoBehaviour
{
    float vida, total;
    Vector3 escala;

    public static void Crear(Vector3 piso, float radio, Color color, float segundos)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Charco";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = piso + Vector3.up * 0.015f;
        var r = go.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var mat = EstiloVisual.MaterialColor(color * 0.75f + new Color(0f, 0f, 0f, 0.25f));
        if (mat != null) r.sharedMaterial = mat;
        var c = go.AddComponent<CharcoAgua>();
        c.escala = new Vector3(radio * 2f, 0.01f, radio * 2f);
        c.total = c.vida = segundos;
        go.transform.localScale = c.escala * 0.3f;
    }

    void Update()
    {
        vida -= Time.deltaTime;
        if (vida <= 0f) { Destroy(gameObject); return; }
        float edad = total - vida;
        // Se extiende rápido al caer y se seca (encoge) en el último tercio.
        float k = Mathf.Min(1f, edad / 0.15f) * Mathf.Clamp01(vida / (total * 0.35f));
        transform.localScale = new Vector3(escala.x * Mathf.Lerp(0.3f, 1f, k), escala.y, escala.z * Mathf.Lerp(0.3f, 1f, k));
    }
}
