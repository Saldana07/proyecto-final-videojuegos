using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Ayudas para armar la interfaz desde código (uGUI), sin prefabs ni escenas que puedan chocar
// en Git. Dueño: Héctor.
// Estilo tipo Fortnite: letra gruesa y condensada (Anton, Resources/Estilo) con contorno oscuro,
// contenedores con relieve (degradado vertical, borde exterior grueso más grueso abajo, bisel claro
// arriba y sombra), todo un poco inclinado (Sesgo) y una paleta pizarra con acentos cálidos
// (colores al ~80 % de saturación, sin negro ni blanco puros). Todo se dibuja en código.
public static class UIFabrica
{
    // =============================== Paleta ===============================
    static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    public static readonly Color AzulPanel = new Color(0.12f, 0.16f, 0.24f, 0.92f);   // tinte de paneles neutros
    public static readonly Color AzulClaro = H("#2680EB");
    public static readonly Color Amarillo = H("#FFD23F");
    public static readonly Color Verde = H("#38D96B");
    public static readonly Color Rojo = H("#FF4D4D");
    public static readonly Color Morado = H("#A855F7");
    public static readonly Color TextoPrincipal = H("#F4F6FA");
    public static readonly Color TextoSecundario = H("#9EB0CC");
    public static readonly Color Contorno = H("#070A12");
    public const float Inclinacion = 4.6f;   // grados del Sesgo (skew 0,08 de Fortnite)

    // Contenedores con sus colores horneados (degradado arriba → abajo, borde, bisel).
    public enum Caja { Panel, Primario, Secundario, Peligro, RanuraComun, RanuraActiva, RanuraEpica }
    static readonly Sprite[] cajas = new Sprite[7];

    static Font fuente;
    static bool fuenteGruesa;
    static Sprite blanco, circulo, flecha, panel, marco, fondoMenu, corazon, alerta, reloj;

    // Anton si está (Resources/Estilo/Anton.ttf); si no, la fuente que trae Unity.
    public static Font Fuente
    {
        get
        {
            if (fuente != null) return fuente;
            fuente = Resources.Load<Font>("Estilo/Anton");
            fuenteGruesa = fuente != null;
            if (fuente == null) fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fuente;
        }
    }

    // =============================== Sprites dibujados en código ===============================

    public static Sprite Blanco => blanco != null ? blanco : (blanco = CrearSprite(8, (x, y) => 1f));

    public static Sprite Circulo => circulo != null ? circulo : (circulo = CrearSprite(128, (x, y) =>
        Mathf.Clamp01((1f - Mathf.Sqrt(x * x + y * y)) * 40f)));

    // Triángulo que apunta a la derecha (+x).
    public static Sprite Flecha => flecha != null ? flecha : (flecha = CrearSprite(64, (x, y) =>
    {
        float ancho = (1f - x) * 0.5f;              // 1 en la base (x = −1), 0 en la punta (x = 1)
        return Mathf.Clamp01((ancho - Mathf.Abs(y)) * 30f) * Mathf.Clamp01((x + 0.9f) * 30f);
    }));

    // Caja neutra (gris) para teñir con Image.color: la usan los botones que cambian de color (Carlos).
    public static Sprite Panel => panel != null ? panel : (panel = CrearCaja(Color.white, new Color(0.62f, 0.62f, 0.62f), Contorno, Color.white));

    // Solo el borde redondeado (marco de la ranura elegida).
    public static Sprite Marco => marco != null ? marco : (marco = CrearRedondeado(64, 10f, 16, true));

    public static Sprite SpriteCaja(Caja c)
    {
        int i = (int)c;
        if (cajas[i] != null) return cajas[i];
        switch (c)
        {
            case Caja.Primario: return cajas[i] = CrearCaja(H("#FFDF33"), H("#E69900"), H("#2B180A"), H("#FFF2A6"));
            case Caja.Secundario: return cajas[i] = CrearCaja(H("#2E8BF0"), H("#14509E"), Contorno, H("#7FC0FF"));
            case Caja.Peligro: return cajas[i] = CrearCaja(H("#F25555"), H("#A8262B"), Contorno, H("#FF9C9C"));
            case Caja.RanuraComun: return cajas[i] = CrearCaja(H("#3B485E"), H("#232B3A"), H("#5C6F91"), H("#56678A"));
            case Caja.RanuraActiva: return cajas[i] = CrearCaja(H("#2680EB"), H("#124999"), H("#66B2FF"), H("#7FC0FF"));
            case Caja.RanuraEpica: return cajas[i] = CrearCaja(H("#9B4DCA"), H("#5B2282"), H("#D580FF"), H("#C58AE8"));
            default: return cajas[i] = CrearCaja(H("#1A2436"), H("#0F1522"), Contorno, H("#33476B"));
        }
    }

