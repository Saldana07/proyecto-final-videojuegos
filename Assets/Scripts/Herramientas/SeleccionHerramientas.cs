using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Antes de empezar (GDD 8): el jugador elige hasta 3 herramientas entre las desbloqueadas
// del día. Se dibuja encima de la pantalla de preparación de Héctor y, cuando la partida pasa a
// Jugando, equipa el cinturón con las elegidas (teclas 1–3 en ese orden).
// Héctor (estilo): tarjetas grandes con ícono, a qué facultad saca cada una y si está elegida.
// El cinturón de la escena trae TODAS las herramientas como hijas; aquí se filtran.
public class SeleccionHerramientas : MonoBehaviour
{
    public PartidaManager partida;
    public CinturonHerramientas cinturon;
    [Tooltip("Muestra < > para cambiar de día en la preparación (pruebas). Solo en el editor y en builds de desarrollo: en la build final no se puede saltar la semana.")]
    public bool permitirCambiarDia = true;

    readonly List<Herramienta> todas = new();
    readonly List<Herramienta> elegidas = new();
    readonly List<(Herramienta h, Button b, Text t, Image img, Image ico)> botones = new();
    GameObject canvas, panelTienda;
    Text titulo, txtTienda, txtDignidad;
    readonly List<(HerramientaData d, int i, Button b, Text t, Image img)> botonesMejora = new();

    void Awake()
    {
        if (partida == null) partida = FindAnyObjectByType<PartidaManager>();
        if (cinturon == null) cinturon = FindAnyObjectByType<CinturonHerramientas>();
        // Solo las de esta campaña: las recortadas (Silbato, Cámara) ni se muestran.
        if (cinturon != null)
            foreach (var h in cinturon.Herramientas)
                if (h != null && Semana.EnCampana(h.datos)) todas.Add(h);
        ElegirPorDefecto();
        if (partida != null)
        {
            partida.EstadoCambiado += AlEstado;
            partida.HistoriaCambiada += AlCambiarHistoria;
        }
    }

    void OnDestroy()
    {
        if (partida != null)
        {
            partida.EstadoCambiado -= AlEstado;
            partida.HistoriaCambiada -= AlCambiarHistoria;
        }
    }

    void Start()
    {
        Construir();
        AlEstado(partida != null ? partida.Estado : EstadoPartida.Intro);
    }

    // La selección aparece en la preparación (Héctor): no encima del título ni de las viñetas.
    void AlCambiarHistoria()
    {
        if (canvas != null && partida != null)
            canvas.SetActive(partida.EnPreparacion);
    }

    // Las primeras 3 desbloqueadas, en el orden del cinturón (agua, megáfono, silbato...).
    void ElegirPorDefecto()
    {
        elegidas.Clear();
        foreach (var h in todas)
            if (h != null && Semana.Desbloqueada(h.datos) && elegidas.Count < CinturonHerramientas.MaximoPorPartida)
                elegidas.Add(h);
    }

    void AlEstado(EstadoPartida estado)
    {
        if (canvas != null) canvas.SetActive(estado == EstadoPartida.Intro && (partida == null || partida.EnPreparacion));
        // GDD 10.3: si la fila te expulsa o llegas tarde al parcial se repite el día; si no, pasa al siguiente.
        if (estado == EstadoPartida.Terminada && partida != null && !partida.ModoPruebaRendimiento)
        {
            Semana.Dignidad += partida.Stats.dignidad;   // se guarda aunque se repita el día
            if (!partida.PierdeElDia) Semana.Avanzar();
        }
        if (estado == EstadoPartida.Jugando && cinturon != null && !equipado)
        {
            equipado = true;
            // En el orden del cinturón, no en el orden en que se hizo clic.
            var orden = todas.FindAll(h => elegidas.Contains(h));
            foreach (var h in cinturon.Herramientas)   // también apaga las recortadas
                if (h != null) h.gameObject.SetActive(orden.Contains(h));
            cinturon.Equipar(orden);
        }
    }
    bool equipado;

    void Alternar(Herramienta h)
    {
        if (!Semana.Desbloqueada(h.datos)) return;
        if (elegidas.Contains(h)) elegidas.Remove(h);
        else if (elegidas.Count < CinturonHerramientas.MaximoPorPartida) elegidas.Add(h);
        Refrescar();
    }

    void CambiarDia(int paso)
    {
        Semana.Dia = Semana.Dia + paso;
        ElegirPorDefecto();
        Refrescar();
    }

    // =============================== Interfaz ===============================

