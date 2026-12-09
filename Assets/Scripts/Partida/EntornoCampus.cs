using UnityEngine;
using UnityEngine.Rendering;

// Entorno lejano (Saldaña): los otros edificios del campus, el suelo hasta el horizonte y nubes.
//  · Edificios: solo cajas con fachada (ventanas en una textura), 10 triángulos cada uno. Usan la
//    posición y el tamaño reales de los edificios del modelo de SketchUp de Univalle.
//  · Suelo lejano: un plano grande de pasto debajo del suelo de la escena, para que el horizonte
//    no termine en el vacío.
//  · Nubes: modelos de nube altos y lejos, blancos, sin sombra.
// Lo crea DecoracionPlazoleta antes de los árboles (los árboles no se ponen dentro de un edificio).
public class EntornoCampus : MonoBehaviour
{
    const string Carpeta = "Decoracion";

    // x, z del centro; ancho x, fondo z; alto; 0 = concreto blanco, 1 = ladrillo.
    static readonly float[,] Edificios =
    {
        { 370.4f,  11.6f,  91.0f,  77.3f, 18.2f, 0 },
        { 304.2f, 365.8f,  80.6f,  39.6f, 19.2f, 1 },
        { 303.5f, 563.5f,  94.3f,  89.7f, 24.1f, 0 },
        { 389.5f, 474.6f,  73.8f, 189.5f, 16.3f, 1 },
        { 219.0f, 477.3f,  86.5f,  86.2f, 24.9f, 0 },
        { 472.9f, 454.6f,  84.4f, 141.0f, 23.0f, 0 },
        { 516.2f, 636.6f,  98.0f,  85.5f,  7.2f, 1 },
        { 473.2f, -94.7f,  51.8f,  34.8f,  5.6f, 1 },
        { 517.3f, 323.8f, 175.0f, 123.9f, 10.2f, 0 },
        { 217.6f, 543.1f,  58.1f,  34.7f, 11.6f, 1 },
        { 216.7f, 604.6f,  51.6f,  57.2f,  7.5f, 0 },
        { 557.2f, 411.4f,  50.7f,  24.6f,  9.9f, 1 },
        { 554.2f, 449.6f,  42.1f,  26.8f,  9.9f, 1 },
        {  38.1f, 318.6f,  39.7f,  29.7f, 10.6f, 0 },
        {  36.7f, 359.2f,  40.6f,  39.4f, 10.6f, 0 },
        { 810.7f,  82.6f,  49.5f,  40.6f,  6.2f, 1 },
    };

    // Edificios del lado por donde llegan los estudiantes (sur de la calle), sin acercar ni alejar:
    // así parece que salen de clase de ahí. Bajos (9 m) para no tapar la cámara isométrica.
    static readonly float[,] EdificiosCercanos =
    {
        { 214f, 12f, 46f, 14f, 9f, 0 },
        { 258f, 12f, 38f, 14f, 9f, 1 },
        // Segunda fila, más altos y más atrás: cierran el horizonte de ese lado.
        { 200f, -28f, 60f, 22f, 18f, 1 },
        { 262f, -30f, 54f, 22f, 16f, 0 },
        { 148f,  30f, 30f, 60f, 14f, 0 },
        { 315f,  -5f, 34f, 40f, 15f, 1 },
    };

    [Tooltip("Centro de la zona de juego (para repartir las nubes alrededor).")]
    public Vector3 centro = new Vector3(229f, 0f, 48f);
    public int nubes = 26;
    [Tooltip("Edificios más lejos que esto se acercan (en la misma dirección).")]
    public float distanciaMinima = 135f;
    [Tooltip("Cuánto se conserva de la distancia que sobra (0 = todos a distanciaMinima).")]
    [Range(0f, 1f)] public float compresion = 0.25f;
    public float tamanoSuelo = 3000f;

    public void Construir(float piso)
    {
        PonerSueloLejano(piso);
        PonerEdificios(piso);
        PonerNubes();
        Physics.SyncTransforms();   // los árboles preguntan por los edificios en este mismo cuadro
    }

    // ============================== Edificios ==============================

