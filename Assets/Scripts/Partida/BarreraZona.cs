using UnityEngine;

// Barrera azul translúcida que encierra la zona de juego (Saldaña): el jugador no puede salir de
// la plazoleta (fila, calle, bebedero y por donde llegan los estudiantes). Los estudiantes sí la
// cruzan (caminan por el NavMesh, no chocan con ella). Se ve casi transparente de lejos y se
// enciende cuando el jugador se acerca, como en Fortnite.
// La crea DecoracionPlazoleta; el rectángulo se cambia allá (zonaMin / zonaMax).
public class BarreraZona : MonoBehaviour
{
    public Vector2 min = new Vector2(196f, 30f);   // x, z
    public Vector2 max = new Vector2(262f, 66f);
    public float alto = 3.5f;
    public float alfaLejos = 0.06f;
    public float alfaCerca = 0.5f;
    [Tooltip("Metros a los que empieza a encenderse.")]
    public float distanciaAviso = 5f;
    public Color color = new Color(0.25f, 0.65f, 1f);

    readonly Renderer[] paredes = new Renderer[4];
    readonly Material[] mats = new Material[4];
    Transform jugador;
    static readonly int IdColor = Shader.PropertyToID("_BaseColor");

    public void Construir(float piso)
    {
        float ancho = max.x - min.x, largo = max.y - min.y;
        Vector3 c = new Vector3((min.x + max.x) / 2f, piso + alto / 2f, (min.y + max.y) / 2f);
        var tex = Textura();
        for (int i = 0; i < 4; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Barrera " + (i + 1);
            go.layer = 2;   // Ignore Raycast: no estorba a las herramientas ni a las cámaras
            go.transform.SetParent(transform, false);
            bool norteSur = i < 2;
            float lado = i % 2 == 0 ? 1f : -1f;
            go.transform.position = norteSur
                ? new Vector3(c.x, c.y, lado > 0 ? max.y : min.y)
                : new Vector3(lado > 0 ? max.x : min.x, c.y, c.z);
            go.transform.localScale = norteSur ? new Vector3(ancho, alto, 0.3f) : new Vector3(0.3f, alto, largo);
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            mats[i] = CrearMaterial(tex, norteSur ? ancho : largo);
            r.sharedMaterial = mats[i];
            paredes[i] = r;
        }
    }

    void Update()
    {
        if (jugador == null)
        {
            var j = FindAnyObjectByType<JugadorIsometrico>();
            if (j == null) return;
            jugador = j.transform;
        }
        Vector3 p = jugador.position;
        float[] d = { max.y - p.z, p.z - min.y, max.x - p.x, p.x - min.x };   // norte, sur, este, oeste
        for (int i = 0; i < 4; i++)
        {
            if (mats[i] == null) continue;
            float k = 1f - Mathf.Clamp01(d[i] / distanciaAviso);
            float a = Mathf.Lerp(alfaLejos, alfaCerca, k * k);
            mats[i].SetColor(IdColor, new Color(color.r, color.g, color.b, a));
            mats[i].mainTextureOffset = new Vector2(Time.time * 0.03f, 0f);
        }
    }

    // URP Unlit transparente.
    Material CrearMaterial(Texture tex, float largoPared)
    {
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        var m = new Material(shader) { name = "Barrera azul" };
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", 0f);   // se ve por los dos lados
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetTexture("_BaseMap", tex);
        m.mainTextureScale = new Vector2(largoPared / 2f, 1f);
        m.SetColor(IdColor, new Color(color.r, color.g, color.b, alfaLejos));
        return m;
    }

    // Rayas finas que brillan más abajo (como un campo de energía).
    static Texture2D Textura()
    {
        const int w = 64, h = 64;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "Barrera" };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float abajo = 1f - y / (float)(h - 1);
                float raya = (x % 16 < 2) ? 0.8f : 0f;
                float borde = y < 3 ? 1f : 0f;
                float a = Mathf.Clamp01(0.35f + 0.65f * abajo * abajo + raya * 0.5f + borde);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        t.SetPixels32(px);
        t.Apply();
        return t;
    }
}
