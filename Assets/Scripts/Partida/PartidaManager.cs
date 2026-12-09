using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum EstadoPartida { Intro, Jugando, Pausa, Terminada }

// Tipos de lo que pasa en la partida, para el HUD (avisos) y el audio.
public enum EventoPartida { Expulsado, Desistido, Infiltrado, FalsoPositivo, SobreAsegurado, CambioFase, Timbre, Derrota, VasTarde }

// Lo que pasó en una partida: alimenta el HUD y la pantalla de resultados (GDD 10.1).
[Serializable]
public class EstadisticasPartida
{
    public int expulsados, desistidos;
    public int infiltradosDelante, infiltradosDetras;
    public int falsosPositivos, sobreAsegurados;
    public int frustradosDelante;        // frustrados que iban a un hueco de la zona caliente
    public int frustradosSinPuesto;      // frustrados que aún no habían escogido hueco
    public int dignidad;
    public readonly Dictionary<string, int> infiltradosPorFacultad = new Dictionary<string, int>();

    public int Frustrados => expulsados + desistidos;
    public int Infiltrados => infiltradosDelante + infiltradosDetras;
}

// El GameManager de la partida (GDD 3, 5, 6 y 10). Dueño: Héctor.
// Lleva el reloj de 10:00 a 12:00, la Paciencia de la fila, el Escándalo, la Dignidad y las
// estadísticas; escucha los eventos del Estudiante (Saldaña) y termina la partida con el timbre
// o con la derrota (Paciencia en 0). El HUD y el audio solo leen esto y escuchan sus eventos.
[DefaultExecutionOrder(-200)]
public class PartidaManager : MonoBehaviour
{
    public static PartidaManager Instancia { get; private set; }

    public PartidaConfig config;
    [Tooltip("Si queda vacío se busca en la escena.")]
    public Fila fila;
    [Tooltip("Si queda vacío se busca en la escena.")]
    public SpawnerEstudiantes spawner;
    [Tooltip("Empieza jugando sin la pantalla de inicio (útil para probar).")]
    public bool saltarIntro;

    // Modo prueba de rendimiento (solo builds): si junto al .exe existe "prueba_rendimiento.txt",
    // la partida arranca sola, corre los 240 s, guarda el informe en Logs/ y el juego se cierra.
    public bool ModoPruebaRendimiento { get; private set; }

    public EstadoPartida Estado { get; private set; } = EstadoPartida.Intro;
    public float Segundos { get; private set; }
    public float Paciencia { get; private set; }
    public float Escandalo { get; private set; }
    public bool Derrota { get; private set; }
    // Con los colados que se metieron delante se sirvió después de la hora límite: llegó tarde al
    // parcial (GDD 2.1). Como la derrota, el día no cuenta y se repite.
    public bool LlegoTarde { get; private set; }
    public bool PierdeElDia => Derrota || LlegoTarde;
    bool avisoTarde;
    public string FaseActual { get; private set; } = "";
    public EstadisticasPartida Stats { get; private set; } = new EstadisticasPartida();
    public ResultadoPartida Resultado { get; private set; }
    public float Velocidad { get; private set; } = 1f;   // F4 en depuración

    // Día de la semana que se juega (0 = lunes). En la intro sigue a Semana (Carlos), que se puede
    // cambiar desde la selección de herramientas; al empezar queda fijo, así los resultados hablan
    // del día jugado aunque Semana ya haya avanzado al siguiente.
    public int Dia => diaAlEmpezar >= 0 ? diaAlEmpezar : Semana.Dia;
    public string NombreDia => Semana.Nombre(Dia);
    public HistoriaDia HistoriaHoy => Cfg.HistoriaDe(Dia);
    int diaAlEmpezar = -1;