    void PonerEdificios(float piso)
    {
        var raiz = new GameObject("Edificios del campus").transform;
        raiz.SetParent(transform, false);
        var mats = new[] { Fachada("FachadaConcreto"), Fachada("FachadaLadrillo") };
        var techo = Lit(new Color(0.55f, 0.55f, 0.56f), null);
        int total = Edificios.GetLength(0) + EdificiosCercanos.GetLength(0);
        for (int i = 0; i < total; i++)
        {
            bool cercano = i >= Edificios.GetLength(0);
            var tabla = cercano ? EdificiosCercanos : Edificios;
            int f = cercano ? i - Edificios.GetLength(0) : i;
            float cx = tabla[f, 0], cz = tabla[f, 1], sx = tabla[f, 2], sz = tabla[f, 3], h = tabla[f, 4];
            int tipo = (int)tabla[f, 5];
            // En el campus real casi todos quedan a más de 150 m: se acercan (misma dirección) para
            // que se vean detrás de los árboles. Los muy lejanos se comprimen más.
            Vector2 d = new Vector2(cx - centro.x, cz - centro.z);
            float real = d.magnitude;
            float cerca = real <= distanciaMinima ? real : distanciaMinima + (real - distanciaMinima) * compresion;
            if (!cercano && real > 0.1f) { d *= cerca / real; cx = centro.x + d.x; cz = centro.z + d.y; }
            var go = new GameObject("Edificio " + (i + 1), typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(raiz, false);
            go.transform.position = new Vector3(cx, piso, cz);
            go.GetComponent<MeshFilter>().sharedMesh = Caja(sx, sz, h);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterials = new[] { mats[tipo] ?? techo, techo };
            r.shadowCastingMode = ShadowCastingMode.Off;
            var col = go.AddComponent<BoxCollider>();   // para que no salgan árboles adentro
            col.center = new Vector3(0f, h / 2f, 0f);
            col.size = new Vector3(sx, h, sz);
        }
    }

    // Caja sin piso: 4 paredes (submalla 0, con UV en metros/12 x metros/14 = 4 ventanas x 4 pisos)
    // y el techo (submalla 1).
    static Mesh Caja(float sx, float sz, float h)
    {
        float x = sx / 2f, z = sz / 2f;
        var v = new System.Collections.Generic.List<Vector3>();
        var uv = new System.Collections.Generic.List<Vector2>();
        var paredes = new System.Collections.Generic.List<int>();
        Vector3[] esq = { new Vector3(-x, 0, -z), new Vector3(x, 0, -z), new Vector3(x, 0, z), new Vector3(-x, 0, z) };
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = esq[i], b = esq[(i + 1) % 4];
            float largo = Vector3.Distance(a, b) / 12f, alto = h / 14f;
            int k = v.Count;
            v.Add(a); v.Add(b); v.Add(b + Vector3.up * h); v.Add(a + Vector3.up * h);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(largo, 0)); uv.Add(new Vector2(largo, alto)); uv.Add(new Vector2(0, alto));
            paredes.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
        }
        int t = v.Count;
        foreach (var e in esq) { v.Add(e + Vector3.up * h); uv.Add(Vector2.zero); }
        var techo = new[] { t, t + 3, t + 2, t, t + 2, t + 1 };
        var m = new Mesh { name = "Edificio (caja)" };
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.subMeshCount = 2;
        m.SetTriangles(paredes, 0);
        m.SetTriangles(techo, 1);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    // ============================== Suelo lejano ==============================

    void PonerSueloLejano(float piso)
    {
        var tex = Resources.Load<Texture2D>(Carpeta + "/Texturas/Pasto");
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "Suelo lejano";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(transform, false);
        go.transform.SetPositionAndRotation(new Vector3(centro.x, piso - 0.08f, centro.z), Quaternion.Euler(90f, 0f, 0f));
        go.transform.localScale = new Vector3(tamanoSuelo, tamanoSuelo, 1f);
        var m = Lit(new Color(0.9f, 0.97f, 0.86f), tex);
        if (m != null) m.mainTextureScale = Vector2.one * (tamanoSuelo / 6f);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = ShadowCastingMode.Off;
    }

    // ============================== Nubes ==============================

    void PonerNubes()
    {
        var raiz = new GameObject("Nubes").transform;
        raiz.SetParent(transform, false);
        var blanco = Lit(new Color(0.97f, 0.98f, 1f), null);
        if (blanco != null)
        {
            blanco.SetFloat("_Smoothness", 0f);
            blanco.EnableKeyword("_EMISSION");
            blanco.SetColor("_EmissionColor", new Color(0.35f, 0.37f, 0.42f));   // que la panza no quede gris oscura
        }
        var azar = new System.Random(77);
        for (int i = 0; i < nubes; i++)
        {
            float ang = (i + (float)azar.NextDouble() * 0.8f) / nubes * Mathf.PI * 2f;
            float dist = 160f + (float)azar.NextDouble() * 280f;
            float ancho = 35f + (float)azar.NextDouble() * 55f;
            Vector3 p = centro + new Vector3(Mathf.Cos(ang) * dist, 75f + (float)azar.NextDouble() * 60f, Mathf.Sin(ang) * dist);
            var go = DecoracionPlazoleta.Modelo("Nube", p, ancho * 0.25f, (float)azar.NextDouble() * 360f, raiz);
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (blanco != null) r.sharedMaterial = blanco;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }
    }

    // ============================== Materiales ==============================

    static Material Fachada(string textura)
    {
        var tex = Resources.Load<Texture2D>(Carpeta + "/Texturas/" + textura);
        if (tex != null) { tex.wrapMode = TextureWrapMode.Repeat; tex.anisoLevel = 4; }
        return Lit(Color.white, tex);
    }

    static Material Lit(Color c, Texture tex)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) return null;
        var m = new Material(shader);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", 0.1f);
        return m;
    }
}
