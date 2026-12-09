using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// HUD de la partida (GDD 12.2) y pantallas de título, historia, preparación, pausa y resultados (GDD 10). Dueño: Héctor.
// Flujo: TÍTULO (Jugar / Guía / Opciones) → HISTORIA del día → PREPARACIÓN (elegir herramientas, ¡A LA FILA!) → partida.
// La guía (pestañas) y las opciones son menús emergentes en su propio canvas, encima de todo.
// Estilo tipo Fortnite (UIFabrica): letra Anton con contorno, paneles azules inclinados, barras segmentadas.
//  · Arriba al centro: reloj 10:00 → 12:00 y fase.        · Arriba a la izquierda: Paciencia y Escándalo.
//  · Arriba a la derecha: frustrados, infiltrados, Dignidad. · Abajo a la derecha: herramientas (como el inventario de Fortnite).
//  · Sobre cada colado: barra de Vergüenza y de Intento.   · Bordes: flechas hacia colados fuera de vista.
//  · Debajo de las estadísticas: menú de aliados (Q) y "!" sobre los colados que ve un Sapo.
// Todo se arma en código para no depender de prefabs. Solo lee al PartidaManager y al CinturonHerramientas.
public class HUDPartida : MonoBehaviour
{
    public PartidaManager partida;
    public CinturonHerramientas cinturon;
    public MedidorRendimiento medidor;
    public AliadosPartida aliados;

    static readonly Color Panel = UIFabrica.AzulPanel;
    static readonly Color Tenue = UIFabrica.TextoSecundario;
    static readonly Color Amarillo = UIFabrica.Amarillo;
    static readonly Color Rojo = UIFabrica.Rojo;
    static readonly Color Verde = UIFabrica.Verde;
    static readonly Color Morado = UIFabrica.Morado;
    static readonly Color Rosa = new Color(1f, 0.35f, 0.65f);
    static readonly Color Gris = UIFabrica.TextoSecundario;   // texto apagado en rich text (sin alfa)
    static readonly Color Pizarra = new Color(0.33f, 0.4f, 0.53f);  // botones neutros

    RectTransform raiz, capaJuego, raizMenus;
    Camera cam;

    // Arriba
    Text reloj, fase, txtAlmuerzo, txtPaciencia, txtEscandalo, txtStats, txtStatsNum;
    Image barraPaciencia, barraEscandalo, barraDia, destelloPaciencia;
    float pacienciaMostrada = -1f;

    // Herramientas
    class Ranura { public Herramienta h; public RectTransform rt; public Image fondo, recarga, icono; public Text nombre, estado; public bool activa; }
    readonly List<Ranura> ranuras = new List<Ranura>();
    RectTransform barraHerramientas;
    Text txtManos, txtActual;

    // Sobre los colados
    class Marca { public RectTransform rt; public Image verguenza, intento; public GameObject filaIntento; public GameObject evidencia, sapo; public Text facultad; }
    readonly List<Marca> marcas = new List<Marca>();
    readonly List<RectTransform> flechas = new List<RectTransform>();
    readonly List<Estudiante> colados = new List<Estudiante>();
    RectTransform capaMundo;
    // Bebedero: flecha y letrero cuando a una herramienta se le acaba la munición.
    RectTransform marcaBebedero, flechaBebedero;
    Bebedero[] bebederos;

    // Avisos
    class Aviso { public RectTransform rt; public Text t; public Vector3 mundo; public float vida; }
    readonly List<Aviso> avisos = new List<Aviso>();
    Text banner;
    float bannerVida;

    // Pantallas
    GameObject panelTitulo, panelIntro, panelPausa, panelFin, panelHistoria;
    Text historiaTexto, historiaPaso, diaIntro, objetivoIntro;
    // Historieta: imagen a pantalla completa de la viñeta y el recuadro del texto.
    RawImage historiaImagen;
    Image historiaVelo, historiaFondoCaja;
    RectTransform historiaCaja;
    float inicioVineta;
    // Menús emergentes
    GameObject menuGuia, menuOpciones;
    Text textoGuia, txtVolumen, txtPantalla, txtVerFps;
    Image barraVolumen, fundido;
    readonly Button[] pestanas = new Button[3];
    int pestana;
    float fundidoAlfa;
    const string ClaveVolumen = "opciones_volumen";
    int diaReglas = -1;
    Text finTitulo, finRango, finEfectividad, finCuerpo, finAlmuerzo, finHistoria, finBoton;
    Text txtFps;
    // Aliados
    RectTransform panelAliados;
    GameObject aliadosAbierto, aliadosCerrado;
    Text txtAliadosCerrado, txtAliadosDignidad;
    readonly Text[] aliNombre = new Text[4], aliCosto = new Text[4], aliDetalle = new Text[4];
    readonly Image[] aliTecla = new Image[4];
    static readonly TipoAliado[] OrdenAliados = { TipoAliado.Sapo, TipoAliado.Vendedor, TipoAliado.Chismoso, TipoAliado.Vigilante };
    static readonly string[] QueHaceAliado = { "Marca a los colados cerca", "Tapa el paso 15 s", "Avergüenza a los que se meten", "Saca a los que se meten" };
    const float AltoAliadosAbierto = 352f, AltoAliadosCerrado = 50f;
    bool verFps;
    readonly StringBuilder sb = new StringBuilder(256);

    void Awake()
    {
        if (partida == null) partida = FindAnyObjectByType<PartidaManager>();
        if (cinturon == null) cinturon = FindAnyObjectByType<CinturonHerramientas>();
        if (medidor == null) medidor = FindAnyObjectByType<MedidorRendimiento>();
        if (aliados == null) aliados = FindAnyObjectByType<AliadosPartida>();
        AsegurarEventSystem();
        AudioListener.volume = PlayerPrefs.GetFloat(ClaveVolumen, 1f);
        Construir();
    }

    void OnEnable()
    {
        Estudiante.OnCambioEstado += AlCambioEstado;
        Estudiante.OnResistio += AlResistir;
        if (partida != null)
        {
            partida.EstadoCambiado += AlEstado;
            partida.HistoriaCambiada += AlCambiarHistoria;
            partida.Evento += AlEvento;
        }
        if (aliados != null) aliados.Aviso += AlAvisoAliado;
    }

    void OnDisable()
    {
        Estudiante.OnCambioEstado -= AlCambioEstado;
        Estudiante.OnResistio -= AlResistir;
        if (partida != null)
        {
            partida.EstadoCambiado -= AlEstado;
            partida.HistoriaCambiada -= AlCambiarHistoria;
            partida.Evento -= AlEvento;
        }
        if (aliados != null) aliados.Aviso -= AlAvisoAliado;
    }

    void Start() => AlEstado(partida != null ? partida.Estado : EstadoPartida.Jugando);

    // =============================== Construcción ===============================