    // Historia del día (GDD 2.1): viñetas antes de la pantalla de reglas. Se ven una vez por día.
    public int PasoHistoria { get; private set; }
    public int TotalHistoria => HistoriaHoy != null && HistoriaHoy.vinetas != null ? HistoriaHoy.vinetas.Length : 0;
    public bool EnHistoria => Estado == EstadoPartida.Intro && !EnTitulo && PasoHistoria < TotalHistoria;
    // Flujo de la intro: título (JUGAR / GUÍA / OPCIONES) → historia del día → preparación
    // (elegir herramientas y ¡A LA FILA!) → partida. El título sale una vez por sesión.
    public bool EnTitulo { get; private set; }
    public bool EnPreparacion => Estado == EstadoPartida.Intro && !EnTitulo && !EnHistoria;
    // Lo pone el HUD mientras hay un menú emergente (guía, opciones): las teclas no avanzan detrás.
    public bool MenuEmergente { get; set; }
    static bool tituloVisto;
    public string TextoHistoria => EnHistoria ? HistoriaHoy.vinetas[PasoHistoria] : "";
    // Imagen de la viñeta actual (historieta a pantalla completa) o null si ese día no tiene.
    public Texture2D ImagenHistoria => EnHistoria ? HistoriaHoy.Imagen(PasoHistoria) : null;
    public event Action HistoriaCambiada;
    static int diaHistoriaVista = -1;
    CamaraIsometrica camIso;
    Transform foco;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstatico() { diaHistoriaVista = -1; tituloVisto = false; }   // también sin recarga de dominio en el editor

    public PartidaConfig Cfg => config != null ? config : (configPorDefecto ??= ScriptableObject.CreateInstance<PartidaConfig>());
    public float Progreso => Mathf.Clamp01(Segundos / Mathf.Max(1f, Cfg.duracion));
    public float MinutoDeJuego => Puntaje.MinutoDeJuego(Segundos, Cfg.duracion, Cfg.minutoInicio, Cfg.minutoFin);
    public string HoraTexto => Puntaje.Hora(MinutoDeJuego);
    // Puesto del protagonista en la fila real (#40 del GDD con la fila de 20 de la escena).
    public int PuestoJugador => (fila != null ? fila.puestoJugador + 1 : 11) + Cfg.personasMasAdelante;
    // Hora (en minutos del día) en que se serviría el almuerzo con los infiltrados de ahora.
    public float MinutoServidoEstimado => Cfg.minutoFin + Puntaje.MinutosAlmuerzo(PuestoJugador, Stats.infiltradosDelante, Cfg.minutosPorPersona);
    public Transform Jugador => jugador != null ? jugador.transform : null;
    // Lo que se puede gastar en aliados: lo guardado de días anteriores más lo ganado hoy.
    public int DignidadDisponible => Semana.Dignidad + Mathf.Max(0, Stats.dignidad);

    public event Action<EstadoPartida> EstadoCambiado;
    public event Action<EventoPartida, Estudiante, string> Evento;   // texto corto para el aviso
    public event Action EstadisticasCambiadas;

    PartidaConfig configPorDefecto;
    JugadorIsometrico jugador;
    CinturonHerramientas cinturon;

    void Awake()
    {
        Inicializar();
        // Aliados (Q), estilo visual y modelo del protagonista: se agregan solos para no tener que tocar la escena.
        if (GetComponent<AliadosPartida>() == null) gameObject.AddComponent<AliadosPartida>();
        if (GetComponent<EstiloVisual>() == null) gameObject.AddComponent<EstiloVisual>();
        if (jugador != null && jugador.GetComponent<ModeloJugador>() == null) jugador.gameObject.AddComponent<ModeloJugador>();
    }

