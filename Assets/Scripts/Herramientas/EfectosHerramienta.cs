using UnityEngine;

// Feedback visual de las herramientas, hecho en código (sin prefabs): líneas, chispas, ondas,
// destello de pantalla. HerramientaData.efectoPrefab sigue sirviendo si alguien quiere partículas.
public static class EfectosHerramienta
{
    static Material porDefecto;
    static MaterialPropertyBlock bloque;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    public static void Linea(Vector3[] puntos, Color color, float ancho, float duracion, Material material = null)
    {
        var go = new GameObject("Efecto herramienta");
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = puntos.Length;
        lr.SetPositions(puntos);
        lr.widthMultiplier = ancho;
        lr.numCapVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.sharedMaterial = material != null ? material : MaterialPorDefecto();
        lr.startColor = lr.endColor = color;

        bloque ??= new MaterialPropertyBlock();
        bloque.SetColor(BaseColor, color);
        bloque.SetColor(ColorId, color);
        lr.SetPropertyBlock(bloque);

        Object.Destroy(go, duracion);
    }

    // Abanico (contorno del cono del megáfono) sobre el piso.
    public static void Cono(Vector3 origen, Vector3 direccion, float alcance, float apertura, Color color, float duracion, Material material = null)
    {
        const int segmentos = 12;
        var puntos = new Vector3[segmentos + 3];
        Vector3 piso = origen;
        puntos[0] = piso;
        for (int i = 0; i <= segmentos; i++)
        {
            float a = Mathf.Lerp(-apertura * 0.5f, apertura * 0.5f, i / (float)segmentos);
            puntos[i + 1] = piso + Quaternion.AngleAxis(a, Vector3.up) * direccion * alcance;
        }
        puntos[segmentos + 2] = piso;
        Linea(puntos, color, 0.08f, duracion, material);
    }

    // Círculo sobre el piso (área del silbato).
    public static void Circulo(Vector3 centro, float radio, Color color, float duracion, Material material = null)
    {
        const int segmentos = 32;
        var puntos = new Vector3[segmentos + 1];
        for (int i = 0; i <= segmentos; i++)
        {
            float a = i * Mathf.PI * 2f / segmentos;
            puntos[i] = centro + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radio;
        }
        Linea(puntos, color, 0.1f, duracion, material);
    }

    // =============================== Juice (GDD 8: respuesta inmediata y exagerada) ===============================

    // Bolitas que saltan y se encogen: salpicadura del agua, chispas al alcanzar a alguien.
    public static void Chispas(Vector3 punto, Color color, int cantidad, float velocidad, float duracion, Material material = null, float tamano = 0.12f)
    {
        for (int i = 0; i < cantidad; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Chispa";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = punto;
            go.transform.localScale = Vector3.one * tamano * Random.Range(0.7f, 1.3f);
            Pintar(go.GetComponent<Renderer>(), color, material);
            Vector3 v = Random.onUnitSphere;
            v.y = Mathf.Abs(v.y) + 0.4f;
            go.AddComponent<Particula>().Iniciar(v.normalized * velocidad * Random.Range(0.6f, 1.2f), duracion);
        }
    }

    // Anillo que se abre desde el centro (silbato: 360°; megáfono: un arco hacia donde apunta).
    public static void Onda(Vector3 centro, Vector3 direccion, float radioFinal, float apertura, Color color, float duracion, float retraso = 0f, Material material = null)
    {
        var go = new GameObject("Onda");
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.widthMultiplier = 0.12f;
        lr.numCapVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.positionCount = 0;
        Pintar(lr, color, material);
        go.AddComponent<OndaAnimada>().Iniciar(lr, centro, direccion, radioFinal, apertura, duracion, retraso);
    }

    // Pantalla blanca que se desvanece (flash de la cámara del celular).
    static UnityEngine.UI.Image flash;
    public static void DestelloPantalla(float alfa = 0.6f, float duracion = 0.18f)
    {
        if (flash == null)
        {
            var go = new GameObject("Destello", typeof(RectTransform), typeof(Canvas));
            Object.DontDestroyOnLoad(go);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 50;
            var img = new GameObject("Blanco", typeof(RectTransform)).AddComponent<UnityEngine.UI.Image>();
            img.transform.SetParent(go.transform, false);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.raycastTarget = false;
            flash = img;
            go.AddComponent<Desvanecer>().imagen = img;
        }
        flash.GetComponentInParent<Desvanecer>().Disparar(alfa, duracion);
    }