    static void AsegurarEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        DontDestroyOnLoad(go);
    }

    void Construir()
    {
        var canvasGo = new GameObject("HUD (Héctor)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var escala = canvasGo.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        raiz = (RectTransform)canvasGo.transform;

        // Lo que sigue a los colados va debajo de todo lo demás.
        capaMundo = UIFabrica.Estirar(UIFabrica.Nodo("Sobre los colados", raiz, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero));
        // El HUD del juego (reloj, barras, estadísticas, herramientas) solo se ve jugando o en la pausa.
        capaJuego = UIFabrica.Estirar(UIFabrica.Nodo("HUD del juego", raiz, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero));

        // Menús emergentes y fundido: canvas propio por encima de la selección de Carlos (20).
        var menusGo = new GameObject("Menús emergentes (Héctor)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        menusGo.transform.SetParent(transform, false);
        var cm = menusGo.GetComponent<Canvas>();
        cm.renderMode = RenderMode.ScreenSpaceOverlay;
        cm.sortingOrder = 30;
        var em = menusGo.GetComponent<CanvasScaler>();
        em.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        em.referenceResolution = new Vector2(1920f, 1080f);
        em.matchWidthOrHeight = 0.5f;
        raizMenus = (RectTransform)menusGo.transform;

        ConstruirBebedero();
        ConstruirReloj();
        ConstruirBarras();
        ConstruirStats();
        ConstruirAliados();
        barraHerramientas = UIFabrica.Nodo("Herramientas", capaJuego, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 28f), new Vector2(420f, 128f));
        // Encima del inventario: el nombre de lo que tienes en la mano (o "manos libres").
        txtActual = UIFabrica.Titulo(UIFabrica.Nodo("En la mano", barraHerramientas, new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 34f), new Vector2(600f, 44f)),
            "", 34, Color.white, TextAnchor.LowerRight);
        txtManos = UIFabrica.Texto(UIFabrica.Nodo("Manos libres", barraHerramientas, new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 6f), new Vector2(600f, 28f)),
            "", 20, TextAnchor.LowerRight, Tenue);

        var b = UIFabrica.Nodo("Banner", raiz, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(1500f, 130f));
        banner = UIFabrica.Titulo(b, "", 76, Amarillo);

        var f = UIFabrica.Nodo("FPS", raiz, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 16f), new Vector2(520f, 120f));
        txtFps = UIFabrica.Texto(f, "", 22, TextAnchor.LowerLeft, Color.white);
        txtFps.gameObject.SetActive(false);

        ConstruirTitulo();
        ConstruirIntro();
        ConstruirHistoria();
        ConstruirPausa();
        ConstruirFin();
        ConstruirGuia();
        ConstruirOpciones();
        fundido = UIFabrica.Imagen(UIFabrica.Estirar(UIFabrica.Nodo("Fundido", raizMenus, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero)), new Color(0.02f, 0.03f, 0.07f, 0f));
        fundido.gameObject.SetActive(false);
    }

    void ConstruirReloj()
    {
        var p = UIFabrica.Nodo("Reloj", capaJuego, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(380f, 150f));
        UIFabrica.CajaEstilo(p, UIFabrica.Caja.Panel, true);
        UIFabrica.Icono(UIFabrica.Nodo("Ícono", p, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -16f), new Vector2(44f, 44f)), UIFabrica.Reloj, Amarillo);
        reloj = UIFabrica.Titulo(UIFabrica.Nodo("Hora", p, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(18f, -4f), new Vector2(320f, 70f)),
            "10:00 a. m.", 56, Color.white);
        fase = UIFabrica.Texto(UIFabrica.Nodo("Fase", p, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(360f, 30f)),
            "", 24, TextAnchor.MiddleCenter, Amarillo);
        // El porqué de la partida (GDD 2.1): a qué hora te servirías con los colados de ahora.
        txtAlmuerzo = UIFabrica.Texto(UIFabrica.Nodo("Almuerzo", p, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(360f, 28f)),
            "", 22, TextAnchor.MiddleCenter, Color.white);
        var fondo = UIFabrica.Nodo("Día", p, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(320f, 10f));
        barraDia = UIFabrica.BarraSegmentada(fondo, Amarillo, 8);
    }

    // Arriba a la izquierda, como la vida y el escudo de Fortnite: ícono, número grande y barra segmentada.
    void ConstruirBarras()
    {
        var p = UIFabrica.Nodo("Barras", capaJuego, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -22f), new Vector2(460f, 150f));
        UIFabrica.CajaEstilo(p, UIFabrica.Caja.Panel, true);

        UIFabrica.Icono(UIFabrica.Nodo("Ícono paciencia", p, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -14f), new Vector2(46f, 46f)), UIFabrica.Corazon, Verde);
        txtPaciencia = UIFabrica.Texto(UIFabrica.Nodo("Paciencia", p, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(74f, -8f), new Vector2(370f, 30f)),
            "PACIENCIA DE LA FILA", 22, TextAnchor.MiddleLeft, Color.white);
        var f1 = UIFabrica.Nodo("Fondo paciencia", p, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(74f, -40f), new Vector2(366f, 24f));
        barraPaciencia = UIFabrica.BarraSegmentada(f1, Verde, 10);
        destelloPaciencia = UIFabrica.Imagen(UIFabrica.Estirar(UIFabrica.Nodo("Destello", f1, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), -3f), new Color(1f, 0.2f, 0.2f, 0f));

        UIFabrica.Icono(UIFabrica.Nodo("Ícono escándalo", p, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -84f), new Vector2(46f, 46f)), UIFabrica.Alerta, Morado);
        UIFabrica.Texto(UIFabrica.Nodo("!", p, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -90f), new Vector2(46f, 40f)),
            "!", 26, TextAnchor.MiddleCenter, UIFabrica.Contorno, FontStyle.Bold, false);
        txtEscandalo = UIFabrica.Texto(UIFabrica.Nodo("Escándalo", p, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(74f, -78f), new Vector2(370f, 30f)),
            "ESCÁNDALO", 22, TextAnchor.MiddleLeft, Color.white);
        var f2 = UIFabrica.Nodo("Fondo escándalo", p, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(74f, -110f), new Vector2(366f, 18f));
        barraEscandalo = UIFabrica.BarraSegmentada(f2, Morado, 10);
    }

    // Etiquetas a la izquierda y números en una columna fija a la derecha.
    void ConstruirStats()
    {
        var p = UIFabrica.Nodo("Estadísticas", capaJuego, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -22f), new Vector2(330f, 136f));
        UIFabrica.CajaEstilo(p, UIFabrica.Caja.Panel, true);
        txtStats = UIFabrica.Texto(UIFabrica.Estirar(UIFabrica.Nodo("Etiquetas", p, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), 18f),
            "FRUSTRADOS\nDELANTE\nDIGNIDAD HOY", 24, TextAnchor.MiddleLeft, Tenue);
        txtStats.lineSpacing = 1.25f;
        txtStatsNum = UIFabrica.Texto(UIFabrica.Estirar(UIFabrica.Nodo("Números", p, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), 18f),
            "", 30, TextAnchor.MiddleRight, Color.white);
        txtStatsNum.lineSpacing = 1f;
    }

    // Debajo de las estadísticas: cerrado es una pista ("Q · Aliados"), abierto es la lista.
    // Debajo de las estadísticas. Cerrado: "Q  ALIADOS" y los que siguen activos. Abierto: una fila por
    // aliado con su tecla, nombre, costo a la derecha y debajo qué hace (o por qué no se puede).
    void ConstruirAliados()
    {
        panelAliados = UIFabrica.Nodo("Aliados", capaJuego, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -172f), new Vector2(360f, AltoAliadosCerrado));
        UIFabrica.CajaEstilo(panelAliados, UIFabrica.Caja.Panel);

        aliadosCerrado = UIFabrica.Estirar(UIFabrica.Nodo("Cerrado", panelAliados, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero)).gameObject;
        txtAliadosCerrado = UIFabrica.Texto(UIFabrica.Estirar(UIFabrica.Nodo("Texto", aliadosCerrado.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), 14f),
            "", 24, TextAnchor.MiddleLeft, Color.white);
        txtAliadosCerrado.horizontalOverflow = HorizontalWrapMode.Overflow;

        var abierto = UIFabrica.Estirar(UIFabrica.Nodo("Abierto", panelAliados, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero));
        aliadosAbierto = abierto.gameObject;
        UIFabrica.Texto(UIFabrica.Nodo("Título", abierto, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -10f), new Vector2(170f, 36f)),
            "ALIADOS", 30, TextAnchor.MiddleLeft, Amarillo);
        txtAliadosDignidad = UIFabrica.Texto(UIFabrica.Nodo("Dignidad", abierto, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -10f), new Vector2(180f, 36f)),
            "", 24, TextAnchor.MiddleRight, Color.white);
        txtAliadosDignidad.horizontalOverflow = HorizontalWrapMode.Overflow;
        for (int i = 0; i < 4; i++)
        {
            float y = -56f - i * 66f;
            var fila = UIFabrica.Nodo("Fila " + (i + 1), abierto, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, y), new Vector2(336f, 60f));
            var tecla = UIFabrica.Nodo("Tecla", fila, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -2f), new Vector2(34f, 34f));
            aliTecla[i] = UIFabrica.PanelEstilo(tecla, new Color(0.04f, 0.06f, 0.11f, 0.95f));
            UIFabrica.Texto(UIFabrica.Estirar(UIFabrica.Nodo("Número", tecla, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero)),
                (i + 1).ToString(), 24, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold, false);
            aliNombre[i] = UIFabrica.Texto(UIFabrica.Nodo("Nombre", fila, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46f, 0f), new Vector2(220f, 36f)),
                AliadosPartida.Nombre(OrdenAliados[i]).ToUpperInvariant(), 26, TextAnchor.MiddleLeft, Color.white);
            aliNombre[i].horizontalOverflow = HorizontalWrapMode.Overflow;
            aliCosto[i] = UIFabrica.Texto(UIFabrica.Nodo("Costo", fila, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(70f, 36f)),
                "", 28, TextAnchor.MiddleRight, Amarillo);
            aliDetalle[i] = UIFabrica.Texto(UIFabrica.Nodo("Detalle", fila, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46f, -34f), new Vector2(290f, 26f)),
                "", 20, TextAnchor.MiddleLeft, Tenue);
            aliDetalle[i].horizontalOverflow = HorizontalWrapMode.Overflow;
        }
        UIFabrica.Texto(UIFabrica.Nodo("Cerrar", abierto, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(320f, 28f)),
            "Q  CERRAR", 22, TextAnchor.MiddleCenter, Tenue);
        aliadosAbierto.SetActive(false);
        panelAliados.gameObject.SetActive(false);
    }

    // Pantalla completa. Los menús llevan el degradado azul → morado; la historia, un velo oscuro.
    GameObject Pantalla(string nombre, float alfa, bool menu = true, RectTransform padre = null)
    {
        var rt = UIFabrica.Estirar(UIFabrica.Nodo(nombre, padre != null ? padre : raiz, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero));
        var img = menu ? UIFabrica.Imagen(rt, new Color(1f, 1f, 1f, alfa), UIFabrica.FondoMenu)
                       : UIFabrica.Imagen(rt, new Color(0.03f, 0.04f, 0.1f, alfa));
        img.raycastTarget = true;   // mientras se ve, bloquea el clic del juego
        rt.gameObject.SetActive(false);
        return rt.gameObject;
    }

    // Pantalla de título: limpia, solo el logo y tres botones.
    void ConstruirTitulo()
    {
        panelTitulo = Pantalla("Título", 0.9f);
        var t = panelTitulo.transform;
        UIFabrica.Titulo(UIFabrica.Nodo("Logo", t, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1600f, 180f)),
            "¡NO TE ME COLÉS!", 150, Amarillo);
        UIFabrica.Texto(UIFabrica.Nodo("Lema", t, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1400f, 44f)),
            "LA FILA DEL ALMUERZO ES UN CAMPO DE BATALLA", 30, TextAnchor.MiddleCenter, Tenue);
        UIFabrica.Boton(t, "Jugar", new Vector2(0f, -10f), new Vector2(480f, 96f), Amarillo, () => partida.SalirTitulo());
        UIFabrica.Boton(t, "Guía / Facultades", new Vector2(0f, -126f), new Vector2(480f, 76f), UIFabrica.AzulClaro, () => AbrirGuia(0));
        UIFabrica.Boton(t, "Opciones", new Vector2(0f, -220f), new Vector2(480f, 76f), Pizarra, AbrirOpciones);
        UIFabrica.Texto(UIFabrica.Nodo("Pie", t, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1400f, 30f)),
            "Universidad del Valle · Enter para jugar", 20, TextAnchor.MiddleCenter, Tenue);
    }

    // Preparación del día: aquí se eligen las herramientas (tarjetas de Carlos, encima) y se sale a la fila.
    void ConstruirIntro()
    {
        panelIntro = Pantalla("Preparación", 0.9f);
        var t = panelIntro.transform;
        UIFabrica.Titulo(UIFabrica.Nodo("Título", t, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1200f, 90f)),
            "PREPARA TU DÍA", 72, Color.white);
        var placa = UIFabrica.Nodo("Placa del día", t, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(320f, 56f));
        UIFabrica.CajaEstilo(placa, UIFabrica.Caja.Primario, true);
        diaIntro = UIFabrica.Texto(UIFabrica.Estirar(UIFabrica.Nodo("Día", placa, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero)),
            "", 32, TextAnchor.MiddleCenter, new Color(0.17f, 0.09f, 0.04f), FontStyle.Bold, false);
        UIFabrica.Inclinar(diaIntro.gameObject);
        objetivoIntro = UIFabrica.Texto(UIFabrica.Nodo("Objetivo", t, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -212f), new Vector2(1500f, 40f)),
            "", 26, TextAnchor.MiddleCenter, Tenue);

        var fila = UIFabrica.Boton(t, "¡A la fila!", Vector2.zero, new Vector2(460f, 92f), Amarillo, () => partida.Empezar());
        var rf = (RectTransform)fila.transform;
        rf.anchorMin = rf.anchorMax = new Vector2(0.5f, 0f);
        rf.anchoredPosition = new Vector2(0f, 120f);
        var guia = UIFabrica.Boton(t, "Guía", Vector2.zero, new Vector2(220f, 60f), UIFabrica.AzulClaro, () => AbrirGuia(1));
        var rg = (RectTransform)guia.transform;
        rg.anchorMin = rg.anchorMax = new Vector2(0f, 0f);
        rg.anchoredPosition = new Vector2(150f, 60f);
        ArmarReglas();
    }

    // Escena de apertura. Con historieta (imágenes en Resources/Historia/<día>): cada viñeta a
    // pantalla completa, con un acercamiento lento, y el texto en un recuadro semitransparente
    // abajo. Sin imágenes: la escena del juego se ve detrás y el texto va en el recuadro.
    void ConstruirHistoria()
    {
        panelHistoria = Pantalla("Historia", 0.35f, false);
        var t = panelHistoria.transform;
        historiaVelo = panelHistoria.GetComponent<Image>();
        // La imagen cubre toda la pantalla sin deformarse (recorta lo que sobre si no es 16:9).
        var marcoImagen = UIFabrica.Estirar(UIFabrica.Nodo("Viñeta", t, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero));
        marcoImagen.gameObject.AddComponent<RectMask2D>();
        var rtImagen = UIFabrica.Nodo("Imagen", marcoImagen, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f));
        historiaImagen = rtImagen.gameObject.AddComponent<RawImage>();
        historiaImagen.raycastTarget = false;
        var ajuste = rtImagen.gameObject.AddComponent<AspectRatioFitter>();
        ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        ajuste.aspectRatio = 16f / 9f;
        historiaImagen.gameObject.SetActive(false);

        historiaCaja = UIFabrica.Nodo("Recuadro", t, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(1400f, 260f));
        historiaFondoCaja = UIFabrica.CajaEstilo(historiaCaja, UIFabrica.Caja.Panel, true);
        var caja = historiaCaja;
        var franja = UIFabrica.Nodo("Borde", caja, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(1360f, 6f));
        UIFabrica.Imagen(franja, Amarillo);
        UIFabrica.Inclinar(franja.gameObject);
        historiaTexto = UIFabrica.Texto(UIFabrica.Estirar(UIFabrica.Nodo("Texto", caja, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), 44f),
            "", 36, TextAnchor.MiddleLeft, Color.white);
        historiaTexto.lineSpacing = 1.05f;
        historiaTexto.resizeTextForBestFit = true;   // los textos largos se achican en vez de salirse
        historiaTexto.resizeTextMinSize = 22;
        historiaTexto.resizeTextMaxSize = 36;
        historiaPaso = UIFabrica.Texto(UIFabrica.Nodo("Paso", caja, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 14f), new Vector2(700f, 30f)),
            "", 22, TextAnchor.LowerRight, Amarillo);
        var seguir = UIFabrica.Texto(UIFabrica.Nodo("Seguir", t, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(900f, 34f)),
            "CLIC O ENTER PARA SEGUIR  ·  ESC PARA SALTAR", 24, TextAnchor.MiddleCenter, Amarillo);
        seguir.gameObject.AddComponent<Parpadeo>();
    }

    void AlCambiarHistoria()
    {
        if (partida == null) return;
        bool intro = partida.Estado == EstadoPartida.Intro;
        panelTitulo.SetActive(intro && partida.EnTitulo);
        panelHistoria.SetActive(intro && partida.EnHistoria);
        panelIntro.SetActive(intro && partida.EnPreparacion);
        if (partida.EnHistoria)
        {
            historiaTexto.text = partida.TextoHistoria;
            historiaPaso.text = $"{partida.NombreDia} · {partida.PasoHistoria + 1} / {partida.TotalHistoria}";
            var imagen = partida.ImagenHistoria;
            bool historieta = imagen != null;
            historiaImagen.texture = imagen;
            historiaImagen.gameObject.SetActive(historieta);
            historiaImagen.color = new Color(1f, 1f, 1f, 0f);   // entra con un fundido corto
            historiaImagen.rectTransform.localScale = Vector3.one;
            inicioVineta = Time.unscaledTime;
            // Con historieta: fondo negro detrás y un recuadro más angosto y transparente, para que se vea el dibujo.
            historiaVelo.color = historieta ? new Color(0.01f, 0.01f, 0.02f, 1f) : new Color(0.03f, 0.04f, 0.1f, 0.35f);
            historiaCaja.sizeDelta = historieta ? new Vector2(1240f, 220f) : new Vector2(1400f, 260f);
            historiaCaja.anchoredPosition = historieta ? new Vector2(0f, 70f) : new Vector2(0f, 64f);
            historiaFondoCaja.color = new Color(1f, 1f, 1f, historieta ? 0.72f : 0.92f);
            historiaTexto.resizeTextMaxSize = historieta ? 34 : 36;
        }
    }

    // La viñeta entra con un fundido y se acerca despacio (tiempo real: en la intro el juego está en pausa).
    void AnimarVineta()
    {
        if (!panelHistoria.activeSelf || !historiaImagen.gameObject.activeSelf) return;
        float t = Time.unscaledTime - inicioVineta;
        historiaImagen.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 0.35f));
        float escala = 1f + 0.05f * Mathf.Clamp01(t / 12f);
        historiaImagen.rectTransform.localScale = new Vector3(escala, escala, 1f);
    }

    // Textos de la guía (pestañas) y la línea de objetivo de la preparación. Solo lista las
    // facultades que ya aparecieron esta semana (las de hoy, marcadas como nuevas).
    void ArmarReglas()
    {
        int dia = partida != null ? partida.Dia : 0;
        diaReglas = dia;
        var cfg = partida != null ? partida.Cfg : null;
        if (objetivoIntro != null && cfg != null)
            objetivoIntro.text = $"Sírvete antes de las {Puntaje.Hora(cfg.minutoLimiteParcial)} o repites el día · eres el #{partida.PuestoJugador} de la fila · cada colado delante te atrasa {(cfg.minutosPorPersona * 60f):0} s";
        if (textoGuia != null) textoGuia.text = TextoPestana(pestana, dia, cfg);
    }

    string Titular(string s) => $"<color=#{UIFabrica.Hex(Amarillo)}>{s}</color>\n";

    string TextoPestana(int cual, int dia, PartidaConfig cfg)
    {
        sb.Clear();
        switch (cual)
        {
            case 0:
                sb.Append(Titular("TU OBJETIVO"));
                if (cfg != null)
                    sb.Append("Servirte antes de las ").Append(Puntaje.Hora(cfg.minutoLimiteParcial))
                      .Append(" para llegar comido al parcial de la 1:00. Cada colado que se mete delante de ti te retrasa ")
                      .Append((cfg.minutosPorPersona * 60f).ToString("0")).Append(" s. Si te sirves tarde, repites el día.\n\n");
                sb.Append(Titular("LA REGLA DE ORO"));
                sb.Append("Un colado solo es vulnerable mientras se mete: anillo <color=#").Append(UIFabrica.Hex(Amarillo)).Append(">amarillo</color> (se acerca) o ");
                sb.Append("<color=#").Append(UIFabrica.Hex(Rojo)).Append(">rojo</color> (se está metiendo). Sin anillo la herramienta no le hace nada, y cuando ya quedó adentro es intocable. ");
                sb.Append("Encima del anillo sale su facultad.\n\n");
                sb.Append(Titular("CUIDADO CON LOS INOCENTES"));
                sb.Append("Si atacas a alguien sin anillo, la <color=#").Append(UIFabrica.Hex(Verde)).Append(">Paciencia</color> de la fila baja y en 0 te sacan a ti. ");
                sb.Append("Los que salpicas o alcanzas de rebote al sacar a un colado no cuentan.\n\n");
                sb.Append(Titular("ESCÁNDALO"));
                sb.Append("Cada colado que entra delante sube el <color=#").Append(UIFabrica.Hex(Morado)).Append(">Escándalo</color> y con él llegan más colados; cada uno que frustras lo baja. ");
                if (cfg != null) sb.Append("Desde ").Append(cfg.escandaloVigilante.ToString("0")).Append(" puedes llamar al vigilante (Q, 4).");
                break;
            case 1:
                sb.Append(Titular("CADA FACULTAD TIENE SU SEÑAL Y SU HERRAMIENTA"));
                var spawner = partida != null ? partida.spawner : null;
                if (spawner != null && spawner.facultades != null)
                    foreach (var fac in spawner.facultades)
                    {
                        if (fac == null || fac.diaAparicion > dia + 1) continue;   // diaAparicion: 1 = lunes
                        sb.Append("<color=#").Append(UIFabrica.Hex(fac.colorAcento)).Append(">").Append(fac.nombre.ToUpperInvariant()).Append("</color>");
                        if (fac.diaAparicion == dia + 1 && dia > 0) sb.Append("  <color=#").Append(UIFabrica.Hex(Amarillo)).Append(">NUEVA</color>");
                        sb.Append("\n<size=24>").Append(fac.tell).Append(".  Lo saca: <color=#").Append(UIFabrica.Hex(Verde)).Append(">")
                          .Append(NombreHerramienta(fac.counter)).Append("</color>  ·  ").Append(fac.vuelveAIntentar ? "lo aleja un rato: " : "no le hace nada: ")
                          .Append("<color=#").Append(UIFabrica.Hex(Rojo)).Append(">").Append(NombreHerramienta(fac.resistencia)).Append("</color></size>\n\n");
                    }
                break;
            default:
                sb.Append(Titular("CONTROLES"));
                sb.Append("WASD  ·  moverse\nMOUSE  ·  apuntar\nCLIC  ·  usar la herramienta\n1 – 3  ·  sacar una herramienta (otra vez: guardarla)\nV  ·  cambiar cámara (isométrica / al hombro)\n");
                sb.Append("CLIC DERECHO  ·  poner conos\nQ  ·  aliados (se pagan con Dignidad: la misma de la tienda)\nESC  ·  pausa\nF3  ·  ver FPS");
                break;
        }
        return sb.ToString();
    }

    // =============================== Menús emergentes ===============================

    GameObject Emergente(string nombre, Vector2 tam, string titulo, System.Action cerrar, out RectTransform caja)
    {
        var fondo = Pantalla(nombre, 0.7f, false, raizMenus);
        caja = UIFabrica.Nodo("Caja", fondo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, tam);
        UIFabrica.CajaEstilo(caja, UIFabrica.Caja.Panel, false, 1.05f);
        UIFabrica.Titulo(UIFabrica.Nodo("Título", caja, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(tam.x - 160f, 70f)),
            titulo, 56, Amarillo);
        var x = UIFabrica.Boton(caja, "X", Vector2.zero, new Vector2(64f, 64f), UIFabrica.Rojo, cerrar);
        var rx = (RectTransform)x.transform;
        rx.anchorMin = rx.anchorMax = new Vector2(1f, 1f);
        rx.anchoredPosition = new Vector2(-46f, -46f);
        return fondo;
    }

    void ConstruirGuia()
    {
        menuGuia = Emergente("Guía", new Vector2(1320f, 760f), "GUÍA", CerrarMenus, out var caja);
        string[] nombres = { "Objetivo", "Facultades", "Controles" };
        for (int i = 0; i < 3; i++)
        {
            int cual = i;
            pestanas[i] = UIFabrica.Boton(caja, nombres[i], Vector2.zero, new Vector2(300f, 62f), Pizarra, () => ElegirPestana(cual));
            var r = (RectTransform)pestanas[i].transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2((i - 1) * 320f, -130f);
        }
        var marco = UIFabrica.Nodo("Contenido", caja, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1240f, 540f));
        UIFabrica.CajaEstilo(marco, UIFabrica.Caja.RanuraComun);
        textoGuia = UIFabrica.Texto(UIFabrica.Estirar(UIFabrica.Nodo("Texto", marco, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), 34f),
            "", 28, TextAnchor.UpperLeft, Color.white);
        textoGuia.lineSpacing = 1.05f;
        textoGuia.resizeTextForBestFit = true;   // si una pestaña trae mucho texto, se achica en vez de salirse
        textoGuia.resizeTextMinSize = 18;
        textoGuia.resizeTextMaxSize = 28;
    }

    void ConstruirOpciones()
    {
        menuOpciones = Emergente("Opciones", new Vector2(860f, 560f), "OPCIONES", CerrarMenus, out var caja);
        UIFabrica.Texto(UIFabrica.Nodo("Volumen", caja, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(700f, 36f)),
            "VOLUMEN", 28, TextAnchor.MiddleCenter, Tenue);
        var menos = UIFabrica.Boton(caja, "-", new Vector2(-300f, 60f), new Vector2(72f, 64f), Pizarra, () => CambiarVolumen(-0.1f));
        var mas = UIFabrica.Boton(caja, "+", new Vector2(300f, 60f), new Vector2(72f, 64f), Pizarra, () => CambiarVolumen(0.1f));
        var fondoVol = UIFabrica.Nodo("Barra", caja, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(460f, 30f));
        barraVolumen = UIFabrica.BarraSegmentada(fondoVol, Verde, 10);
        txtVolumen = UIFabrica.Texto(UIFabrica.Nodo("Valor", caja, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(300f, 34f)),
            "", 26, TextAnchor.MiddleCenter, Color.white);
        var pantalla = UIFabrica.Boton(caja, "", new Vector2(0f, -70f), new Vector2(560f, 68f), Pizarra, () => { Screen.fullScreen = !Screen.fullScreen; RefrescarOpciones(!Screen.fullScreen); });
        txtPantalla = pantalla.GetComponentInChildren<Text>();
        var fps = UIFabrica.Boton(caja, "", new Vector2(0f, -160f), new Vector2(560f, 68f), Pizarra, () => { MostrarFps(!verFps); RefrescarOpciones(Screen.fullScreen); });
        txtVerFps = fps.GetComponentInChildren<Text>();
    }

    void AbrirGuia(int cual)
    {
        CerrarMenus();
        menuGuia.SetActive(true);
        ElegirPestana(cual);
        if (partida != null) partida.MenuEmergente = true;
    }

    void AbrirOpciones()
    {
        CerrarMenus();
        menuOpciones.SetActive(true);
        RefrescarOpciones(Screen.fullScreen);
        if (partida != null) partida.MenuEmergente = true;
    }

    void CerrarMenus()
    {
        if (menuGuia != null) menuGuia.SetActive(false);
        if (menuOpciones != null) menuOpciones.SetActive(false);
        if (partida != null) partida.MenuEmergente = false;
    }

    bool MenuAbierto => (menuGuia != null && menuGuia.activeSelf) || (menuOpciones != null && menuOpciones.activeSelf);

    void ElegirPestana(int cual)
    {
        pestana = cual;
        for (int i = 0; i < pestanas.Length; i++)
        {
            var img = (Image)pestanas[i].targetGraphic;
            bool activa = i == cual;
            img.sprite = activa ? UIFabrica.SpriteCaja(UIFabrica.Caja.Primario) : UIFabrica.Panel;
            img.color = activa ? Color.white : Pizarra;
            var t = pestanas[i].GetComponentInChildren<Text>();
            t.color = activa ? new Color(0.17f, 0.09f, 0.04f) : UIFabrica.TextoPrincipal;
        }
        ArmarReglas();
    }

    void CambiarVolumen(float delta)
    {
        AudioListener.volume = Mathf.Clamp01(Mathf.Round((AudioListener.volume + delta) * 10f) / 10f);
        PlayerPrefs.SetFloat(ClaveVolumen, AudioListener.volume);
        RefrescarOpciones(Screen.fullScreen);
    }

    // 'completa': el estado que tendrá la pantalla (Screen.fullScreen cambia al cuadro siguiente).
    void RefrescarOpciones(bool completa)
    {
        barraVolumen.fillAmount = AudioListener.volume;
        txtVolumen.text = $"{AudioListener.volume * 100f:0} %";
        txtPantalla.text = completa ? "PANTALLA COMPLETA: SÍ" : "PANTALLA COMPLETA: NO";
        txtVerFps.text = verFps ? "MOSTRAR FPS: SÍ" : "MOSTRAR FPS: NO";
    }

    void MostrarFps(bool si)
    {
        verFps = si;
        txtFps.gameObject.SetActive(verFps);
    }

    void ConstruirPausa()
    {
        panelPausa = Pantalla("Pausa", 0.9f);
        var t = panelPausa.transform;
        UIFabrica.Titulo(UIFabrica.Nodo("Título", t, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(900f, 130f)),
            "PAUSA", 110, Color.white);
        UIFabrica.Boton(t, "Seguir (Esc)", new Vector2(0f, 20f), new Vector2(460f, 84f), Amarillo, () => partida.Pausar(false));
        UIFabrica.Boton(t, "Opciones", new Vector2(0f, -80f), new Vector2(460f, 72f), Pizarra, AbrirOpciones);
        UIFabrica.Boton(t, "Reiniciar (R)", new Vector2(0f, -170f), new Vector2(460f, 72f), UIFabrica.AzulClaro, () => partida.Reiniciar());
        UIFabrica.Boton(t, "Salir", new Vector2(0f, -260f), new Vector2(460f, 72f), UIFabrica.Rojo, () => partida.Salir());
    }

    void ConstruirFin()
    {
        panelFin = Pantalla("Resultados", 0.95f);
        var t = panelFin.transform;
        finTitulo = UIFabrica.Titulo(UIFabrica.Nodo("Título", t, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1700f, 120f)),
            "", 84, Amarillo);

        var izq = UIFabrica.Nodo("Rango", t, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-440f, 50f), new Vector2(420f, 420f));
        UIFabrica.CajaEstilo(izq, UIFabrica.Caja.Panel, true);
        UIFabrica.Texto(UIFabrica.Nodo("Etiqueta", izq, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(400f, 40f)),
            "RANGO", 32, TextAnchor.MiddleCenter, Tenue);
        finRango = UIFabrica.Titulo(UIFabrica.Nodo("Letra", izq, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(400f, 250f)),
            "", 220, Color.white);
        finEfectividad = UIFabrica.Texto(UIFabrica.Nodo("Efectividad", izq, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(400f, 50f)),
            "", 34, TextAnchor.MiddleCenter, Color.white);

        var der = UIFabrica.Nodo("Estadísticas", t, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(230f, 50f), new Vector2(880f, 420f));
        UIFabrica.CajaEstilo(der, UIFabrica.Caja.Panel, true);
        finCuerpo = UIFabrica.Texto(UIFabrica.Estirar(UIFabrica.Nodo("Texto", der, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), 30f),
            "", 29, TextAnchor.MiddleLeft, Color.white);
        finCuerpo.lineSpacing = 1.1f;

        finAlmuerzo = UIFabrica.Texto(UIFabrica.Nodo("Almuerzo", t, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -235f), new Vector2(1500f, 80f)),
            "", 32, TextAnchor.MiddleCenter, Amarillo);
        finHistoria = UIFabrica.Texto(UIFabrica.Nodo("Cierre del día", t, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), new Vector2(1500f, 44f)),
            "", 26, TextAnchor.MiddleCenter, Color.white);

        finBoton = UIFabrica.Boton(t, "Jugar otra vez (R)", new Vector2(-240f, -380f), new Vector2(440f, 84f), Amarillo, () => partida.Continuar())
            .GetComponentInChildren<Text>();
        UIFabrica.Boton(t, "Salir", new Vector2(240f, -380f), new Vector2(440f, 84f), UIFabrica.Rojo, () => partida.Salir());
    }

    void ConstruirRanuras()
    {
        foreach (var r in ranuras) if (r.rt != null) Destroy(r.rt.gameObject);
        ranuras.Clear();
        if (cinturon == null) return;
        var lista = cinturon.Herramientas;
        const float lado = 124f, sep = 14f;
        float total = lista.Count * lado + Mathf.Max(0, lista.Count - 1) * sep;
        barraHerramientas.sizeDelta = new Vector2(Mathf.Max(total, 1f), lado);
        for (int i = 0; i < lista.Count; i++)
        {
            var h = lista[i];
            var r = new Ranura { h = h };
            r.rt = UIFabrica.Nodo("Ranura " + (i + 1), barraHerramientas, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
                                  new Vector2(lado * 0.5f + i * (lado + sep), 0f), new Vector2(lado, lado));
            // Común (gris azulado) o activa (azul), como la rareza de los objetos en Fortnite.
            r.fondo = UIFabrica.CajaEstilo(r.rt, UIFabrica.Caja.RanuraComun, true);
            var icono = h != null && h.datos != null ? h.datos.icono : null;
            if (icono != null)
            {
                r.icono = UIFabrica.Imagen(UIFabrica.Nodo("Ícono", r.rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(84f, 84f)), Color.white, icono);
                r.icono.preserveAspect = true;
            }
            // Sin ícono: el nombre en el centro.
            r.nombre = UIFabrica.Texto(UIFabrica.Nodo("Nombre", r.rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(lado - 16f, 56f)),
                h != null && h.datos != null ? h.datos.nombre.ToUpperInvariant() : "?", 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            r.nombre.resizeTextForBestFit = true;
            r.nombre.resizeTextMinSize = 14;
            r.nombre.resizeTextMaxSize = 22;
            r.nombre.gameObject.SetActive(icono == null);
            // Recarga: barrido oscuro sobre toda la ranura.
            r.recarga = UIFabrica.Imagen(UIFabrica.Estirar(UIFabrica.Nodo("Recarga", r.rt, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), 4f),
                new Color(0f, 0f, 0f, 0.6f), UIFabrica.Panel);
            r.recarga.type = Image.Type.Filled;
            r.recarga.fillMethod = Image.FillMethod.Radial360;
            r.recarga.fillOrigin = (int)Image.Origin360.Top;
            r.recarga.fillClockwise = false;
            UIFabrica.Inclinar(r.recarga.gameObject);
            // Tecla en un cuadrito oscuro arriba a la izquierda.
            var tecla = UIFabrica.Nodo("Tecla", r.rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -8f), new Vector2(30f, 30f));
            UIFabrica.PanelEstilo(tecla, new Color(0.04f, 0.06f, 0.11f, 0.95f));
            UIFabrica.Texto(UIFabrica.Estirar(UIFabrica.Nodo("Número", tecla, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero)),
                (i + 1).ToString(), 22, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold, false);
            r.estado = UIFabrica.Texto(UIFabrica.Nodo("Estado", r.rt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(lado - 10f, 26f)),
                "", 19, TextAnchor.MiddleCenter, Tenue);
            ranuras.Add(r);
        }
    }

    static string NombreHerramienta(TipoHerramienta t)
    {
        switch (t)
        {
            case TipoHerramienta.Agua: return "agua";
            case TipoHerramienta.Megafono: return "grito";
            case TipoHerramienta.Silbato: return "silbato";
            case TipoHerramienta.Camara: return "cámara";
            default: return "conos";
        }
    }

    // =============================== Cada cuadro ===============================

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        var kb = Keyboard.current;
        if (kb != null && kb.f3Key.wasPressedThisFrame) MostrarFps(!verFps);
        if (kb != null && kb.escapeKey.wasPressedThisFrame && MenuAbierto) CerrarMenus();
        if (partida == null) return;

        float dt = Time.unscaledDeltaTime;
        if (fundidoAlfa > 0f)
        {
            fundidoAlfa = Mathf.MoveTowards(fundidoAlfa, 0f, dt / 0.45f);
            fundido.color = new Color(0.02f, 0.03f, 0.07f, fundidoAlfa);
            if (fundidoAlfa <= 0f) fundido.gameObject.SetActive(false);
        }
        AnimarVineta();
        ActualizarArriba(dt);
        ActualizarHerramientas();
        PistaManosLibres();
        ActualizarColados();
        ActualizarBebedero();
        ActualizarAliados();
        ActualizarAvisos(dt);
        if (verFps && medidor != null) txtFps.text = medidor.Resumen;
    }

    void ActualizarArriba(float dt)
    {
        reloj.text = partida.HoraTexto;
        fase.text = (string.IsNullOrEmpty(partida.FaseActual) ? partida.NombreDia : $"{partida.NombreDia} · {partida.FaseActual}")
                    + (partida.Velocidad > 1f ? $"   (x{partida.Velocidad:0})" : "");
        if (panelIntro.activeSelf || MenuAbierto)
        {
            diaIntro.text = partida.NombreDia.ToUpperInvariant();
            if (partida.Dia != diaReglas) ArmarReglas();   // Carlos permite cambiar el día en la selección
        }
        barraDia.fillAmount = partida.Progreso;
        float servido = partida.MinutoServidoEstimado;
        int limite = partida.Cfg.minutoLimiteParcial;
        txtAlmuerzo.text = $"Te sirves: <b>{Puntaje.Hora(servido)}</b>";
        txtAlmuerzo.color = servido <= limite - 5 ? Verde : servido <= limite ? Amarillo : Rojo;

        float max = Mathf.Max(1f, partida.Cfg.pacienciaInicial);
        float p = partida.Paciencia / max;
        if (pacienciaMostrada >= 0f && p < pacienciaMostrada - 0.001f) destelloPaciencia.color = new Color(1f, 0.2f, 0.2f, 0.9f);
        pacienciaMostrada = pacienciaMostrada < 0f ? p : Mathf.MoveTowards(pacienciaMostrada, p, dt * 0.8f);
        barraPaciencia.fillAmount = pacienciaMostrada;
        barraPaciencia.color = Color.Lerp(Rojo, Verde, Mathf.InverseLerp(0.15f, 0.7f, pacienciaMostrada));
        var d = destelloPaciencia.color;
        d.a = Mathf.MoveTowards(d.a, 0f, dt * 2f);
        destelloPaciencia.color = d;
        txtPaciencia.text = $"PACIENCIA DE LA FILA   <size=30><color=#{UIFabrica.Hex(Verde)}>{partida.Paciencia:0}</color></size>";
        barraEscandalo.fillAmount = partida.Escandalo / 100f;
        // Qué provoca el Escándalo: más colados y, desde cierto punto, el vigilante.
        string efecto = "";
        if (aliados != null && !aliados.VigilanteUsado && partida.Escandalo >= partida.Cfg.escandaloVigilante)
            efecto = $"   <size=18><color=#{UIFabrica.Hex(Amarillo)}>Q·4 VIGILANTE</color></size>";
        else if (partida.Escandalo >= 1f)
            efecto = $"   <size=18><color=#{UIFabrica.Hex(Gris)}>+{partida.Cfg.ritmoExtraConEscandalo * partida.Escandalo:0} % COLADOS</color></size>";
        Poner(txtEscandalo, $"ESCÁNDALO   <size=30><color=#{UIFabrica.Hex(Morado)}>{partida.Escandalo:0}</color></size>{efecto}");

        var s = partida.Stats;
        // Lo que cuenta son los colados delante de ti (te atrasan); los de detrás van aparte, en pequeño.
        Poner(txtStats, s.infiltradosDetras > 0 ? $"FRUSTRADOS\nDELANTE  <size=18>(+{s.infiltradosDetras} DETRÁS)</size>\nDIGNIDAD HOY" : "FRUSTRADOS\nDELANTE\nDIGNIDAD HOY");
        sb.Clear();
        sb.Append("<color=#").Append(UIFabrica.Hex(Verde)).Append('>').Append(s.Frustrados).Append("</color>\n");
        sb.Append("<color=#").Append(UIFabrica.Hex(Rojo)).Append('>').Append(s.infiltradosDelante).Append("</color>\n");
        sb.Append("<color=#").Append(UIFabrica.Hex(Amarillo)).Append('>').Append(s.dignidad).Append("</color>");
        txtStatsNum.text = sb.ToString();
    }

    void ActualizarHerramientas()
    {
        if (cinturon == null) return;
        if (ranuras.Count != cinturon.Herramientas.Count) ConstruirRanuras();
        var actualH = cinturon.Actual;
        string manos = actualH == null ? "1–3 para sacar una herramienta" : "La misma tecla la guarda";
        if (txtManos.text != manos) txtManos.text = manos;
        string enMano = actualH == null || actualH.datos == null ? "MANOS LIBRES" : actualH.datos.nombre.ToUpperInvariant();
        if (txtActual.text != enMano) txtActual.text = enMano;
        txtActual.color = actualH == null ? Tenue : Color.white;
        for (int i = 0; i < ranuras.Count; i++)
        {
            var r = ranuras[i];
            var h = r.h;
            if (h == null || h.datos == null) continue;
            bool actual = h == actualH;
            float escala = Mathf.MoveTowards(r.rt.localScale.x, actual ? 1.1f : 0.92f, Time.unscaledDeltaTime * 2f);
            r.rt.localScale = new Vector3(escala, escala, 1f);
            if (r.activa != actual)
            {
                r.activa = actual;
                r.fondo.sprite = UIFabrica.SpriteCaja(actual ? UIFabrica.Caja.RanuraActiva : UIFabrica.Caja.RanuraComun);
            }
            if (r.icono != null) r.icono.color = h.Lista ? Color.white : new Color(1f, 1f, 1f, 0.55f);
            r.recarga.fillAmount = h.Congelada ? 1f : 1f - h.ProgresoRecarga;
            r.recarga.color = h.Congelada ? new Color(0.3f, 0.6f, 1f, 0.6f) : new Color(0f, 0f, 0f, 0.6f);

            string estado;
            Color ce = Tenue;
            if (h.Congelada) { estado = "CONGELADA"; ce = new Color(0.5f, 0.8f, 1f); }
            else if (h.EnRecarga) { estado = $"{h.SegundosRestantes:0.0} s"; ce = Amarillo; }
            else if (!h.TieneMunicion) { estado = "¡AL BEBEDERO!"; ce = Rojo; }
            else estado = h.UsaMunicion ? $"{h.Municion}/{h.datos.municionMax}" : "LISTA";
            if (h.UsaMunicion && h.EnRecarga) estado = $"{h.Municion}/{h.datos.municionMax} · {h.SegundosRestantes:0.0}";
            r.estado.text = estado;
            r.estado.color = ce;
        }
    }

    // Se empieza con las manos libres (para no apuntar todo el tiempo): al principio se dice qué
    // tecla saca la primera herramienta, y un clic con las manos vacías recuerda las teclas.
    bool pistaInicial;
    void PistaManosLibres()
    {
        if (cinturon == null || partida.Estado != EstadoPartida.Jugando || !cinturon.enabled || cinturon.Actual != null) return;
        if (aliados != null && aliados.MenuAbierto) return;
        if (!pistaInicial && partida.Segundos > 0.6f && cinturon.Herramientas.Count > 0)
        {
            pistaInicial = true;
            var h = cinturon.Herramientas[0];
            if (h != null && h.datos != null) Banner($"PULSA 1 PARA SACAR: {h.datos.nombre.ToUpperInvariant()}", Amarillo, 2.6f);
            return;
        }
        var mouse = Mouse.current;
        bool sobreUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && !sobreUI)
            Banner("MANOS LIBRES · PULSA 1, 2 O 3", Color.white, 1.4f);
    }

    void AlCambioEstado(Estudiante e, EstadoEstudiante s)
    {
        if (e == null || e.EsInocente) return;
        bool activo = s == EstadoEstudiante.Merodeo || s == EstadoEstudiante.Aproximacion || s == EstadoEstudiante.Intento;
        if (activo) { if (!colados.Contains(e)) colados.Add(e); }
        else colados.Remove(e);
    }

    void ActualizarColados()
    {
        colados.RemoveAll(e => e == null);
        int nMarcas = 0, nFlechas = 0;
        bool jugando = partida.Estado == EstadoPartida.Jugando || partida.Estado == EstadoPartida.Pausa;
        if (cam != null && jugando)
        {
            Vector2 tam = raiz.rect.size;
            foreach (var e in colados)
            {
                bool amenaza = e.Estado == EstadoEstudiante.Aproximacion || e.Estado == EstadoEstudiante.Intento;
                Vector3 sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * 2.4f);
                bool dentro = sp.z > 0f && sp.x > 0f && sp.y > 0f && sp.x < Screen.width && sp.y < Screen.height;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(capaMundo, sp, null, out Vector2 local);

                bool sapo = aliados != null && aliados.LoVeUnSapo(e.transform.position);
                // Con anillo se ve siempre, con el nombre de su facultad en su color: desde la cámara
                // isométrica el accesorio (audífonos, maqueta...) es muy pequeño para reconocerlo.
                if (dentro && (amenaza || e.Verguenza > 0.5f || e.TieneEvidencia || sapo))
                {
                    var m = MarcaN(nMarcas++);
                    m.rt.anchoredPosition = local;
                    bool conNombre = amenaza && e.facultad != null;
                    if (m.facultad.gameObject.activeSelf != conNombre) m.facultad.gameObject.SetActive(conNombre);
                    if (conNombre)
                    {
                        string nombre = e.facultad.nombre.ToUpperInvariant();
                        if (m.facultad.text != nombre) m.facultad.text = nombre;
                        m.facultad.color = e.facultad.colorAcento;
                    }
                    m.verguenza.fillAmount = e.Verguenza / 100f;
                    bool intento = e.Estado == EstadoEstudiante.Intento;
                    if (m.filaIntento.activeSelf != intento) m.filaIntento.SetActive(intento);
                    m.intento.fillAmount = e.ProgresoIntento;
                    if (m.evidencia.activeSelf != e.TieneEvidencia) m.evidencia.SetActive(e.TieneEvidencia);
                    if (m.sapo.activeSelf != sapo) m.sapo.SetActive(sapo);
                }
                else if (!dentro && amenaza)
                {
                    // Flecha en el borde, apuntando hacia el colado (GDD 12.2).
                    var f = FlechaN(nFlechas++);
                    Vector2 dir = local;                       // relativo al centro de la pantalla
                    if (sp.z < 0f) dir = -dir;
                    if (dir.sqrMagnitude < 1f) dir = Vector2.up;
                    Vector2 mitad = tam * 0.5f - new Vector2(60f, 60f);
                    float k = Mathf.Min(mitad.x / Mathf.Max(0.001f, Mathf.Abs(dir.x)), mitad.y / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
                    f.anchoredPosition = dir * k;
                    f.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                    f.GetComponent<Image>().color = e.Estado == EstadoEstudiante.Intento ? Rojo : Amarillo;
                }
            }
        }
        for (int i = nMarcas; i < marcas.Count; i++) if (marcas[i].rt.gameObject.activeSelf) marcas[i].rt.gameObject.SetActive(false);
        for (int i = nFlechas; i < flechas.Count; i++) if (flechas[i].gameObject.activeSelf) flechas[i].gameObject.SetActive(false);
    }

    // =============================== Bebedero ===============================

    void ConstruirBebedero()
    {
        marcaBebedero = UIFabrica.Nodo("Bebedero", capaMundo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f));
        flechaBebedero = UIFabrica.Imagen(UIFabrica.Nodo("Flecha", marcaBebedero, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f)),
            UIFabrica.AzulClaro, UIFabrica.Flecha).rectTransform;
        UIFabrica.Titulo(UIFabrica.Nodo("Texto", marcaBebedero, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(300f, 34f)),
            "¡BEBEDERO!", 28, UIFabrica.AzulClaro, TextAnchor.LowerCenter);
        marcaBebedero.gameObject.SetActive(false);
    }

    // Sin globos: una flecha que rebota sobre el bebedero más cercano, o en el borde si no se ve.
    void ActualizarBebedero()
    {
        bool falta = false;
        if (cinturon != null && partida.Estado == EstadoPartida.Jugando)
            foreach (var h in cinturon.Herramientas)
                if (h != null && h.datos != null && h.UsaMunicion && !h.TieneMunicion && h.datos.segundosPorRelleno > 0f) { falta = true; break; }
        Transform destino = falta ? BebederoCercano() : null;
        if (destino == null || cam == null)
        {
            if (marcaBebedero.gameObject.activeSelf) marcaBebedero.gameObject.SetActive(false);
            return;
        }
        if (!marcaBebedero.gameObject.activeSelf) marcaBebedero.gameObject.SetActive(true);
        Vector3 sp = cam.WorldToScreenPoint(destino.position + Vector3.up * 2.2f);
        bool dentro = sp.z > 0f && sp.x > 0f && sp.y > 0f && sp.x < Screen.width && sp.y < Screen.height;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(capaMundo, sp, null, out Vector2 local);
        if (dentro)
        {
            marcaBebedero.anchoredPosition = local + Vector2.up * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)) * 14f;
            flechaBebedero.localRotation = Quaternion.Euler(0f, 0f, -90f);   // apunta hacia abajo, al bebedero
            return;
        }
        Vector2 dir = sp.z < 0f ? -local : local;
        if (dir.sqrMagnitude < 1f) dir = Vector2.up;
        Vector2 mitad = raiz.rect.size * 0.5f - new Vector2(110f, 110f);
        float k = Mathf.Min(mitad.x / Mathf.Max(0.001f, Mathf.Abs(dir.x)), mitad.y / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
        marcaBebedero.anchoredPosition = dir * k;
        flechaBebedero.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
    }

    Transform BebederoCercano()
    {
        if (bebederos == null || (bebederos.Length > 0 && bebederos[0] == null)) bebederos = FindObjectsByType<Bebedero>();
        var j = partida.Jugador;
        Transform mejor = null;
        float d = float.MaxValue;
        foreach (var b in bebederos)
        {
            if (b == null) continue;
            float di = j != null ? (b.transform.position - j.position).sqrMagnitude : 0f;
            if (di < d) { d = di; mejor = b.transform; }
        }
        return mejor;
    }

    Marca MarcaN(int i)
    {
        while (marcas.Count <= i)
        {
            var m = new Marca();
            m.rt = UIFabrica.Nodo("Marca", capaMundo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(90f, 26f));
            var f1 = UIFabrica.Nodo("Fondo vergüenza", m.rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(90f, 12f));
            m.verguenza = UIFabrica.BarraSegmentada(f1, Rosa, 5);
            var f2 = UIFabrica.Nodo("Fondo intento", m.rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(90f, 8f));
            m.intento = UIFabrica.BarraSegmentada(f2, Rojo, 1);
            m.filaIntento = f2.gameObject;
            // Cámara de Carlos: el colado fotografiado ya no puede alegar (Derecho).
            // Facultad del colado con anillo (SISTEMAS, ARTES...), en su color.
            var fac = UIFabrica.Nodo("Facultad", m.rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(220f, 30f));
            m.facultad = UIFabrica.Titulo(fac, "", 24, Color.white, TextAnchor.LowerCenter);
            m.facultad.gameObject.SetActive(false);
            var ev = UIFabrica.Nodo("Evidencia", m.rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(160f, 26f));
            UIFabrica.Texto(ev, "EVIDENCIA", 20, TextAnchor.LowerCenter, new Color(1f, 0.45f, 1f), FontStyle.Bold);
            m.evidencia = ev.gameObject;
            m.evidencia.SetActive(false);
            // Sapo (aliado): señala al colado que se acerca a su lado de la fila.
            var sp = UIFabrica.Nodo("Sapo", m.rt, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-4f, 8f), new Vector2(30f, 44f));
            UIFabrica.Titulo(sp, "!", 44, Verde);
            m.sapo = sp.gameObject;
            m.sapo.SetActive(false);
            marcas.Add(m);
        }
        var r = marcas[i];
        if (!r.rt.gameObject.activeSelf) r.rt.gameObject.SetActive(true);
        return r;
    }

    RectTransform FlechaN(int i)
    {
        while (flechas.Count <= i)
            flechas.Add(UIFabrica.Imagen(UIFabrica.Nodo("Flecha", capaMundo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(54f, 54f)),
                Amarillo, UIFabrica.Flecha).rectTransform);
        var f = flechas[i];
        if (!f.gameObject.activeSelf) f.gameObject.SetActive(true);
        return f;
    }

    // =============================== Aliados ===============================

    void ActualizarAliados()
    {
        bool ver = aliados != null && partida.Estado == EstadoPartida.Jugando;
        if (panelAliados.gameObject.activeSelf != ver) panelAliados.gameObject.SetActive(ver);
        if (!ver) return;

        bool abierto = aliados.MenuAbierto;
        if (aliadosAbierto.activeSelf != abierto)
        {
            aliadosAbierto.SetActive(abierto);
            aliadosCerrado.SetActive(!abierto);
            panelAliados.sizeDelta = new Vector2(360f, abierto ? AltoAliadosAbierto : AltoAliadosCerrado);
        }
        if (!abierto)
        {
            sb.Clear();
            sb.Append("<color=#").Append(UIFabrica.Hex(Amarillo)).Append(">Q</color>  ALIADOS   <size=20><color=#").Append(UIFabrica.Hex(Gris)).Append('>');
            LineaActivos();
            sb.Append("</color></size>");
            Poner(txtAliadosCerrado, sb.ToString());
            return;
        }

        // Lo que se puede gastar: lo de hoy más lo guardado de días anteriores (es la misma de la tienda).
        Poner(txtAliadosDignidad, $"<size=18>HOY + GUARDADA</size>  <color=#{UIFabrica.Hex(Amarillo)}>{partida.DignidadDisponible}</color>");
        for (int i = 0; i < 4; i++)
        {
            var t = OrdenAliados[i];
            string motivo = aliados.Motivo(t);
            bool puede = motivo == null;
            aliNombre[i].color = puede ? UIFabrica.TextoPrincipal : Gris;
            aliCosto[i].color = puede ? Amarillo : Gris;
            Poner(aliCosto[i], aliados.Costo(t).ToString());
            // Disponible: qué hace. No disponible: por qué (en rojo suave).
            Poner(aliDetalle[i], puede ? QueHaceAliado[i] : motivo.ToUpperInvariant());
            aliDetalle[i].color = puede ? Tenue : new Color(1f, 0.55f, 0.5f);
            aliTecla[i].color = puede ? new Color(0.04f, 0.06f, 0.11f, 0.95f) : new Color(0.04f, 0.06f, 0.11f, 0.5f);
        }
    }

    static void Poner(Text t, string s) { if (t.text != s) t.text = s; }

    // Los aliados que siguen activos, sin armar strings nuevos cada cuadro.
    void LineaActivos()
    {
        int sapos = aliados.Contar(TipoAliado.Sapo);
        float v = aliados.SegundosRestantes(TipoAliado.Vendedor), ch = aliados.SegundosRestantes(TipoAliado.Chismoso);
        if (sapos > 0) sb.Append("SAPO x").Append(sapos).Append("   ");
        if (v > 0f) sb.Append("TINTO ").Append(Mathf.CeilToInt(v)).Append(" s   ");
        if (ch > 0f) sb.Append("CHISME ").Append(Mathf.CeilToInt(ch)).Append(" s");
    }

    void AlAvisoAliado(string texto, bool ok) => Banner(texto, ok ? Verde : Rojo, ok ? 2f : 1.2f);

    // =============================== Avisos ===============================

    void AlEvento(EventoPartida tipo, Estudiante e, string texto)
    {
        switch (tipo)
        {
            case EventoPartida.CambioFase:
                Banner($"{partida.HoraTexto} · ¡{texto}!", Amarillo);
                return;
            case EventoPartida.Timbre:
            case EventoPartida.Derrota:
                Banner(texto, tipo == EventoPartida.Derrota ? Rojo : Amarillo);
                return;
            case EventoPartida.VasTarde:
                Banner(texto, Rojo, 3f);
                return;
        }
        if (e == null) return;
        Color c = tipo == EventoPartida.Expulsado ? Verde
                : tipo == EventoPartida.Desistido ? new Color(0.6f, 0.9f, 0.6f)
                : tipo == EventoPartida.Infiltrado ? Rojo
                : tipo == EventoPartida.FalsoPositivo ? new Color(1f, 0.5f, 0.2f)
                : Amarillo;
        Avisar(e.transform.position + Vector3.up * 2.6f, texto, c, tipo == EventoPartida.FalsoPositivo || tipo == EventoPartida.Infiltrado ? 32 : 28);
        if (tipo == EventoPartida.Infiltrado && e.EnZonaCaliente) Banner("¡Se te coló uno delante!", Rojo, 1.4f);
        if (tipo == EventoPartida.FalsoPositivo) Banner("¡Era inocente!", new Color(1f, 0.5f, 0.2f), 1.2f);
    }

    // La herramienta no le hizo nada (p. ej. agua contra Sistemas): que el jugador lo vea.
    void AlResistir(Estudiante e, TipoHerramienta tipo)
    {
        if (e == null || partida == null || partida.Estado != EstadoPartida.Jugando) return;
        Avisar(e.transform.position + Vector3.up * 2.6f, $"¡RESISTE EL {NombreHerramienta(tipo).ToUpperInvariant()}!", Gris, 26);
    }

    void Banner(string texto, Color c, float segundos = 2.4f)
    {
        banner.text = texto;
        banner.color = c;
        bannerVida = segundos;
    }

    void Avisar(Vector3 mundo, string texto, Color c, int tam)
    {
        Aviso a = null;
        foreach (var x in avisos) if (x.vida <= 0f) { a = x; break; }
        if (a == null)
        {
            a = new Aviso();
            a.rt = UIFabrica.Nodo("Aviso", capaMundo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(520f, 50f));
            a.t = UIFabrica.Titulo(a.rt, "", tam, c, TextAnchor.LowerCenter);
            avisos.Add(a);
        }
        a.mundo = mundo;
        a.vida = 1.6f;
        a.t.text = texto;
        a.t.fontSize = tam;
        a.t.color = c;
        a.rt.gameObject.SetActive(true);
    }

    void ActualizarAvisos(float dt)
    {
        foreach (var a in avisos)
        {
            if (a.vida <= 0f) continue;
            a.vida -= dt;
            if (a.vida <= 0f || cam == null) { a.rt.gameObject.SetActive(false); continue; }
            Vector3 sp = cam.WorldToScreenPoint(a.mundo);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(capaMundo, sp, null, out Vector2 local);
            a.rt.anchoredPosition = local + Vector2.up * (1.6f - a.vida) * 60f;
            var c = a.t.color;
            c.a = Mathf.Clamp01(a.vida / 0.5f);
            a.t.color = c;
        }
        if (bannerVida > 0f)
        {
            bannerVida -= dt;
            var c = banner.color;
            c.a = Mathf.Clamp01(bannerVida / 0.4f);
            banner.color = c;
            if (bannerVida <= 0f) banner.text = "";
        }
    }

    // =============================== Pantallas ===============================

    void AlEstado(EstadoPartida estado)
    {
        bool intro = estado == EstadoPartida.Intro;
        panelTitulo.SetActive(intro && partida.EnTitulo);
        panelIntro.SetActive(intro && partida.EnPreparacion);
        panelHistoria.SetActive(intro && partida.EnHistoria);
        panelPausa.SetActive(estado == EstadoPartida.Pausa);
        panelFin.SetActive(estado == EstadoPartida.Terminada);
        // El HUD del juego no ensucia el título, la historia ni los resultados.
        capaJuego.gameObject.SetActive(estado == EstadoPartida.Jugando || estado == EstadoPartida.Pausa);
        barraHerramientas.gameObject.SetActive(estado == EstadoPartida.Jugando || estado == EstadoPartida.Pausa);
        if (estado != EstadoPartida.Pausa && estado != EstadoPartida.Intro) CerrarMenus();
        // ¡A la fila!: fundido desde negro al entrar al mapa.
        if (estado == EstadoPartida.Jugando && partida.Segundos <= 0.01f)
        {
            fundidoAlfa = 1f;
            fundido.color = new Color(0.02f, 0.03f, 0.07f, 1f);
            fundido.gameObject.SetActive(true);
        }
        if (estado == EstadoPartida.Terminada) LlenarResultados();
    }

    void LlenarResultados()
    {
        var r = partida.Resultado;
        var s = partida.Stats;
        if (r == null) return;
        bool completa = partida.SemanaCompletada;
        finTitulo.text = partida.Derrota ? "¡La fila se hartó y te sacaron!"
                       : partida.LlegoTarde ? "¡Llegaste tarde al parcial!"
                       : completa ? "¡SEMANA COMPLETADA!"
                       : "¡Sonó el timbre de las 12:00!";
        finTitulo.color = partida.PierdeElDia ? Rojo : completa ? Verde : Amarillo;
        if (finBoton != null)
            finBoton.text = partida.PierdeElDia ? $"Repetir el {partida.NombreDia.ToLowerInvariant()} (R)"
                          : completa ? "Nueva semana (R)"
                          : $"Ir al {Semana.Nombre(partida.Dia + 1).ToLowerInvariant()} (R)";
        finRango.text = r.rango == Puntaje.RangoDerrota ? "X" : r.rango;
        finRango.color = Puntaje.ColorRango(r.rango);
        finEfectividad.text = partida.Derrota ? "Expulsado" : $"Efectividad {r.efectividad:0} %";

        sb.Clear();
        sb.Append("Colados frustrados  <b>").Append(s.Frustrados).Append("</b>  (").Append(s.expulsados).Append(" expulsados, ")
          .Append(s.desistidos).Append(" desistieron)\n");
        sb.Append("Infiltrados  <b><color=#").Append(UIFabrica.Hex(Rojo)).Append('>').Append(s.Infiltrados).Append("</color></b>  (")
          .Append(s.infiltradosDelante).Append(" delante de ti, ").Append(s.infiltradosDetras).Append(" detrás)\n");
        sb.Append("Falsos positivos (pena ajena)  <b>").Append(s.falsosPositivos).Append("</b>\n");
        if (s.sobreAsegurados > 0) sb.Append("Ataques a quien ya estaba adentro  <b>").Append(s.sobreAsegurados).Append("</b>\n");
        sb.Append("Facultad más difícil del día  <b>").Append(string.IsNullOrEmpty(r.facultadMasDificil) ? "ninguna" : r.facultadMasDificil).Append("</b>\n");
        sb.Append("Dignidad  <b><color=#").Append(UIFabrica.Hex(Amarillo)).Append('>').Append(s.dignidad).Append("</color></b>");
        if (r.dignidadBonus > 0) sb.Append("  (incluye +").Append(r.dignidadBonus).Append(" por el rango)");
        finCuerpo.text = sb.ToString();

        float servido = partida.Cfg.minutoFin + r.minutosAlmuerzo;
        string hora = Puntaje.Hora(servido);
        string sinTi = Puntaje.Hora(partida.Cfg.minutoFin + r.minutosSinTi);
        string parcial = Puntaje.Parcial(servido, partida.Cfg.minutoLimiteParcial, partida.Derrota);
        finAlmuerzo.text = partida.Derrota
            ? $"Te sacaron de la fila: {parcial}."
            : r.minutosSinTi > r.minutosAlmuerzo + 0.01f
                ? $"Te serviste a las {hora} y {parcial}. Sin ti habría sido a las {sinTi}"
                : $"Te serviste a las {hora} y {parcial}.";
        var historia = partida.HistoriaHoy;
        finHistoria.text = partida.Derrota
            ? $"La fila te da otra oportunidad: repites el {partida.NombreDia.ToLowerInvariant()}."
            : partida.LlegoTarde
                ? $"Se te metieron demasiados delante: repites el {partida.NombreDia.ToLowerInvariant()}."
                : historia != null ? historia.cierre : "";
    }
}

// Hace titilar un texto (el "Clic para empezar"). Usa tiempo real porque la intro tiene el tiempo en pausa.
public class Parpadeo : MonoBehaviour
{
    Graphic g;
    void Awake() => g = GetComponent<Graphic>();
    void Update()
    {
        if (g == null) return;
        var c = g.color;
        c.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 4f);
        g.color = c;
    }
}