    // Fondo de los menús: degradado pizarra azul → violeta apagado, con luz suave al centro.
    public static Sprite FondoMenu
    {
        get
        {
            if (fondoMenu != null) return fondoMenu;
            const int n = 128;
            var tex = NuevaTextura(n);
            var px = new Color32[n * n];
            Color a = H("#1C3560"), b = H("#2A1E4A");
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float u = i / (n - 1f), v = j / (n - 1f);
                    Color c = Color.Lerp(a, b, Mathf.Clamp01((u + (1f - v)) * 0.5f));
                    float dx = u - 0.5f, dy = v - 0.6f;
                    c += new Color(0.08f, 0.11f, 0.17f) * Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) * 1.7f);
                    c.a = 1f;
                    px[j * n + i] = c;
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return fondoMenu = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    // Iconos simples (blancos, se tiñen con el color de la Image).
    public static Sprite Corazon => corazon != null ? corazon : (corazon = CrearSprite(64, (x, y) =>
    {
        float X = x * 1.25f, Y = y * 1.25f - 0.15f;
        float a = X * X + Y * Y - 1f;
        return a * a * a - X * X * Y * Y * Y <= 0f ? 1f : 0f;
    }));

    public static Sprite Alerta => alerta != null ? alerta : (alerta = CrearSprite(64, (x, y) =>
    {
        float borde = (0.85f - y) * 0.62f - Mathf.Abs(x);
        return Mathf.Clamp01(borde * 30f) * Mathf.Clamp01((y + 0.8f) * 30f);
    }));

    public static Sprite Reloj => reloj != null ? reloj : (reloj = CrearSprite(64, (x, y) =>
    {
        float r = Mathf.Sqrt(x * x + y * y);
        float aro = Mathf.Clamp01((0.18f - Mathf.Abs(r - 0.78f)) * 30f);
        float minutero = Mathf.Abs(x) < 0.09f && y > -0.05f && y < 0.6f ? 1f : 0f;
        float horario = Mathf.Abs(y) < 0.09f && x > -0.05f && x < 0.42f ? 1f : 0f;
        return Mathf.Max(aro, Mathf.Max(minutero, horario));
    }));