    // Público para poder inicializarlo fuera de Play (pruebas).
    public void Inicializar()
    {
        Instancia = this;
        if (fila == null) fila = FindAnyObjectByType<Fila>();
        if (spawner == null) spawner = FindAnyObjectByType<SpawnerEstudiantes>();
        jugador = FindAnyObjectByType<JugadorIsometrico>();
        cinturon = FindAnyObjectByType<CinturonHerramientas>();
        Paciencia = Cfg.pacienciaInicial;
        if (!Application.isEditor && System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath, "..", "prueba_rendimiento.txt")))
        {
            ModoPruebaRendimiento = true;
            saltarIntro = true;
            Application.runInBackground = true;   // que no se detenga si pierde el foco
        }
        // El spawner de Saldaña usa este reloj: así se detiene en la intro, la pausa y el final.
        SpawnerEstudiantes.RelojExterno = () => Segundos;
        // Con Escándalo los colados se animan y llegan más seguido (hasta ritmoExtraConEscandalo).
        SpawnerEstudiantes.MultiplicadorIntervalo = () => 1f / (1f + Cfg.ritmoExtraConEscandalo * Escandalo / 100f);
        Time.timeScale = 0f;
        PermitirControl(false);
    }

    void OnEnable()
    {
        Estudiante.OnExpulsado += AlExpulsado;
        Estudiante.OnDesistido += AlDesistido;
        Estudiante.OnAsegurado += AlAsegurado;
        Estudiante.OnFalsoPositivo += AlFalsoPositivo;
        Estudiante.OnActuoSobreAsegurado += AlSobreAsegurado;
        SpawnerEstudiantes.OnCambioFase += AlCambioFase;
    }

    void OnDisable()
    {
        Estudiante.OnExpulsado -= AlExpulsado;
        Estudiante.OnDesistido -= AlDesistido;
        Estudiante.OnAsegurado -= AlAsegurado;
        Estudiante.OnFalsoPositivo -= AlFalsoPositivo;
        Estudiante.OnActuoSobreAsegurado -= AlSobreAsegurado;
        SpawnerEstudiantes.OnCambioFase -= AlCambioFase;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
        SpawnerEstudiantes.RelojExterno = null;
        SpawnerEstudiantes.MultiplicadorIntervalo = null;
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (saltarIntro || diaHistoriaVista == Dia) PasoHistoria = TotalHistoria;
        if (saltarIntro) { Empezar(); return; }
        EnTitulo = !tituloVisto;
        if (EnTitulo) { HistoriaCambiada?.Invoke(); return; }
        if (EnHistoria) IniciarHistoria();
        else HistoriaCambiada?.Invoke();
    }

    // Botón JUGAR del título (o Enter).
    public void SalirTitulo()
    {
        if (!EnTitulo) return;
        EnTitulo = false;
        tituloVisto = true;
        if (EnHistoria) IniciarHistoria();
        else HistoriaCambiada?.Invoke();
    }

    // =============================== Flujo ===============================

    void Update()
    {
        var kb = Keyboard.current;
        switch (Estado)
        {
            case EstadoPartida.Intro:
                if (MenuEmergente) { MoverFoco(); break; }
                bool tecla = Pulso(kb?.enterKey) || Pulso(kb?.spaceKey) || Pulso(kb?.numpadEnterKey);
                bool clic = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !SobreUI();
                if (EnTitulo) { if (tecla) SalirTitulo(); }
                else if (EnHistoria)
                {
                    if (Pulso(kb?.escapeKey)) TerminarHistoria();
                    else if (tecla || clic) AvanzarHistoria();
                    MoverFoco();
                }
                // Preparación: solo Enter o el botón ¡A LA FILA! (un clic suelto no empieza mientras eliges).
                else if (tecla) Empezar();
                break;

            case EstadoPartida.Jugando:
                if (Pulso(kb?.escapeKey) || Pulso(kb?.pKey)) { Pausar(true); break; }
                Depuracion(kb);
                Segundos += Time.deltaTime;
                if (Segundos >= Cfg.duracion) { Segundos = Cfg.duracion; Terminar(false); }
                break;

            case EstadoPartida.Pausa:
                if (MenuEmergente) break;
                if (Pulso(kb?.escapeKey) || Pulso(kb?.pKey) || Pulso(kb?.enterKey)) Pausar(false);
                else if (Pulso(kb?.rKey)) Reiniciar();
                break;

            case EstadoPartida.Terminada:
                if (Pulso(kb?.rKey) || Pulso(kb?.enterKey)) Continuar();
                break;
        }
    }

    static bool Pulso(UnityEngine.InputSystem.Controls.KeyControl k) => k != null && k.wasPressedThisFrame;
    // El clic sobre un botón de la intro (selección de herramientas de Carlos) no empieza la partida.
    // (La pantalla de inicio bloquea raycasts, así que se busca un botón, no cualquier UI.)
    static readonly List<UnityEngine.EventSystems.RaycastResult> golpesUI = new List<UnityEngine.EventSystems.RaycastResult>();
    static bool SobreUI()
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null || Mouse.current == null) return false;
        var datos = new UnityEngine.EventSystems.PointerEventData(es) { position = Mouse.current.position.ReadValue() };
        golpesUI.Clear();
        es.RaycastAll(datos, golpesUI);
        foreach (var g in golpesUI)
            if (g.gameObject != null && g.gameObject.GetComponentInParent<UnityEngine.UI.Selectable>() != null) return true;
        return false;
    }

    // =============================== Historia de apertura ===============================

    void IniciarHistoria()
    {
        camIso = FindAnyObjectByType<CamaraIsometrica>();
        if (camIso != null && fila != null)
        {
            foco = new GameObject("Foco de la historia").transform;
            foco.position = PuntoFoco(PasoHistoria);
            camIso.objetivo = foco;
            camIso.ActualizarAhora();
        }
        HistoriaCambiada?.Invoke();
    }

    public void AvanzarHistoria()
    {
        if (!EnHistoria) return;
        PasoHistoria++;
        if (PasoHistoria >= TotalHistoria) TerminarHistoria();
        else HistoriaCambiada?.Invoke();
    }

    public void TerminarHistoria()
    {
        PasoHistoria = TotalHistoria;
        diaHistoriaVista = Dia;
        if (camIso != null && jugador != null)
        {
            camIso.objetivo = jugador.transform;
            camIso.ActualizarAhora();
        }
        if (foco != null) Destroy(foco.gameObject);
        HistoriaCambiada?.Invoke();
    }

    // La cámara recorre la fila (tu puesto, la puerta, la zona caliente...) y en la última viñeta llega a ti.
    Vector3 PuntoFoco(int paso)
    {
        Vector3 tu = jugador != null ? jugador.transform.position : Vector3.zero;
        if (fila == null || paso >= TotalHistoria - 1) return fila == null || jugador != null ? tu : fila.Posicion(fila.puestoJugador);
        int tuyo = Mathf.Clamp(fila.puestoJugador, 0, fila.Cantidad - 1);
        switch (paso % 3)
        {
            case 1: return fila.Posicion(0);
            case 2: return fila.Posicion(tuyo / 2);
            default: return fila.Posicion(tuyo);
        }
    }

    // El tiempo del juego está detenido en la intro: la cámara se mueve con tiempo real.
    void MoverFoco()
    {
        if (foco == null || camIso == null) return;
        Vector3 destino = PuntoFoco(PasoHistoria);
        foco.position = Vector3.Lerp(foco.position, destino, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
        camIso.ActualizarAhora();
    }

    public void Empezar()
    {
        if (Estado != EstadoPartida.Intro) return;
        diaAlEmpezar = Semana.Dia;
        CambiarEstado(EstadoPartida.Jugando);
        Time.timeScale = Velocidad;
        // Un cuadro después: el mismo clic que empieza la partida no debe disparar una herramienta.
        if (Application.isPlaying) StartCoroutine(PermitirControlLuego());
        else PermitirControl(true);
    }

    IEnumerator PermitirControlLuego()
    {
        yield return null;
        if (Estado == EstadoPartida.Jugando) PermitirControl(true);
    }

    public void Pausar(bool pausar)
    {
        if (pausar && Estado == EstadoPartida.Jugando)
        {
            CambiarEstado(EstadoPartida.Pausa);
            Time.timeScale = 0f;
            PermitirControl(false);
        }
        else if (!pausar && Estado == EstadoPartida.Pausa)
        {
            CambiarEstado(EstadoPartida.Jugando);
            Time.timeScale = Velocidad;
            if (Application.isPlaying) StartCoroutine(PermitirControlLuego());
            else PermitirControl(true);
        }
    }

    // Ganó el último día (viernes): se completó la semana.
    public bool SemanaCompletada => Estado == EstadoPartida.Terminada && !PierdeElDia && Semana.EsUltimoDia(Dia);

    // Botón de los resultados: siguiente día, repetir el día perdido o, si se completó la semana,
    // empezar una semana nueva desde el lunes.
    public void Continuar()
    {
        if (SemanaCompletada && !ModoPruebaRendimiento) Semana.Reiniciar();
        Reiniciar();
    }

    public void Reiniciar()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameObject.scene.buildIndex >= 0 ? gameObject.scene.buildIndex : 0);
    }

    public void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // El timbre de las 12:00 (derrota = false) o la fila que se harta (derrota = true).
    public void Terminar(bool derrota)
    {
        if (Estado == EstadoPartida.Terminada) return;
        Derrota = derrota;
        LlegoTarde = !derrota && MinutoServidoEstimado > Cfg.minutoLimiteParcial;
        Time.timeScale = 0f;     // GDD 10: se congela la acción
        PermitirControl(false);
        Resultado = ResultadoPartida.Calcular(Stats, Cfg, PuestoJugador, derrota, fila);
        Stats.dignidad += Resultado.dignidadBonus;
        Evento?.Invoke(derrota ? EventoPartida.Derrota : EventoPartida.Timbre, null, derrota ? "¡La fila se hartó!" : "¡Sonó el timbre!");
        CambiarEstado(EstadoPartida.Terminada);
        EstadisticasCambiadas?.Invoke();
        if (ModoPruebaRendimiento && Application.isPlaying) StartCoroutine(CerrarLuego());
    }

    IEnumerator CerrarLuego()
    {
        yield return new WaitForSecondsRealtime(4f);
        Application.Quit();
    }

    void CambiarEstado(EstadoPartida nuevo)
    {
        Estado = nuevo;
        EstadoCambiado?.Invoke(nuevo);
    }

    void PermitirControl(bool si)
    {
        if (jugador != null) jugador.enabled = si;
        if (cinturon != null) cinturon.enabled = si;
    }

    // =============================== Aliados ===============================

    // Gasta primero lo ganado hoy y luego lo guardado de días anteriores.
    public void GastarDignidad(int costo)
    {
        int deHoy = Mathf.Min(costo, Mathf.Max(0, Stats.dignidad));
        Stats.dignidad -= deHoy;
        if (costo > deHoy) Semana.Dignidad -= costo - deHoy;
        EstadisticasCambiadas?.Invoke();
    }

    // El vigilante calma el Escándalo.
    public void ConsumirEscandalo()
    {
        Escandalo = 0f;
        EstadisticasCambiadas?.Invoke();
    }

    // Con el menú de aliados abierto, 1–4 no cambian de herramienta.
    public void BloquearHerramientas(bool bloquear)
    {
        if (cinturon != null && Estado == EstadoPartida.Jugando) cinturon.enabled = !bloquear;
    }

    void Depuracion(Keyboard kb)
    {
        if (kb == null || !Cfg.teclasDeDepuracion || !(Application.isEditor || Debug.isDebugBuild)) return;
        if (kb.f4Key.wasPressedThisFrame)
        {
            Velocidad = Velocidad > 1f ? 1f : 3f;
            Time.timeScale = Velocidad;
        }
        if (kb.f5Key.wasPressedThisFrame) Terminar(false);
        if (kb.f6Key.wasPressedThisFrame) UsarContraElMasCercano(false);
        if (kb.f7Key.wasPressedThisFrame) UsarContraElMasCercano(true);   // contra un inocente: falso positivo
    }

    // F6 (depuración): usa la herramienta actual hacia el colado vulnerable más cercano,
    // para probar herramientas, Vergüenza y expulsiones sin depender de la puntería.
    void UsarContraElMasCercano(bool inocente)
    {
        if (cinturon == null || cinturon.Actual == null || jugador == null) return;
        Estudiante mejor = null;
        float mejorD = float.MaxValue;
        foreach (var e in FindObjectsByType<Estudiante>())
        {
            if (e.EsInocente != inocente || e.Estado == EstadoEstudiante.Expulsado || e.Estado == EstadoEstudiante.Desistido) continue;
            if (!inocente && e.Estado == EstadoEstudiante.Asegurado) continue;
            float d = (e.transform.position - jugador.transform.position).sqrMagnitude;
            if (d < mejorD) { mejorD = d; mejor = e; }
        }
        if (mejor == null) { Debug.Log("[Héctor] F6/F7: no hay a quién apuntar."); return; }
        float alcance = cinturon.Actual.datos != null ? cinturon.Actual.datos.alcance : 3f;
        if (Mathf.Sqrt(mejorD) > alcance + 0.3f)
        {
            Debug.Log($"[Héctor] {(inocente ? "F7" : "F6")}: {mejor.name} está a {Mathf.Sqrt(mejorD):0.0} m (alcance {alcance:0.#} m): no se usa.");
            return;
        }
        Vector3 origen = jugador.OrigenHerramientas;
        Vector3 dir = mejor.transform.position + Vector3.up - origen;
        dir.y = 0f;
        bool ok = cinturon.Actual.IntentarUsar(origen, dir.normalized, cinturon.gameObject);
        Debug.Log($"[Héctor] {(inocente ? "F7" : "F6")}: {cinturon.Actual.Tipo} hacia {mejor.name} ({(mejor.facultad != null ? mejor.facultad.nombre : "?")}, " +
                  $"{mejor.Estado}, a {Mathf.Sqrt(mejorD):0.0} m) → {(ok ? "usada" : "no lista")}; ahora {mejor.Estado}, Vergüenza {mejor.Verguenza:0}");
    }

    // =============================== Eventos del Estudiante (contrato 14.4) ===============================

    bool Cuenta => Estado == EstadoPartida.Jugando;

    // Públicos para poder probarlos sin escena.
    public void AlExpulsado(Estudiante e)
    {
        if (!Cuenta) return;
        Stats.expulsados++;
        Stats.dignidad += Cfg.dignidadExpulsado;
        ContarFrustrado(e);
        CalmarEscandalo();
        string texto = $"¡Expulsado! +{Cfg.dignidadExpulsado}";
        if (e != null && e.EnZonaCaliente)
        {
            Paciencia = Mathf.Min(Cfg.pacienciaInicial, Paciencia + Cfg.bonoExpulsadoZonaCaliente);
            texto += "  Paciencia +" + Cfg.bonoExpulsadoZonaCaliente.ToString("0");
        }
        Avisar(EventoPartida.Expulsado, e, texto);
    }

    public void AlDesistido(Estudiante e)
    {
        if (!Cuenta) return;
        Stats.desistidos++;
        Stats.dignidad += Cfg.dignidadDesistido;
        ContarFrustrado(e);
        CalmarEscandalo();
        Avisar(EventoPartida.Desistido, e, $"Desistió +{Cfg.dignidadDesistido}");
    }

    public void AlAsegurado(Estudiante e)
    {
        if (!Cuenta) return;
        bool delante = e != null && e.EnZonaCaliente;
        if (delante)
        {
            Stats.infiltradosDelante++;
            Escandalo = Mathf.Min(100f, Escandalo + Cfg.escandaloPorInfiltrado);
        }
        else Stats.infiltradosDetras++;
        string fac = e != null && e.facultad != null ? e.facultad.nombre : "Sin facultad";
        Stats.infiltradosPorFacultad.TryGetValue(fac, out int n);
        Stats.infiltradosPorFacultad[fac] = n + 1;
        Avisar(EventoPartida.Infiltrado, e, delante ? "¡Se coló delante de ti!" : "Se coló detrás de ti");
        // Una vez por partida: con estos colados ya no alcanzas a servirte antes del parcial.
        if (delante && !avisoTarde && MinutoServidoEstimado > Cfg.minutoLimiteParcial)
        {
            avisoTarde = true;
            Evento?.Invoke(EventoPartida.VasTarde, null, "¡Ya vas tarde para el parcial!");
        }
    }

    public void AlFalsoPositivo(Estudiante e)
    {
        if (!Cuenta) return;
        Stats.falsosPositivos++;
        CambiarPaciencia(-Cfg.penalFalsoPositivo);
        Avisar(EventoPartida.FalsoPositivo, e, $"¡Era inocente! Paciencia −{Cfg.penalFalsoPositivo:0}");
    }

    public void AlSobreAsegurado(Estudiante e)
    {
        if (!Cuenta) return;
        Stats.sobreAsegurados++;
        CambiarPaciencia(-Cfg.penalSobreAsegurado);
        Avisar(EventoPartida.SobreAsegurado, e, $"Ya está adentro. Paciencia −{Cfg.penalSobreAsegurado:0}");
    }

    void AlCambioFase(FaseSpawn fase)
    {
        if (fase == null || fase.nombre == FaseActual) return;
        bool primera = string.IsNullOrEmpty(FaseActual);
        FaseActual = fase.nombre;
        if (!primera) Evento?.Invoke(EventoPartida.CambioFase, null, fase.nombre);
        EstadisticasCambiadas?.Invoke();
    }

    // Cada colado frustrado calma un poco a la fila.
    void CalmarEscandalo() => Escandalo = Mathf.Max(0f, Escandalo - Cfg.escandaloPorFrustrado);

    void ContarFrustrado(Estudiante e)
    {
        if (e == null || e.Puesto < 0) Stats.frustradosSinPuesto++;
        else if (e.EnZonaCaliente) Stats.frustradosDelante++;
    }

    void CambiarPaciencia(float delta)
    {
        Paciencia = Mathf.Clamp(Paciencia + delta, 0f, Cfg.pacienciaInicial);
        if (Paciencia <= 0f && Cuenta)
        {
            if (Application.isPlaying) StartCoroutine(TerminarAlFinalDelCuadro());
            else Terminar(true);
        }
    }

    // Se termina después de avisar del falso positivo, para que el HUD y el audio lo muestren.
    IEnumerator TerminarAlFinalDelCuadro()
    {
        yield return new WaitForEndOfFrame();
        Terminar(true);
    }

    void Avisar(EventoPartida tipo, Estudiante e, string texto)
    {
        Evento?.Invoke(tipo, e, texto);
        EstadisticasCambiadas?.Invoke();
    }
}