    // Lo que aparece crece de 0 a su tamaño con un pequeño rebote (conos).
    public static void Aparecer(Transform t, float duracion = 0.25f) => t.gameObject.AddComponent<AparecerEscala>().Iniciar(duracion);

    static void Pintar(Renderer r, Color color, Material material)
    {
        r.sharedMaterial = material != null ? material : MaterialPorDefecto();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        bloque ??= new MaterialPropertyBlock();
        bloque.SetColor(BaseColor, color);
        bloque.SetColor(ColorId, color);
        r.SetPropertyBlock(bloque);
        if (r is LineRenderer lr) lr.startColor = lr.endColor = color;
    }

    static Material MaterialPorDefecto()
    {
        if (porDefecto != null) return porDefecto;
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        porDefecto = new Material(shader) { name = "Efecto herramienta (auto)" };
        return porDefecto;
    }
}

// Una chispa con gravedad que se encoge hasta desaparecer.
public class Particula : MonoBehaviour
{
    Vector3 vel;
    float vida, total;
    Vector3 escala;

    public void Iniciar(Vector3 velocidad, float duracion)
    {
        vel = velocidad; vida = total = duracion; escala = transform.localScale;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        vida -= dt;
        if (vida <= 0f) { Destroy(gameObject); return; }
        vel += Physics.gravity * dt;
        transform.position += vel * dt;
        transform.localScale = escala * (vida / total);
    }
}

// Abre un arco (o círculo) desde el centro hasta radioFinal y lo apaga.
public class OndaAnimada : MonoBehaviour
{
    const int Segmentos = 24;
    LineRenderer lr;
    Vector3 centro, dir;
    float radio, apertura, duracion, t;

    public void Iniciar(LineRenderer l, Vector3 c, Vector3 d, float r, float ap, float dur, float retraso)
    {
        lr = l; centro = c; radio = r; apertura = ap; duracion = dur; t = -retraso;
        d.y = 0f;
        dir = d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
    }

    void Update()
    {
        t += Time.deltaTime;
        if (t < 0f) return;
        float k = t / duracion;
        if (k >= 1f) { Destroy(gameObject); return; }
        float r = Mathf.Lerp(0.3f, radio, 1f - (1f - k) * (1f - k));
        bool circulo = apertura >= 359f;
        lr.positionCount = Segmentos + 1;
        for (int i = 0; i <= Segmentos; i++)
        {
            float a = circulo ? i * 360f / Segmentos : Mathf.Lerp(-apertura * 0.5f, apertura * 0.5f, i / (float)Segmentos);
            lr.SetPosition(i, centro + Quaternion.AngleAxis(a, Vector3.up) * dir * r);
        }
        lr.widthMultiplier = Mathf.Lerp(0.18f, 0.02f, k);
    }
}

// Baja el alfa de una imagen de pantalla completa (flash).
public class Desvanecer : MonoBehaviour
{
    public UnityEngine.UI.Image imagen;
    float alfa, duracion, t = 1f;

    public void Disparar(float a, float d) { alfa = a; duracion = Mathf.Max(0.01f, d); t = 0f; }

    void Update()
    {
        if (imagen == null) return;
        t += Time.unscaledDeltaTime / duracion;
        imagen.color = new Color(1f, 1f, 1f, alfa * Mathf.Clamp01(1f - t));
    }
}

// Crece de 0 a su escala con un rebote corto.
public class AparecerEscala : MonoBehaviour
{
    Vector3 final;
    float duracion, t;

    public void Iniciar(float d) { final = transform.localScale; duracion = d; transform.localScale = Vector3.zero; }

    void Update()
    {
        t += Time.deltaTime / duracion;
        if (t >= 1f) { transform.localScale = final; Destroy(this); return; }
        float rebote = 1f + Mathf.Sin(t * Mathf.PI) * 0.25f;
        transform.localScale = final * t * rebote;
    }
}