    void Construir()
    {
        if (todas.Count == 0) return;
        canvas = new GameObject("Selección de herramientas (Carlos)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.transform.SetParent(transform, false);
        var c = canvas.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 20;   // encima del HUD de Héctor (10)
        var escala = canvas.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;

        const float ancho = 236f, alto = 300f, sep = 18f;
        float total = todas.Count * ancho + (todas.Count - 1) * sep;
        var fila = UIFabrica.Nodo("Herramientas", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(total, alto));

        titulo = UIFabrica.Titulo(UIFabrica.Nodo("Título", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(1200f, 50f)),
            "", 36, Color.white);

        for (int i = 0; i < todas.Count; i++)
        {
            var h = todas[i];
            if (h == null || h.datos == null) continue;
            var b = UIFabrica.Boton(fila, "", Vector2.zero, new Vector2(ancho, alto), Color.gray, () => Alternar(h));
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(i * (ancho + sep), 0f);
            // Tarjeta: ícono arriba, nombre y a quién saca abajo.
            Image ico = null;
            if (h.datos.icono != null)
            {
                ico = UIFabrica.Imagen(UIFabrica.Nodo("Ícono", rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(130f, 130f)), Color.white, h.datos.icono);
                ico.preserveAspect = true;
            }
            var t = b.GetComponentInChildren<Text>();
            var trt = t.rectTransform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, ico != null ? 0.5f : 1f);
            trt.offsetMin = new Vector2(12f, 12f);
            trt.offsetMax = new Vector2(-12f, -4f);
            t.resizeTextForBestFit = false;
            t.fontSize = 26;
            t.alignment = TextAnchor.MiddleCenter;
            t.lineSpacing = 1.05f;
            botones.Add((h, b, t, (Image)b.targetGraphic, ico));
        }

        if (permitirCambiarDia && Debug.isDebugBuild)
        {
            var antes = UIFabrica.Boton(canvas.transform, "<", Vector2.zero, new Vector2(50f, 40f), new Color(0.25f, 0.28f, 0.35f), () => CambiarDia(-1));
            var despues = UIFabrica.Boton(canvas.transform, ">", Vector2.zero, new Vector2(50f, 40f), new Color(0.25f, 0.28f, 0.35f), () => CambiarDia(+1));
            // Junto a la placa del día de la preparación (Héctor).
            Anclar((RectTransform)antes.transform, new Vector2(-220f, -140f));
            Anclar((RectTransform)despues.transform, new Vector2(220f, -140f));
        }

        var abrir = UIFabrica.Boton(canvas.transform, "Tienda", Vector2.zero, new Vector2(300f, 56f), new Color(0.55f, 0.42f, 0.1f), () => panelTienda.SetActive(!panelTienda.activeSelf));
        var rtAbrir = (RectTransform)abrir.transform;
        rtAbrir.anchorMin = rtAbrir.anchorMax = rtAbrir.pivot = new Vector2(1f, 0f);
        rtAbrir.anchoredPosition = new Vector2(-30f, 30f);
        txtTienda = abrir.GetComponentInChildren<Text>();
        txtTienda.fontSize = 24;
        ConstruirTienda();
        Refrescar();
    }

    // Tienda entre días (GDD 8): 2 mejoras por herramienta, se pagan con la Dignidad guardada.
    void ConstruirTienda()
    {
        var rt = UIFabrica.Nodo("Tienda", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1240f, 640f));
        var fondo = UIFabrica.CajaEstilo(rt, UIFabrica.Caja.Panel);
        fondo.raycastTarget = true;
        // Un botón sin acción: así el clic en el fondo de la tienda no empieza la partida.
        rt.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
        panelTienda = rt.gameObject;

