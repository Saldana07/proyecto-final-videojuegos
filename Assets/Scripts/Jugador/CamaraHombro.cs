using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Cámara en tercera persona sobre el hombro (estilo Fortnite / Uncharted), para probar contra
// la isométrica. Con la tecla V se cambia entre las dos y la elección queda guardada.
//  · Solo se usa durante la partida: la intro, la preparación y los resultados siguen con la
//    isométrica (que encuadra la fila).
//  · El mouse gira la cámara (queda capturado; Esc lo suelta con la pausa). WASD mueve respecto a
//    la cámara y el personaje mira hacia donde apunta la mira del centro de la pantalla.
//  · Si una pared o columna se mete entre el jugador y la cámara, la cámara se acerca.
// Se agrega sola a la cámara que tiene CamaraIsometrica; no cambia nada de la isométrica.
[RequireComponent(typeof(Camera))]
public class CamaraHombro : MonoBehaviour
{
    const string Clave = "camara_hombro";

    // ¿Está mandando la cámara sobre el hombro ahora mismo? (JugadorIsometrico apunta con la mira).
    public static bool Activa { get; private set; }
    public static bool Elegida
    {
        get => PlayerPrefs.GetInt(Clave, 0) == 1;
        set { PlayerPrefs.SetInt(Clave, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    [Header("Posición (caminando)")]
    [Tooltip("Altura del punto que mira la cámara (más o menos la cabeza).")]
    public float alturaPivote = 1.55f;
    [Tooltip("Cuánto se corre a la derecha: el jugador queda a la izquierda de la mira.")]
    public float hombro = 0.85f;
    public float distancia = 3.4f;
    public float campoVision = 62f;

    [Header("Apuntando (con una herramienta en la mano)")]
    public float hombroApuntando = 0.75f;
    public float distanciaApuntando = 2.3f;
    public float campoVisionApuntando = 50f;
    [Tooltip("Qué tan rápido pasa de caminar a apuntar.")]
    public float velocidadZoom = 8f;
    [Tooltip("Al apuntar el mouse va un poco más lento, para afinar.")]
    public float factorSensibilidadApuntando = 0.7f;

    [Header("Mouse")]
    public float sensibilidad = 0.1f;
    [Tooltip("Suavizado del giro (0 = nada). Poquito quita los saltos sin sentirse pesado.")]
    [Range(0f, 0.1f)] public float suavizadoGiro = 0.025f;
    public float sensibilidadMando = 160f;
    [Range(-80f, 0f)] public float pitchMinimo = -35f;
    [Range(0f, 85f)] public float pitchMaximo = 60f;

    [Header("Neblina (solo al hombro: suaviza el horizonte detrás de los árboles)")]
    public bool neblina = true;
    public Color colorNeblina = new Color(0.66f, 0.77f, 0.88f);
    public float neblinaDesde = 90f;
    public float neblinaHasta = 520f;

    [Header("Colisión")]
    public float radioColision = 0.25f;

    Camera cam;
    CamaraIsometrica iso;
    JugadorIsometrico jugador;
    PartidaManager partida;
    float yaw, pitch = 12f, distanciaActual;
    float yawSuave, pitchSuave, zoom;            // zoom: 0 caminando, 1 apuntando
    Vector3 pivoteSuave, velPivote;
    float sacudida;
    // Mira: punto, cuatro rayitas que se abren y una X cuando le das a alguien.
    RectTransform[] rayas;
    Image punto, aro;
    Image[] marcaGolpe;
    float apertura, tiempoGolpe = -1f;
    Color colorGolpe;
    Text aviso;
    float avisoHasta;
    float nearIso, farIso;
    bool usando;
    GameObject mira;
    readonly RaycastHit[] golpes = new RaycastHit[16];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() => Activa = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= AlCargar;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += AlCargar;
    }

    static void AlCargar(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
    {
        var iso = FindAnyObjectByType<CamaraIsometrica>();
        if (iso != null && iso.GetComponent<CamaraHombro>() == null)
        {
            iso.gameObject.AddComponent<CamaraHombro>();
            Debug.Log($"[Saldaña] Cámara al hombro lista en '{iso.name}' (tecla V).");
        }
    }

    void Awake()
    {
        cam = GetComponent<Camera>();
        iso = GetComponent<CamaraIsometrica>();
        nearIso = cam.nearClipPlane;
        farIso = cam.farClipPlane;
        CrearMira();
        CrearAviso();
    }

    void Start()
    {
        jugador = FindAnyObjectByType<JugadorIsometrico>();
        partida = PartidaManager.Instancia;
        if (jugador != null) yaw = jugador.transform.eulerAngles.y;
    }

    void OnEnable()
    {
        Estudiante.OnExpulsado += AlAcertar;
        Estudiante.OnDesistido += AlAcertar;
        Estudiante.OnFalsoPositivo += AlFallar;
    }

    void OnDisable()
    {
        Estudiante.OnExpulsado -= AlAcertar;
        Estudiante.OnDesistido -= AlAcertar;
        Estudiante.OnFalsoPositivo -= AlFallar;
    }

    void AlAcertar(Estudiante e) => Golpe(new Color(1f, 0.85f, 0.2f), 0.12f);
    void AlFallar(Estudiante e) => Golpe(new Color(1f, 0.25f, 0.2f), 0.06f);

    void Golpe(Color c, float fuerza)
    {
        if (!usando) return;
        tiempoGolpe = Time.unscaledTime;
        colorGolpe = c;
        sacudida = Mathf.Max(sacudida, fuerza);
    }

    void OnDestroy()
    {
        Neblina(false);
        Activa = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    bool Jugando => partida == null || partida.Estado == EstadoPartida.Jugando;
    bool EnPausa => partida != null && partida.Estado == EstadoPartida.Pausa;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.vKey.wasPressedThisFrame && partida != null && partida.MenuEmergente)
            Debug.Log("[Saldaña] V ignorada: hay un menú abierto (Guía u Opciones).");
        if (kb != null && kb.vKey.wasPressedThisFrame && (partida == null || !partida.MenuEmergente))
        {
            Elegida = !Elegida;
            string texto = Elegida ? "CÁMARA: AL HOMBRO" : "CÁMARA: ISOMÉTRICA";
            if (Elegida && !Jugando) texto += "\n<size=22>se activa al empezar el día</size>";
            Avisar(texto);
            Debug.Log("[Saldaña] " + texto.Replace("\n", " · "));
        }
        if (aviso != null)
        {
            float a = Mathf.Clamp01((avisoHasta - Time.unscaledTime) / 0.4f);
            aviso.enabled = a > 0f;
            aviso.color = new Color(1f, 1f, 1f, a);
        }

        // En pausa se queda la vista sobre el hombro (no salta), pero con el mouse libre.
        bool quiero = Elegida && jugador != null && (Jugando || (usando && EnPausa));
        if (quiero != usando) Cambiar(quiero);

        bool capturar = usando && Jugando && (partida == null || !partida.MenuEmergente) && Application.isFocused;
        if (capturar && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        else if (!capturar && Cursor.lockState == CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        Activa = usando;
        if (mira != null) mira.SetActive(usando && Jugando);
        if (usando && Jugando) ActualizarMira();
    }

    bool nieblaGuardada, nieblaAntes;
    FogMode modoAntes; Color colorAntes; float desdeAntes, hastaAntes;

    void Neblina(bool si)
    {
        if (!neblina) return;
        if (si)
        {
            if (!nieblaGuardada)
            {
                nieblaGuardada = true;
                nieblaAntes = RenderSettings.fog; modoAntes = RenderSettings.fogMode; colorAntes = RenderSettings.fogColor;
                desdeAntes = RenderSettings.fogStartDistance; hastaAntes = RenderSettings.fogEndDistance;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = colorNeblina;
            RenderSettings.fogStartDistance = neblinaDesde;
            RenderSettings.fogEndDistance = neblinaHasta;
        }
        else if (nieblaGuardada)
        {
            // La isométrica mira desde 60 m: con neblina se vería todo lavado.
            RenderSettings.fog = nieblaAntes; RenderSettings.fogMode = modoAntes; RenderSettings.fogColor = colorAntes;
            RenderSettings.fogStartDistance = desdeAntes; RenderSettings.fogEndDistance = hastaAntes;
        }
    }

    void Cambiar(bool hombroSi)
    {
        usando = hombroSi;
        Neblina(hombroSi);
        if (iso != null) iso.enabled = !hombroSi;   // al apagarse vuelve a mostrar el edificio oculto
        cam.orthographic = !hombroSi;
        cam.nearClipPlane = hombroSi ? 0.1f : nearIso;
        // La isométrica solo dibuja hasta 90 m; al hombro hay que ver el horizonte (edificios, nubes).
        cam.farClipPlane = hombroSi ? 1500f : farIso;
        if (hombroSi)
        {
            cam.fieldOfView = campoVision;
            if (jugador != null) yaw = jugador.transform.eulerAngles.y;
            pitch = 12f;
            yawSuave = yaw;
            pitchSuave = pitch;
            distanciaActual = distancia;
            if (jugador != null) pivoteSuave = jugador.transform.position + Vector3.up * alturaPivote;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (iso != null) iso.ActualizarAhora();
        }
        Activa = hombroSi;
    }

    void LateUpdate()
    {
        if (!usando || jugador == null) return;
        float dt = Time.unscaledDeltaTime;

        // Zoom suave al sacar una herramienta (como apuntar en Fortnite).
        zoom = Mathf.MoveTowards(zoom, jugador.Apuntando && jugador.AlcanceActual > 0f ? 1f : 0f, dt * velocidadZoom * 0.5f);
        float z = Mathf.SmoothStep(0f, 1f, zoom);

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            float sens = sensibilidad * Mathf.Lerp(1f, factorSensibilidadApuntando, z);
            Vector2 d = Mouse.current != null ? Mouse.current.delta.ReadValue() * sens : Vector2.zero;
            if (Gamepad.current != null) d += Gamepad.current.rightStick.ReadValue() * sensibilidadMando * dt;
            yaw += d.x;
            pitch = Mathf.Clamp(pitch - d.y, pitchMinimo, pitchMaximo);
        }
        float k = suavizadoGiro <= 0f ? 1f : 1f - Mathf.Exp(-dt / suavizadoGiro);
        yawSuave = Mathf.LerpAngle(yawSuave, yaw, k);
        pitchSuave = Mathf.Lerp(pitchSuave, pitch, k);

        // El pivote sigue al jugador con un poquito de retraso: quita el temblor al caminar.
        Vector3 pivoteReal = jugador.transform.position + Vector3.up * alturaPivote;
        pivoteSuave = Vector3.SmoothDamp(pivoteSuave, pivoteReal, ref velPivote, 0.04f, Mathf.Infinity, dt);
        if ((pivoteSuave - pivoteReal).sqrMagnitude > 4f) pivoteSuave = pivoteReal;

        Quaternion rot = Quaternion.Euler(pitchSuave, yawSuave, 0f);
        float lado = Mathf.Lerp(hombro, hombroApuntando, z);
        float lejos = Mathf.Lerp(distancia, distanciaApuntando, z);
        cam.fieldOfView = Mathf.Lerp(campoVision, campoVisionApuntando, z);

        Vector3 hombroPos = pivoteSuave + rot * Vector3.right * lado;
        Vector3 atras = rot * Vector3.back;

        // Si algo se mete (pared, columna), la cámara se acerca; al quitarse, se aleja suave.
        float objetivo = lejos;
        int mascara = ~(Capas.MascaraJugador | Capas.MascaraEstudiante | (1 << 2));   // 2 = Ignore Raycast (barrera)
        int n = Physics.SphereCastNonAlloc(hombroPos, radioColision, atras, golpes, lejos, mascara, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (golpes[i].distance > 0f && golpes[i].distance - 0.05f < objetivo) objetivo = Mathf.Max(0.4f, golpes[i].distance - 0.05f);
        distanciaActual = objetivo < distanciaActual ? objetivo : Mathf.MoveTowards(distanciaActual, objetivo, dt * 4f);

        // Sacudida corta al acertar o fallar.
        Vector3 temblor = Vector3.zero;
        if (sacudida > 0.001f)
        {
            Vector2 r = Random.insideUnitCircle * sacudida;
            temblor = rot * new Vector3(r.x, r.y, 0f);
            sacudida = Mathf.MoveTowards(sacudida, 0f, dt * 0.8f);
        }

        transform.SetPositionAndRotation(hombroPos + atras * distanciaActual + temblor, rot);
    }

    // Color y apertura de la mira según lo que hay debajo:
    //  blanco = nada · amarillo = un estudiante · rojo = alguien que se está colando (anillo)
    //  gris = fuera del alcance de la herramienta. Las rayas se abren al caminar.
    void ActualizarMira()
    {
        if (rayas == null) return;
        float dt = Time.unscaledDeltaTime;
        var e = jugador.ObjetivoMira;
        float alcance = jugador.AlcanceActual;
        float dist = Vector3.Distance(jugador.transform.position, jugador.PuntoApuntado);
        bool fuera = alcance > 0f && dist > alcance + 0.5f;
        bool colandose = e != null && !e.EsInocente &&
            (e.Estado == EstadoEstudiante.Aproximacion || e.Estado == EstadoEstudiante.Intento);

        Color c = fuera ? new Color(1f, 1f, 1f, 0.35f)
                : colandose ? new Color(1f, 0.25f, 0.2f, 1f)
                : e != null ? new Color(1f, 0.9f, 0.35f, 1f)
                : new Color(1f, 1f, 1f, 0.9f);

        float velocidad = jugador.Velocidad.magnitude;
        float objetivoApertura = 7f + Mathf.Clamp01(velocidad / 4f) * 9f - (e != null ? 3f : 0f);
        apertura = Mathf.Lerp(apertura, objetivoApertura, 1f - Mathf.Exp(-dt * 14f));

        for (int i = 0; i < 4; i++)
        {
            Vector2 dir = i == 0 ? Vector2.up : i == 1 ? Vector2.down : i == 2 ? Vector2.left : Vector2.right;
            rayas[i].anchoredPosition = dir * (apertura + 5f);
            rayas[i].GetComponent<Image>().color = c;
        }
        punto.color = c;
        aro.color = new Color(c.r, c.g, c.b, colandose ? 0.55f : 0f);
        aro.rectTransform.sizeDelta = Vector2.one * (apertura * 2f + 18f);

        // X de golpe: aparece y se desvanece en 0,3 s.
        float t = tiempoGolpe < 0f ? 1f : (Time.unscaledTime - tiempoGolpe) / 0.3f;
        foreach (var m in marcaGolpe)
        {
            m.enabled = t < 1f;
            if (t < 1f) m.color = new Color(colorGolpe.r, colorGolpe.g, colorGolpe.b, 1f - t);
        }
    }

    // Mira en el centro de la pantalla: punto, cuatro rayitas, un aro para los colados y la X de golpe.
    void CrearMira()
    {
        mira = new GameObject("Mira (cámara al hombro)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var c = mira.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 5;
        var esc = mira.GetComponent<CanvasScaler>();
        esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        esc.referenceResolution = new Vector2(1920f, 1080f);
        esc.matchWidthOrHeight = 0.5f;

        // Sombra oscura debajo de todo, para que se lea sobre el cielo y el pasto claro.
        punto = Punto(mira.transform, 6f, Color.white).GetComponent<Image>();
        punto.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.6f);
        aro = Punto(mira.transform, 30f, Color.clear, true).GetComponent<Image>();
        rayas = new RectTransform[4];
        for (int i = 0; i < 4; i++)
        {
            bool vertical = i < 2;
            rayas[i] = Barra(mira.transform, vertical ? new Vector2(3f, 10f) : new Vector2(10f, 3f), 0f);
        }
        marcaGolpe = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            float ang = 45f + 90f * i;
            var rt = Barra(mira.transform, new Vector2(3f, 12f), ang);
            Vector2 dir = Quaternion.Euler(0f, 0f, ang) * Vector2.up;
            rt.anchoredPosition = dir * 13f;
            marcaGolpe[i] = rt.GetComponent<Image>();
            marcaGolpe[i].enabled = false;
        }
        mira.SetActive(false);
    }

    // Letrero corto en pantalla al cambiar de cámara (para saber que la V sí hizo algo).
    void CrearAviso()
    {
        var go = new GameObject("Aviso de cámara", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 60;
        var esc = go.GetComponent<CanvasScaler>();
        esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        esc.referenceResolution = new Vector2(1920f, 1080f);
        esc.matchWidthOrHeight = 0.5f;
        var t = new GameObject("Texto", typeof(RectTransform), typeof(Text));
        t.transform.SetParent(go.transform, false);
        var rt = (RectTransform)t.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -200f);
        rt.sizeDelta = new Vector2(900f, 120f);
        aviso = t.GetComponent<Text>();
        aviso.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        aviso.fontSize = 40;
        aviso.fontStyle = FontStyle.Bold;
        aviso.alignment = TextAnchor.MiddleCenter;
        aviso.raycastTarget = false;
        aviso.supportRichText = true;
        t.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        aviso.enabled = false;
    }

    void Avisar(string texto)
    {
        if (aviso == null) return;
        aviso.text = texto;
        avisoHasta = Time.unscaledTime + 1.6f;
    }

    static RectTransform Barra(Transform padre, Vector2 tam, float angulo)
    {
        var go = new GameObject("Raya", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = tam;
        rt.localRotation = Quaternion.Euler(0f, 0f, angulo);
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        go.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.6f);
        return rt;
    }

    static Sprite circulo, anillo;

    // Círculo o aro dibujado en código (no depende de recursos del editor).
    static Sprite Circulo(bool hueco)
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01((1f - r) * n / 2f);
                if (hueco) a *= Mathf.Clamp01((r - 0.78f) * n / 2f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
    }

    static GameObject Punto(Transform padre, float tam, Color color, bool hueco = false)
    {
        var go = new GameObject("Punto", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(tam, tam);
        var img = go.GetComponent<Image>();
        if (hueco) { if (anillo == null) anillo = Circulo(true); img.sprite = anillo; }
        else { if (circulo == null) circulo = Circulo(false); img.sprite = circulo; }
        img.color = color;
        img.raycastTarget = false;
        return go;
    }
}
