using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Antes de empezar (GDD 8): el jugador elige hasta 3 herramientas entre las desbloqueadas
// del día. Se dibuja encima de la pantalla de inicio de Héctor y, cuando la partida pasa a
// Jugando, equipa el cinturón con las elegidas (teclas 1–3 en ese orden).
// El cinturón de la escena trae TODAS las herramientas como hijas; aquí se filtran.
public class SeleccionHerramientas : MonoBehaviour
{
    public PartidaManager partida;
    public CinturonHerramientas cinturon;
    [Tooltip("Muestra < > para cambiar de día en la pantalla de inicio (pruebas y demo).")]
    public bool permitirCambiarDia = true;

    readonly List<Herramienta> todas = new();
    readonly List<Herramienta> elegidas = new();
    readonly List<(Herramienta h, Button b, Text t, Image img)> botones = new();
    GameObject canvas;
    Text titulo;

    void Awake()
    {
        if (partida == null) partida = FindAnyObjectByType<PartidaManager>();
        if (cinturon == null) cinturon = FindAnyObjectByType<CinturonHerramientas>();
        if (cinturon != null) todas.AddRange(cinturon.Herramientas);
        ElegirPorDefecto();
        if (partida != null) partida.EstadoCambiado += AlEstado;
    }

    void OnDestroy()
    {
        if (partida != null) partida.EstadoCambiado -= AlEstado;
    }

    void Start()
    {
        Construir();
        AlEstado(partida != null ? partida.Estado : EstadoPartida.Intro);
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
        if (canvas != null) canvas.SetActive(estado == EstadoPartida.Intro);
        // GDD 10.3: si la fila te expulsa se repite el día; si sobrevives al timbre, pasa al siguiente.
        if (estado == EstadoPartida.Terminada && partida != null && !partida.Derrota && !partida.ModoPruebaRendimiento)
            Semana.Avanzar();
        if (estado == EstadoPartida.Jugando && cinturon != null && !equipado)
        {
            equipado = true;
            // En el orden del cinturón, no en el orden en que se hizo clic.
            var orden = todas.FindAll(h => elegidas.Contains(h));
            foreach (var h in todas)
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

        const float ancho = 250f, alto = 80f, sep = 16f;
        float total = todas.Count * ancho + (todas.Count - 1) * sep;
        var fila = UIFabrica.Nodo("Herramientas", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(total, alto));

        titulo = UIFabrica.Texto(UIFabrica.Nodo("Título", canvas.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 112f), new Vector2(1200f, 40f)),
            "", 26, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);

        for (int i = 0; i < todas.Count; i++)
        {
            var h = todas[i];
            if (h == null || h.datos == null) continue;
            var b = UIFabrica.Boton(fila, h.datos.nombre, Vector2.zero, new Vector2(ancho, alto), Color.gray, () => Alternar(h));
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(i * (ancho + sep), 0f);
            var t = b.GetComponentInChildren<Text>();
            t.fontSize = 24;
            botones.Add((h, b, t, (Image)b.targetGraphic));
        }

        if (permitirCambiarDia)
        {
            var antes = UIFabrica.Boton(canvas.transform, "<", Vector2.zero, new Vector2(50f, 40f), new Color(0.25f, 0.28f, 0.35f), () => CambiarDia(-1));
            var despues = UIFabrica.Boton(canvas.transform, ">", Vector2.zero, new Vector2(50f, 40f), new Color(0.25f, 0.28f, 0.35f), () => CambiarDia(+1));
            Anclar((RectTransform)antes.transform, new Vector2(-640f, 112f));
            Anclar((RectTransform)despues.transform, new Vector2(640f, 112f));
        }
        Refrescar();
    }

    static void Anclar(RectTransform rt, Vector2 pos)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
    }

    void Refrescar()
    {
        if (titulo != null)
            titulo.text = $"{Semana.NombreHoy} · elige hasta {CinturonHerramientas.MaximoPorPartida} herramientas ({elegidas.Count}/{CinturonHerramientas.MaximoPorPartida})";
        foreach (var (h, b, t, img) in botones)
        {
            bool libre = Semana.Desbloqueada(h.datos);
            bool elegida = elegidas.Contains(h);
            int tecla = elegida ? todas.FindAll(x => elegidas.Contains(x)).IndexOf(h) + 1 : 0;
            b.interactable = libre;
            img.color = !libre ? new Color(0.15f, 0.15f, 0.18f, 0.9f)
                      : elegida ? Color.Lerp(h.datos.color, Color.black, 0.35f)
                      : new Color(0.3f, 0.32f, 0.38f, 0.95f);
            t.text = !libre ? $"{h.datos.nombre}\n<size=18>desde el {Semana.Nombre(h.datos.diaDesbloqueo).ToLower()}</size>"
                   : elegida ? $"[{tecla}] {h.datos.nombre}"
                   : h.datos.nombre;
            t.color = libre ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        }
    }
}