        UIFabrica.Texto(UIFabrica.Nodo("Título", rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(1100f, 50f)),
            "Tienda de mejoras", 40, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.2f), FontStyle.Bold);
        txtDignidad = UIFabrica.Texto(UIFabrica.Nodo("Dignidad", rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(1100f, 36f)),
            "", 26, TextAnchor.MiddleCenter, Color.white);

        float y = -120f;
        foreach (var h in todas)
        {
            if (h == null || h.datos == null || h.datos.mejoras == null || h.datos.mejoras.Length == 0) continue;
            UIFabrica.Texto(UIFabrica.Nodo(h.datos.nombre, rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, y), new Vector2(260f, 80f)),
                h.datos.nombre, 26, TextAnchor.MiddleLeft, h.datos.color, FontStyle.Bold);
            for (int i = 0; i < h.datos.mejoras.Length && i < 2; i++)
            {
                var d = h.datos;
                int indice = i;
                var b = UIFabrica.Boton(rt, "", Vector2.zero, new Vector2(450f, 80f), Color.gray, () => { if (Mejoras.Comprar(d, indice)) AlComprar(); });
                var brt = (RectTransform)b.transform;
                brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0f, 1f);
                brt.anchoredPosition = new Vector2(300f + i * 465f, y);
                var t = b.GetComponentInChildren<Text>();
                t.fontSize = 20;
                botonesMejora.Add((d, indice, b, t, (Image)b.targetGraphic));
            }
            y -= 92f;
        }

        var cerrar = UIFabrica.Boton(rt, "Cerrar", Vector2.zero, new Vector2(200f, 50f), new Color(0.3f, 0.32f, 0.4f), () => panelTienda.SetActive(false));
        var crt = (RectTransform)cerrar.transform;
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0f);
        crt.anchoredPosition = new Vector2(0f, 16f);
        panelTienda.SetActive(false);
    }

    void AlComprar()
    {
        foreach (var h in todas) if (h != null) h.AplicarMejoras();
        Refrescar();
    }

    // Facultades (que ya aparecieron esta semana) a las que esta herramienta expulsa.
    string QuienesSaca(HerramientaData d)
    {
        var spawner = partida != null ? partida.spawner : null;
        if (spawner == null || spawner.facultades == null) return "—";
        var nombres = new List<string>();
        foreach (var f in spawner.facultades)
            if (f != null && f.counter == d.tipo && f.diaAparicion <= Semana.Dia + 1) nombres.Add(f.nombre);
        return nombres.Count > 0 ? string.Join(", ", nombres).ToUpperInvariant() : "—";
    }

    static void Anclar(RectTransform rt, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
    }

    void Refrescar()
    {
        if (txtTienda != null) txtTienda.text = $"Tienda · Dignidad {Semana.Dignidad}";
        if (txtDignidad != null) txtDignidad.text = $"Tienes {Semana.Dignidad} de Dignidad guardada · es la misma que paga los aliados (Q) en la partida";
        foreach (var (d, i, b, t, img) in botonesMejora)
        {
            var m = d.mejoras[i];
            bool comprada = Mejoras.Comprada(d, i);
            bool libre = Semana.Desbloqueada(d);
            bool alcanza = Mejoras.PuedeComprar(d, i);
            b.interactable = alcanza;
            img.color = comprada ? new Color(0.15f, 0.45f, 0.2f) : alcanza ? new Color(0.35f, 0.3f, 0.12f) : new Color(0.18f, 0.18f, 0.22f);
            t.text = comprada ? $"<b>{m.nombre}</b> (comprada)\n<size=16>{m.descripcion}</size>"
                   : !libre ? $"<b>{m.nombre}</b>\n<size=16>se desbloquea el {Semana.Nombre(d.diaDesbloqueo).ToLower()}</size>"
                   : $"<b>{m.nombre}</b> · {m.costo}\n<size=16>{m.descripcion}</size>";
            t.color = alcanza || comprada ? Color.white : new Color(1f, 1f, 1f, 0.55f);
        }
        if (titulo != null)
            titulo.text = $"ELIGE HASTA {CinturonHerramientas.MaximoPorPartida} HERRAMIENTAS  ({elegidas.Count}/{CinturonHerramientas.MaximoPorPartida})";
        foreach (var (h, b, t, img, ico) in botones)
        {
            bool libre = Semana.Desbloqueada(h.datos);
            bool elegida = elegidas.Contains(h);
            int tecla = elegida ? todas.FindAll(x => elegidas.Contains(x)).IndexOf(h) + 1 : 0;
            b.interactable = libre;
            // Elegida = ranura activa (azul); libre = común; bloqueada = común apagada.
            img.sprite = UIFabrica.SpriteCaja(elegida ? UIFabrica.Caja.RanuraActiva : UIFabrica.Caja.RanuraComun);
            img.color = libre ? Color.white : new Color(0.55f, 0.55f, 0.6f, 0.9f);
            if (ico != null) ico.color = libre ? Color.white : new Color(0.3f, 0.3f, 0.36f, 0.8f);
            string nombre = h.datos.nombre.ToUpperInvariant();
            t.text = !libre ? $"{nombre}\n<size=18>DESDE EL {Semana.Nombre(h.datos.diaDesbloqueo).ToUpperInvariant()}</size>"
                   : $"{nombre}\n<size=17>SACA A: {QuienesSaca(h.datos)}</size>\n<size=20>{(elegida ? $"[{tecla}] LA LLEVAS" : "CLIC PARA LLEVARLA")}</size>";
            t.color = libre ? Color.white : new Color(1f, 1f, 1f, 0.5f);
        }
    }
}