    static Texture2D NuevaTextura(int n) =>
        new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "UI (Héctor)" };

    static Sprite CrearSprite(int n, System.Func<float, float, float> alfa)
    {
        var tex = NuevaTextura(n);
        var px = new Color32[n * n];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = (i + 0.5f) / n * 2f - 1f, y = (j + 0.5f) / n * 2f - 1f;
                px[j * n + i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alfa(x, y)) * 255));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    // Rectángulo redondeado (radio 10) con relieve: borde exterior de 3 px (5 px abajo, efecto de botón
    // físico), bisel claro de 2 px arriba y degradado vertical. 9-slice: se estira sin deformar.
    static Sprite CrearCaja(Color arriba, Color abajo, Color borde, Color bisel)
    {
        const int n = 64, corte = 16;
        const float radio = 10f;
        var tex = NuevaTextura(n);
        var px = new Color32[n * n];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = i + 0.5f, y = j + 0.5f;
                float d = DistanciaRedondeado(x, y, n, radio);
                float a = Mathf.Clamp01(0.5f - d);
                // Grosor del borde: 5 px abajo, 3 px en el resto (se mide hacia adentro).
                float grosor = y < n * 0.5f ? Mathf.Lerp(5f, 3f, Mathf.Clamp01((y - 4f) / 6f)) : 3f;
                Color c;
                if (-d < grosor) c = borde;
                else if (y > n - grosor - 2.5f) c = bisel;                         // bisel arriba
                else
                {
                    // El degradado vive en las franjas fijas del 9-slice (arriba y abajo) y el centro
                    // queda con el color medio: así se ve igual a cualquier tamaño.
                    float t = y > n - corte ? Mathf.Lerp(0.5f, 0f, (y - (n - corte)) / corte)
                            : y < corte ? Mathf.Lerp(1f, 0.5f, y / corte) : 0.5f;
                    c = Color.Lerp(arriba, abajo, t);
                }
                c.a *= a;
                px[j * n + i] = c;
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                             new Vector4(corte, corte, corte, corte));
    }

    static float DistanciaRedondeado(float x, float y, int n, float radio)
    {
        float qx = Mathf.Max(Mathf.Abs(x - n * 0.5f) - (n * 0.5f - radio), 0f);
        float qy = Mathf.Max(Mathf.Abs(y - n * 0.5f) - (n * 0.5f - radio), 0f);
        return Mathf.Sqrt(qx * qx + qy * qy) - radio;
    }

    static Sprite CrearRedondeado(int n, float radio, int borde, bool soloBorde)
    {
        var tex = NuevaTextura(n);
        var px = new Color32[n * n];
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float d = DistanciaRedondeado(i + 0.5f, j + 0.5f, n, radio);
                float a = Mathf.Clamp01(0.5f - d);
                if (soloBorde) a *= Mathf.Clamp01(d + 4.5f);          // anillo de ~4 px
                px[j * n + i] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                             new Vector4(borde, borde, borde, borde));
    }

    // =============================== Nodos ===============================

    public static RectTransform Nodo(string nombre, Transform padre, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 tam)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = pivote;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        return rt;
    }

    // Ocupa todo el padre (con un margen opcional).
    public static RectTransform Estirar(RectTransform rt, float margen = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(margen, margen);
        rt.offsetMax = new Vector2(-margen, -margen);
        return rt;
    }

    public static Image Imagen(RectTransform rt, Color color, Sprite sprite = null)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite != null ? sprite : Blanco;
        img.color = color;
        img.raycastTarget = false;   // la interfaz no debe tapar el clic de las herramientas
        return img;
    }

    // Contenedor con relieve horneado (paneles, ranuras, botones del juego) y sombra paralela.
    public static Image CajaEstilo(RectTransform rt, Caja estilo, bool inclinado = false, float alfa = 1f)
    {
        var img = Imagen(rt, new Color(1f, 1f, 1f, estilo == Caja.Panel ? 0.92f * alfa : alfa), SpriteCaja(estilo));
        img.type = Image.Type.Sliced;
        Sombra(rt.gameObject, new Color(0f, 0f, 0f, 0.45f), 6f);
        if (inclinado) Inclinar(rt.gameObject);
        return img;
    }

    // Caja neutra teñida (para colores que cambian en tiempo real) con sombra paralela.
    public static Image PanelEstilo(RectTransform rt, Color color, bool inclinado = false)
    {
        var img = Imagen(rt, color, Panel);
        img.type = Image.Type.Sliced;
        Sombra(rt.gameObject, new Color(0f, 0f, 0f, 0.45f), 6f);
        if (inclinado) Inclinar(rt.gameObject);
        return img;
    }

    static void Sombra(GameObject go, Color color, float y)
    {
        var s = go.AddComponent<Shadow>();
        s.effectColor = color;
        s.effectDistance = new Vector2(0f, -y);
    }

    public static Image Barra(RectTransform rt, Color color)
    {
        var img = Imagen(rt, color);
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = 0;
        return img;
    }

    // Barra segmentada estilo Fortnite: fondo oscuro, relleno y rayitas cada 'segmentos'.
    public static Image BarraSegmentada(RectTransform fondo, Color color, int segmentos)
    {
        Imagen(fondo, new Color(0f, 0f, 0f, 0.55f));
        var o = fondo.gameObject.AddComponent<Outline>();
        o.effectColor = Contorno;
        o.effectDistance = new Vector2(2f, -2f);
        var relleno = Barra(Estirar(Nodo("Relleno", fondo, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), 2f), color);
        // Brillo arriba del relleno.
        var brillo = Imagen(Nodo("Brillo", relleno.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero), new Color(1f, 1f, 1f, 0.25f));
        brillo.rectTransform.anchorMin = new Vector2(0f, 0.55f);
        brillo.rectTransform.anchorMax = new Vector2(1f, 1f);
        brillo.rectTransform.sizeDelta = Vector2.zero;
        for (int i = 1; i < segmentos; i++)
        {
            var raya = Nodo("Segmento", fondo, new Vector2(i / (float)segmentos, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3f, 0f));
            raya.anchorMin = new Vector2(i / (float)segmentos, 0f);
            raya.anchorMax = new Vector2(i / (float)segmentos, 1f);
            Imagen(raya, new Color(0f, 0f, 0f, 0.45f));
        }
        Inclinar(fondo.gameObject);
        return relleno;
    }

    // Texto con la letra del juego, contorno oscuro y sombra abajo (estilo Fortnite).
    public static Text Texto(RectTransform rt, string s, int tam, TextAnchor alineacion, Color color,
                             FontStyle estilo = FontStyle.Normal, bool sombra = true)
    {
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Fuente;
        t.text = s;
        t.fontSize = tam;
        t.alignment = alineacion;
        // Blanco puro → blanco hueso de la paleta.
        t.color = color == Color.white ? TextoPrincipal : color;
        // Anton ya es gruesa: la negrita falsa de Unity la empasta.
        t.fontStyle = fuenteGruesa && estilo == FontStyle.Bold ? FontStyle.Normal : estilo;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = fuenteGruesa ? 0.95f : 1f;
        t.raycastTarget = false;
        if (sombra)
        {
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = Contorno;
            float grosor = Mathf.Clamp(tam / 18f, 1.2f, 4f);
            o.effectDistance = new Vector2(grosor, -grosor);
            var s2 = rt.gameObject.AddComponent<Shadow>();
            s2.effectColor = new Color(0f, 0f, 0f, 0.5f);
            s2.effectDistance = new Vector2(0f, -grosor * 1.5f);
        }
        return t;
    }

    // Títulos grandes: inclinados como en Fortnite.
    public static Text Titulo(RectTransform rt, string s, int tam, Color color, TextAnchor alineacion = TextAnchor.MiddleCenter)
    {
        var t = Texto(rt, s, tam, alineacion, color, FontStyle.Bold);
        Inclinar(rt.gameObject);
        return t;
    }

    // Botón con relieve, inclinado y que crece con el mouse. Amarillo, azul y rojo de la paleta usan
    // sus cajas horneadas (amarillo → naranja, etc.); cualquier otro color tiñe la caja neutra.
    public static Button Boton(Transform padre, string texto, Vector2 pos, Vector2 tam, Color color, System.Action alPulsar)
    {
        var rt = Nodo("Botón " + texto, padre, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, tam);
        Caja? estilo = color == Amarillo ? Caja.Primario : color == AzulClaro ? Caja.Secundario : color == Rojo ? Caja.Peligro : (Caja?)null;
        Image img;
        if (estilo.HasValue)
        {
            img = Imagen(rt, Color.white, SpriteCaja(estilo.Value));
            img.type = Image.Type.Sliced;
        }
        else
        {
            img = Imagen(rt, color, Panel);
            img.type = Image.Type.Sliced;
        }
        // Sombra sólida abajo (relieve de botón) más la sombra paralela.
        Color solida = estilo == Caja.Primario ? H("#995C00") : Color.Lerp(color, Color.black, 0.55f);
        solida.a = 1f;
        Sombra(rt.gameObject, solida, 5f);
        Sombra(rt.gameObject, new Color(0f, 0f, 0f, 0.35f), 9f);
        Inclinar(rt.gameObject);
        img.raycastTarget = true;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var colores = b.colors;
        colores.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        colores.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
        colores.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
        colores.fadeDuration = 0.08f;
        b.colors = colores;
        b.onClick.AddListener(() => alPulsar());
        rt.gameObject.AddComponent<CrecerAlPasar>();
        bool claro = estilo == Caja.Primario || color.r * 0.3f + color.g * 0.59f + color.b * 0.11f > 0.62f;
        int tamLetra = Mathf.Clamp(Mathf.RoundToInt(tam.y * 0.42f), 18, 34);
        var t = Texto(Estirar(Nodo("Texto", rt, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), 6f), texto.ToUpperInvariant(), tamLetra,
                      TextAnchor.MiddleCenter, claro ? H("#2B180A") : TextoPrincipal, FontStyle.Bold, !claro);
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 12;
        t.resizeTextMaxSize = tamLetra;
        Inclinar(t.gameObject);
        return b;
    }

    // Ícono blanco teñido.
    public static Image Icono(RectTransform rt, Sprite sprite, Color color)
    {
        var img = Imagen(rt, color, sprite);
        img.preserveAspect = true;
        var o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = Contorno;
        o.effectDistance = new Vector2(2f, -2f);
        return img;
    }

    public static void Inclinar(GameObject go, float grados = Inclinacion)
    {
        var s = go.GetComponent<Sesgo>();
        if (s == null) s = go.AddComponent<Sesgo>();
        s.grados = grados;
    }

    public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
}

// Inclina la malla (paneles, barras, títulos): arriba se corre a la derecha, como en Fortnite.
public class Sesgo : BaseMeshEffect
{
    public float grados = UIFabrica.Inclinacion;

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || Mathf.Approximately(grados, 0f)) return;
        float centro = ((RectTransform)transform).rect.center.y;
        float k = Mathf.Tan(grados * Mathf.Deg2Rad);
        UIVertex v = default;
        for (int i = 0; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref v, i);
            v.position.x += (v.position.y - centro) * k;
            vh.SetUIVertex(v, i);
        }
    }
}

// Los botones crecen un poco con el mouse encima (tiempo real: también en la pausa).
public class CrecerAlPasar : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    float objetivo = 1f;
    public void OnPointerEnter(PointerEventData e) => objetivo = 1.07f;
    public void OnPointerExit(PointerEventData e) => objetivo = 1f;
    void OnDisable() { objetivo = 1f; transform.localScale = Vector3.one; }
    void Update()
    {
        float s = Mathf.MoveTowards(transform.localScale.x, objetivo, Time.unscaledDeltaTime * 1.2f);
        transform.localScale = new Vector3(s, s, 1f);
    }
}