// Lo que muestra la pantalla de resultados (GDD 10).
public class ResultadoPartida
{
    public float efectividad;
    public string rango;
    public int dignidadBonus;
    public float minutosAlmuerzo;      // después de las 12:00
    public float minutosSinTi;         // si nadie hubiera defendido la fila
    public string facultadMasDificil;  // la que más infiltrados logró

    public static ResultadoPartida Calcular(EstadisticasPartida s, PartidaConfig c, int puesto, bool derrota, Fila fila)
    {
        var r = new ResultadoPartida();
        // Solo cuentan los que se metieron delante: los de detrás no te atrasan (GDD 2.1).
        r.efectividad = Puntaje.Efectividad(s.Frustrados, s.infiltradosDelante, s.falsosPositivos, c.penalEfectividadPorFalso);
        r.rango = Puntaje.Rango(r.efectividad, s.falsosPositivos, derrota);
        r.dignidadBonus = Puntaje.DignidadBonus(r.rango);
        r.minutosAlmuerzo = Puntaje.MinutosAlmuerzo(puesto, s.infiltradosDelante, c.minutosPorPersona);

        // Sin ti: también habrían entrado delante los frustrados que iban a la zona caliente,
        // y la parte proporcional de los que aún no habían escogido hueco.
        float proporcion = fila != null && fila.Cantidad > 0 ? (float)fila.puestoJugador / fila.Cantidad : 0.5f;
        int extra = s.frustradosDelante + Mathf.RoundToInt(s.frustradosSinPuesto * proporcion);
        r.minutosSinTi = Puntaje.MinutosAlmuerzo(puesto, s.infiltradosDelante + extra, c.minutosPorPersona);

        int max = 0;
        foreach (var kv in s.infiltradosPorFacultad)
            if (kv.Value > max) { max = kv.Value; r.facultadMasDificil = kv.Key; }
        return r;
    }
}
