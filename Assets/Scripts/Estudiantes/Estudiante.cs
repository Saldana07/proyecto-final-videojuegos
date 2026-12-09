using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// Estudiante que llega a la fila (GDD 4.2). Dueño: Saldaña.
// Máquina de estados: Merodeo → Aproximación → Intento → Asegurado / Expulsado / Desistido.
// Recibe las herramientas de Carlos (IReceptorHerramienta) y avisa a Héctor con eventos.
// Regla de oro: un colado solo es vulnerable con anillo, en Aproximación (amarillo) o Intento
// (rojo). Mientras da vueltas (Merodeo) todavía no ha hecho nada y cuando llega a Asegurado es intocable.
[RequireComponent(typeof(NavMeshAgent))]
public class Estudiante : MonoBehaviour, IReceptorHerramienta
{
    // ---------------- Contrato 14.4: los dispara Saldaña, los escucha Héctor ----------------
    public static event System.Action<Estudiante> OnExpulsado;            // colado expulsado (+10 Dignidad; +2 Paciencia si EnZonaCaliente)
    public static event System.Action<Estudiante> OnAsegurado;            // colado infiltrado (nunca se dispara por inocentes)
    public static event System.Action<Estudiante> OnDesistido;            // colado que se rindió (+5 Dignidad)
    public static event System.Action<Estudiante> OnFalsoPositivo;        // herramienta usada sobre un inocente (−15 Paciencia)
    public static event System.Action<Estudiante> OnActuoSobreAsegurado;  // herramienta sobre un colado ya Asegurado (−5 Paciencia)
    public static event System.Action<Estudiante, EstadoEstudiante> OnCambioEstado; // telemetría / depuración
    public static event System.Action<Estudiante> OnArgumento;            // Derecho argumentó y congeló una herramienta (para el audio/HUD)
    public static event System.Action<Estudiante> OnTratoRoto;            // se expuso a un cómplice y su colado desistió
    public static event System.Action<Estudiante, TipoHerramienta> OnResistio; // la herramienta no le hizo nada (Héctor: aviso "¡RESISTE!")

    [Header("Datos")]
    public FacultadData facultad;
    public ConfigEstudiantes config;
    public TipoInocente tipoInocente = TipoInocente.Ninguno;

    [Header("Partes del prefab")]
    public Renderer cuerpo;
    public Renderer anillo;
    public Transform puntoTell;
    public TextMesh etiqueta;

    public bool EsInocente => tipoInocente != TipoInocente.Ninguno;
    public EstadoEstudiante Estado { get; private set; } = EstadoEstudiante.Merodeo;
    public float Verguenza { get; private set; }         // 0–100: la barra que dibuja Héctor
    public float ProgresoIntento { get; private set; }   // 0–1 mientras se mete al hueco
    public int Puesto { get; private set; } = -1;        // puesto reservado u ocupado en la fila
    public bool EnZonaCaliente => Fila.Instancia != null && Puesto >= 0 && Fila.Instancia.EsZonaCaliente(Puesto);
    public float MultiplicadorVentana { get; set; } = 1f; // Estampida: 0,7 (ventanas 30 % más cortas)
    // Aliados de Héctor: el chismoso hace que la Vergüenza suba más a su alrededor (null = sin efecto).
    public static System.Func<Estudiante, float> MultiplicadorVerguenza;
    // Lo fotografió la cámara de Carlos: va más lento y Derecho ya no puede argumentar (GDD 7.2).
    public bool TieneEvidencia { get; private set; }
    // Deportes: el grupo con el que llegó (null = llegó solo).
    public GrupoColado Grupo { get; private set; }
    // Modo cómplice (GDD 7.1): para el colado es su cómplice; para el cómplice, su colado.
    public Estudiante Trato { get; private set; }
    public bool EsComplice => EsInocente && Trato != null;
    public bool Vulnerable => !EsInocente &&
        (Estado == EstadoEstudiante.Aproximacion || Estado == EstadoEstudiante.Intento);

    static readonly int IdBaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int IdColor = Shader.PropertyToID("_Color");
    static readonly Color ColorMano = new Color(1f, 0.2f, 0.7f);
    static readonly Color ColorReloj = new Color(1f, 0.85f, 0.2f);
    static ConfigEstudiantes configPorDefecto;
    static Transform jugador;

    NavMeshAgent agente;
    NavMeshObstacle obstaculo;
    Collider colision;
    GameObject tell;
    GameObject accesorio;   // mano levantada del cómplice o reloj del primíparo
    Renderer[] piel;        // modelo 3D (PielEstudiante); null = se dibuja la cápsula
    MaterialPropertyBlock bloque;
    Color colorCuerpo;
    float destello;
    float reloj;            // segundos en el estado actual (sin contar los frenados)
    float esperaMerodeo;
    float frenadoHasta;
    bool llegoAlMerodeo;
    bool entrando;
    Vector3 inicioIntento;
    Vector3 salida;
    int puestoPropio = -1;  // el puesto que dejó al ir al baño
    // Primíparo: se queda dudando cerca de un hueco antes de ir al final.
    Vector3 puntoDuda;
    bool dudando;
    bool yaDudo;
    float duracionDuda;
    // Optimización (Héctor): solo se toca el material y la etiqueta cuando algo cambia.
    Color colorPintado = new Color(-1f, -1f, -1f, -1f);
    int claveEtiqueta = int.MinValue;
    // Burbuja con la frase de la facultad (GDD 12.4): se ve aunque la etiqueta de depuración esté apagada.
    string burbuja;
    float burbujaHasta;

    // Con "Enter Play Mode Options" los static sobreviven entre un Play y otro: se limpian aquí
    // para no arrastrar suscriptores ni referencias de la partida anterior.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstaticos()
    {
        OnExpulsado = null;
        OnAsegurado = null;
        OnDesistido = null;
        OnFalsoPositivo = null;
        OnActuoSobreAsegurado = null;
        OnCambioEstado = null;
        OnArgumento = null;
        OnTratoRoto = null;
        configPorDefecto = null;
        jugador = null;
    }

    ConfigEstudiantes Cfg
    {
        get
        {
            if (config != null) return config;
            if (configPorDefecto == null) configPorDefecto = ScriptableObject.CreateInstance<ConfigEstudiantes>();
            return configPorDefecto;
        }
    }

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        obstaculo = GetComponent<NavMeshObstacle>();
        colision = GetComponent<Collider>();
        bloque = new MaterialPropertyBlock();
        // Todos con colores apagados: la facultad se reconoce por el tell, no por el color (GDD 7.3 y 12.4).
        colorCuerpo = Color.HSVToRGB(Random.value, 0.2f, Random.Range(0.55f, 0.8f));
        if (anillo != null) anillo.enabled = false;
        // Algunos estudiantes usan un modelo 3D al azar (Resources/Estudiantes/Skins).
        if (GetComponent<PielEstudiante>() == null) gameObject.AddComponent<PielEstudiante>();
    }

    void OnDestroy()
    {
        TerminarTrato();
        if (Fila.Instancia != null) Fila.Instancia.Liberar(this);
    }

    // =============================== Cómo entra al juego ===============================

    // Lo llama el Spawner antes de Llegar, para los que vienen en grupo (Deportes).
    public void UnirAGrupo(GrupoColado g)
    {
        Grupo = g;
        if (g != null && !g.miembros.Contains(this)) g.miembros.Add(this);
    }

    // Lo llama el Spawner: un colado (inocente = Ninguno) o un inocente que llega caminando.
    public void Llegar(Vector3 desde, FacultadData fac, TipoInocente inocente, Vector3 puntoSalida)
    {
        facultad = fac;
        tipoInocente = inocente;
        salida = puntoSalida;
        CrearTell();
        PrepararAgente(desde);
        agente.speed = EsInocente || facultad == null ? Cfg.velocidadInocente : facultad.velocidad;

        switch (tipoInocente)
        {
            case TipoInocente.Ninguno:
                EntrarMerodeo();
                break;
            case TipoInocente.PasaDeLargo:
                CambiarEstado(EstadoEstudiante.Merodeo);
                IrA(salida);
                break;
            case TipoInocente.Primiparo:
                IrAlFinalDeLaFila();
                if (Puesto >= 0 && Fila.Instancia != null)
                {
                    puntoDuda = Fila.Instancia.PuntoDuda();
                    IrA(puntoDuda); // primero pasa a dudar cerca de un hueco
                }
                break;
            default:
                IrAlFinalDeLaFila();
                break;
        }
    }

    // Lo llama la Fila al empezar: un inocente que ya estaba haciendo fila.
    public void ColocarEnFila(int puesto)
    {
        if (tipoInocente == TipoInocente.Ninguno) tipoInocente = TipoInocente.Legal;
        facultad = null;
        Puesto = puesto;
        transform.position = Fila.Instancia.Posicion(puesto);
        Asegurar();
    }

    // La Fila lo corre de puesto (se compactó o alguien se coló empujando).
    public void MoverAPuesto(int puesto)
    {
        Puesto = puesto;
        StartCoroutine(Deslizar(Fila.Instancia.Posicion(puesto), 0.6f, false));
    }

    // La Fila corrió el puesto que este estudiante tenía apartado (todavía no ha llegado).
    public void CambiarPuesto(int nuevo)
    {
        if (Grupo != null && Grupo.puestoBase == Puesto) Grupo.puestoBase = nuevo;
        Puesto = nuevo;
        if (!agente.enabled || !agente.isOnNavMesh) return; // en Intento la posición se calcula sola
        if (EsInocente)
        {
            bool dudandoAun = tipoInocente == TipoInocente.Primiparo && !yaDudo;
            if (!entrando && !dudandoAun) IrA(Fila.Instancia.Posicion(nuevo));
        }
        else if (Estado == EstadoEstudiante.Aproximacion) IrA(PuntoDeEspera());
    }

    // La Fila corrió el puesto de quien está en el baño.
    public void CambiarPuestoPropio(int nuevo) => puestoPropio = nuevo;

    // Hueco temporal (GDD 4.1): va al baño y vuelve a SU puesto. Al volver parece un colado,
    // pero es inocente (GDD 4.3): atacarlo es falso positivo.
    public void IrAlBano(Vector3 puntoBano, float segundos)
    {
        if (Estado != EstadoEstudiante.Asegurado || Trato != null) return;
        StartCoroutine(RutinaBano(puntoBano, segundos));
    }

    // Se cansó y se va para siempre: deja un hueco que luego se compacta.
    public void Abandonar()
    {
        if (Estado != EstadoEstudiante.Asegurado || Fila.Instancia == null || Trato != null) return;
        Vector3 desde = Fila.Instancia.Posicion(Puesto) - Fila.Instancia.LadoEn(Puesto);
        CambiarEstado(EstadoEstudiante.Desistido); // sin evento: es un inocente, no cuenta para Héctor
        Salir(desde, Cfg.velocidadInocente);
    }

    // =============================== Herramientas de Carlos ===============================

    public void RecibirHerramienta(TipoHerramienta tipo) =>
        RecibirHerramienta(new ImpactoHerramienta { tipo = tipo, origen = transform.position - transform.forward });

    public void RecibirHerramienta(ImpactoHerramienta impacto)
    {
        if (Estado == EstadoEstudiante.Expulsado || Estado == EstadoEstudiante.Desistido) return;
        destello = 0.25f;

        // Cómplice expuesto (GDD 7.1): silbato, megáfono o foto rompen el trato y su colado
        // desiste. Exponerlo es la jugada correcta, así que no cuenta como falso positivo.
        if (EsComplice && (impacto.rompeTratos || impacto.tipo == TipoHerramienta.Megafono || impacto.tipo == TipoHerramienta.Camara))
        {
            RomperTrato();
            return;
        }

        if (EsInocente || Estado == EstadoEstudiante.Asegurado)
        {
            // Silbato y cámara (sinCastigo): no cuentan como ataque. El silbato igual detiene
            // al inocente que viene caminando (GDD 8: "detiene 2 s a todos").
            if (impacto.sinCastigo)
            {
                if (Estado != EstadoEstudiante.Asegurado && impacto.frenarSegundos > 0f)
                    frenadoHasta = Mathf.Max(frenadoHasta, Time.time + impacto.frenarSegundos);
                return;
            }
            // Le tocó de rebote (estaba al lado del colado): se queja, pero la fila entiende.
            if (impacto.colateral)
            {
                Decir(impacto.tipo == TipoHerramienta.Agua ? "¡Ey, me mojaste!" : "¡Ay, mi oído!", 1.2f);
                return;
            }
            if (EsInocente) OnFalsoPositivo?.Invoke(this);
            else OnActuoSobreAsegurado?.Invoke(this);
            return;
        }

        // Colado que todavía da vueltas (sin anillo): no ha hecho nada, así que la herramienta no
        // le hace nada. Tampoco castiga: no es inocente. Para espantarlo basta acercarse.
        if (Estado == EstadoEstudiante.Merodeo)
        {
            Decir("¿Y yo qué hice?");
            return;
        }

        // Colado con anillo (Aproximación o Intento): aquí sí se puede actuar.
        // Derecho (GDD 7.2): sin Evidencia "argumenta" y te congela la herramienta. La cámara
        // (su counter) trae la Evidencia consigo, así que esa sí lo saca.
        if (facultad != null && facultad.argumentaSinEvidencia && !TieneEvidencia && !impacto.marcaEvidencia)
        {
            Argumentar(impacto);
            return;
        }
        // La resistencia de Derecho (megáfono) solo vale mientras no tenga Evidencia.
        bool resiste = facultad != null && impacto.tipo == facultad.resistencia &&
                       !(facultad.argumentaSinEvidencia && TieneEvidencia);
        if (resiste)
        {
            // Administración (GDD 7.2): con agua "se va y vuelve a intentar".
            if (facultad.vuelveAIntentar && Estado != EstadoEstudiante.Merodeo) Retirarse();
            else
            {
                // No le hace nada, pero que se note: así el jugador aprende qué herramienta no sirve.
                Decir(impacto.tipo == TipoHerramienta.Agua ? "¡Ni me mojó!" : "¡Ja! Ni me inmuto");
                OnResistio?.Invoke(this, impacto.tipo);
            }
            return;
        }
        // Grito: primero lo capta (se queda quieto mirando quién gritó) y después reacciona.
        float reaccion = impacto.tipo == TipoHerramienta.Megafono ? Cfg.segundosReaccionGrito : 0f;
        if (facultad != null && impacto.tipo == facultad.counter) { Expulsar(impacto.origen, reaccion); return; }
        // El silbato rompe el trato aunque no sea el counter del colado.
        if (Trato != null && impacto.rompeTratos) { RomperTrato(); return; }

        float mult = MultiplicadorVerguenza != null ? MultiplicadorVerguenza(this) : 1f;
        Verguenza = Mathf.Min(100f, Verguenza + impacto.verguenza * mult);
        if (Verguenza >= 100f) { Expulsar(impacto.origen, reaccion); return; }
        if (reaccion > 0f)
        {
            // No lo saca, pero se queda frío un momento: "¿yo?".
            frenadoHasta = Mathf.Max(frenadoHasta, Time.time + reaccion * 0.7f);
            Encarar(impacto.origen);
            Decir("¿Yo?", reaccion);
        }
        if (impacto.marcaEvidencia && !TieneEvidencia)
        {
            TieneEvidencia = true;
            if (agente != null) agente.speed *= 1f - impacto.ralentizar;
        }
        if (impacto.frenarSegundos > 0f) frenadoHasta = Mathf.Max(frenadoHasta, Time.time + impacto.frenarSegundos);
    }

    // =============================== Máquina de estados ===============================

    void Update()
    {
        float dt = Time.deltaTime;
        if (destello > 0f) destello -= dt;
        Pintar();
        ActualizarEtiqueta();

        if (Estado == EstadoEstudiante.Expulsado || Estado == EstadoEstudiante.Desistido) return;

        Verguenza = Mathf.Max(0f, Verguenza - Cfg.decaimientoVerguenza * dt);
        bool frenado = Time.time < frenadoHasta;
        if (agente.enabled && agente.isOnNavMesh) agente.isStopped = frenado;
        if (!frenado) reloj += dt;

        switch (Estado)
        {
            case EstadoEstudiante.Merodeo: ActualizarMerodeo(); break;
            case EstadoEstudiante.Aproximacion: ActualizarAproximacion(); break;
            case EstadoEstudiante.Intento: if (!frenado) ActualizarIntento(dt); break;
        }
    }

    void EntrarMerodeo()
    {
        CambiarEstado(EstadoEstudiante.Merodeo);
        llegoAlMerodeo = false;
        esperaMerodeo = Random.Range(Cfg.merodeoMin, Cfg.merodeoMax);
        Vector3 punto = Fila.Instancia != null ? Fila.Instancia.PuntoMerodeo() : transform.position;
        if (Grupo != null)
        {
            // El grupo da vueltas junto, un poco separado.
            if (!Grupo.tienePuntoMerodeo) { Grupo.puntoMerodeo = punto; Grupo.tienePuntoMerodeo = true; }
            punto = Grupo.puntoMerodeo + OffsetGrupo();
        }
        IrA(punto);
    }

    void ActualizarMerodeo()
    {
        if (EsInocente)
        {
            if (tipoInocente == TipoInocente.PasaDeLargo)
            {
                if (Llego()) Destroy(gameObject);
                return;
            }
            // Primíparo (GDD 4.3): se detiene cerca de un hueco mirando el reloj, como un colado.
            if (tipoInocente == TipoInocente.Primiparo && !yaDudo && Puesto >= 0 && Fila.Instancia != null)
            {
                if (!dudando)
                {
                    if (Llego() || DistanciaPlana(transform.position, puntoDuda) < 0.7f)
                    {
                        dudando = true;
                        reloj = 0f;
                        duracionDuda = Random.Range(1.5f, 2.5f);
                        if (agente.enabled && agente.hasPath) agente.ResetPath();
                        PonerAccesorio(new Vector3(0.38f, 1.05f, 0.22f), new Vector3(0.13f, 0.13f, 0.13f), ColorReloj);
                    }
                    else if (reloj > 20f) TerminarDuda();
                    return;
                }
                Mirar(Fila.Instancia.Posicion(Puesto));
                if (reloj >= duracionDuda) TerminarDuda();
                return;
            }
            // Legal, primíparo después de dudar o volviendo del baño: camina a su puesto y entra.
            if (Puesto >= 0 && !entrando && Fila.Instancia != null &&
                (Llego() || DistanciaPlana(transform.position, Fila.Instancia.Posicion(Puesto)) < 0.8f))
            {
                entrando = true;
                StartCoroutine(Deslizar(Fila.Instancia.Posicion(Puesto), 0.4f, true));
            }
            return;
        }

        if (JugadorCerca(Cfg.radioDisuasionMerodeo)) { Desistir(); return; }
        if (!llegoAlMerodeo && Llego()) { llegoAlMerodeo = true; reloj = 0f; }
        if (!llegoAlMerodeo)
        {
            if (reloj > 25f) Desistir(); // se quedó atascado
            return;
        }

        // Deportes: solo el líder busca hueco; los demás entran cuando el grupo ya tiene uno.
        if (Grupo != null && Grupo.Lider != this)
        {
            if (Grupo.Formado)
            {
                Puesto = Grupo.puestoBase;
                EntrarAproximacion();
            }
            else if (reloj > esperaMerodeo + Cfg.esperaMaxSinHueco + 2f) Desistir();
            return;
        }
        if (reloj < esperaMerodeo) return;

        int p = -1;
        // Administración (GDD 7.1): busca a alguien de la fila que le "guarde" el puesto.
        if (facultad != null && facultad.usaComplice && Fila.Instancia != null)
        {
            var complice = Fila.Instancia.BuscarComplice(this);
            if (complice != null)
            {
                HacerTrato(complice);
                p = complice.Puesto;
            }
        }
        if (p < 0 && Fila.Instancia != null) p = Fila.Instancia.ReservarHueco(this, transform.position);
        if (p >= 0)
        {
            Puesto = p;
            if (Grupo != null) Grupo.puestoBase = p;
            EntrarAproximacion();
        }
        else if (reloj > esperaMerodeo + Cfg.esperaMaxSinHueco)
        {
            Desistir();
        }
    }

    void EntrarAproximacion()
    {
        CambiarEstado(EstadoEstudiante.Aproximacion);
        MostrarTell(true);
        IrA(PuntoDeEspera());
    }

    // A qué puesto apunta: el de su cómplice, el del grupo o el que apartó.
    int PuestoObjetivo
    {
        get
        {
            if (!EsInocente && Trato != null && Trato.Puesto >= 0) return Trato.Puesto;
            if (Grupo != null && Grupo.Formado) return Grupo.puestoBase;
            return Puesto;
        }
    }

    // Dónde termina el Intento: en el hueco, o justo detrás de su cómplice.
    Vector3 DestinoIntento()
    {
        var f = Fila.Instancia;
        int i = PuestoObjetivo;
        if (!EsInocente && Trato != null) return f.Posicion(i) + f.DireccionEn(i) * f.separacion * 0.5f;
        return f.Posicion(i);
    }

    Vector3 PuntoDeEspera() =>
        DestinoIntento() + Fila.Instancia.LadoEn(PuestoObjetivo) * Cfg.distanciaIntento + OffsetGrupo();

    // Separa a los del grupo a lo largo de la fila (−1, 0, +1 × 0,9 m).
    Vector3 OffsetGrupo()
    {
        if (Grupo == null || Fila.Instancia == null) return Vector3.zero;
        int k = Grupo.Orden(this);
        int i = Grupo.Formado ? Grupo.puestoBase : 0;
        return Fila.Instancia.DireccionEn(i) * (k - 1) * 0.9f;
    }

    void ActualizarAproximacion()
    {
        if (JugadorCerca(Cfg.radioDisuasionAproximacion)) { Desistir(); return; }
        if (Grupo != null && Fila.Instancia.Bloqueado(PuestoObjetivo)) { TopaConConos(); return; }
        bool cerca = Llego() || DistanciaPlana(transform.position, PuntoDeEspera()) < 0.6f;
        if (!cerca)
        {
            if (reloj > 25f) Desistir();
            return;
        }
        if (agente.enabled && agente.hasPath) agente.ResetPath();
        Mirar(DestinoIntento());
        // Salud (GDD 7.2): casi no se detiene antes del hueco.
        float mult = facultad != null ? facultad.multiplicadorAproximacion : 1f;
        if (reloj >= Cfg.tiempoAproximacion * MultiplicadorVentana * mult) EntrarIntento();
    }

    void EntrarIntento()
    {
        CambiarEstado(EstadoEstudiante.Intento);
        ProgresoIntento = 0f;
        inicioIntento = transform.position;
        agente.enabled = false;
    }

    void ActualizarIntento(float dt)
    {
        if (Grupo != null && Fila.Instancia.Bloqueado(PuestoObjetivo)) { TopaConConos(); return; }
        float duracion = Mathf.Max(0.1f, (facultad != null ? facultad.tiempoIntento : 2f) * MultiplicadorVentana);
        ProgresoIntento = Mathf.Min(1f, ProgresoIntento + dt / duracion);
        Vector3 destino = DestinoIntento();
        float s = Mathf.SmoothStep(0f, 1f, ProgresoIntento);
        Vector3 p = Vector3.Lerp(inicioIntento, destino, s);
        // Se mete meneándose, para que se note que se está colando.
        Vector3 lado = Vector3.Cross(Vector3.up, destino - inicioIntento);
        if (lado.sqrMagnitude > 1e-4f) p += lado.normalized * Mathf.Sin(ProgresoIntento * Mathf.PI * 6f) * 0.12f * (1f - s);
        transform.position = p;
        if (ProgresoIntento >= 1f) TerminarIntento();
    }

    // Se terminó de meter: queda en su hueco, detrás de su cómplice o apretado con su grupo.
    void TerminarIntento()
    {
        var f = Fila.Instancia;
        int p = Puesto;
        if (Trato != null)
        {
            p = f.InsertarDetras(Trato.Puesto, this);
            TerminarTrato();
        }
        else if (Grupo != null)
        {
            p = f.EntrarEnGrupo(Grupo, this);
        }
        if (p < 0) { Desistir(); return; } // la fila está llena
        Puesto = p;
        Asegurar();
    }

    void Asegurar()
    {
        entrando = false;
        CambiarEstado(EstadoEstudiante.Asegurado);
        MostrarTell(false);
        agente.enabled = false;
        if (obstaculo != null) obstaculo.enabled = true;
        transform.position = Fila.Instancia.Posicion(Puesto);
        transform.rotation = Quaternion.LookRotation(-Fila.Instancia.DireccionEn(Puesto));
        Fila.Instancia.Ocupar(Puesto, this);
        if (!EsInocente) OnAsegurado?.Invoke(this);
    }

    void Argumentar(ImpactoHerramienta impacto)
    {
        var cinturon = impacto.usuario != null ? impacto.usuario.GetComponent<CinturonHerramientas>() : null;
        var herramienta = cinturon != null ? cinturon.Buscar(impacto.tipo) : null;
        if (herramienta != null) herramienta.Congelar(facultad.segundosCongelar);
        Decir(string.IsNullOrEmpty(facultad.frase) ? "¡Objeción!" : facultad.frase);
        OnArgumento?.Invoke(this);
    }

    // Los conos de Carlos cerraron el hueco que este colado había apartado (GDD 7.2 y 8).
    public void TopaConConos()
    {
        if (EsInocente) return;
        if (Estado != EstadoEstudiante.Aproximacion && Estado != EstadoEstudiante.Intento) return;
        Vector3 conos = Fila.Instancia != null && Puesto >= 0 ? Fila.Instancia.Posicion(Puesto) : transform.position + transform.forward;
        if (facultad != null && facultad.counter == TipoHerramienta.Conos) Expulsar(conos); // Salud: no alcanza a frenar
        else Desistir();
    }

    // Aliados de Héctor: el chisme le sube la Vergüenza poco a poco (solo si tiene anillo).
    // Al llegar a 100 lo expulsa, como cualquier herramienta.
    public void SumarVerguenza(float cantidad, Vector3 desde)
    {
        if (!Vulnerable || cantidad <= 0f) return;
        Verguenza = Mathf.Min(100f, Verguenza + cantidad);
        if (Verguenza >= 100f) Expulsar(desde);
    }

    // Aliados de Héctor: el vigilante saca al colado que se está metiendo. true si lo sacó.
    public bool LlegaElVigilante(Vector3 desde)
    {
        if (!Vulnerable) return false;
        Expulsar(desde);
        Decir("¡Uy, el vigilante!");
        return true;
    }

    // Muestra una frase corta encima del estudiante.
    public void Decir(string texto, float segundos = 1.6f)
    {
        if (string.IsNullOrEmpty(texto)) return;
        burbuja = texto;
        burbujaHasta = Time.time + segundos;
        claveEtiqueta = int.MinValue; // obliga a redibujar la etiqueta
    }

    // reaccion > 0 (grito): se detiene, mira a quien gritó, dice su frase y solo entonces se va.
    // Ya cuenta como expulsado desde el primer momento (puntos, HUD); solo la salida espera.
    void Expulsar(Vector3 origen, float reaccion = 0f)
    {
        StopAllCoroutines();   // p. ej. el Deslizar al hueco: ya no debe terminar en Asegurar
        CambiarEstado(EstadoEstudiante.Expulsado);
        OnExpulsado?.Invoke(this); // antes de Salir: Héctor aún puede leer Puesto y EnZonaCaliente
        if (reaccion > 0f) { StartCoroutine(SalirTrasReaccion(origen, reaccion)); return; }
        if (facultad != null) Decir(facultad.frase);
        Salir(origen, Cfg.velocidadHuida);
    }

    IEnumerator SalirTrasReaccion(Vector3 origen, float segundos)
    {
        if (agente.enabled && agente.isOnNavMesh) { agente.isStopped = true; agente.velocity = Vector3.zero; }
        Decir("¡¿Eh?!", segundos * 0.5f);
        bool dijoFrase = false;
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            Encarar(origen, 540f * Time.deltaTime);
            if (!dijoFrase && t >= segundos * 0.5f)
            {
                dijoFrase = true;
                if (facultad != null) Decir(facultad.frase);
            }
            yield return null;
        }
        Salir(origen, Cfg.velocidadHuida);
    }

    // Gira hacia un punto (en el plano). gradosMax < 0: de una vez.
    void Encarar(Vector3 punto, float gradosMax = -1f)
    {
        Vector3 hacia = punto - transform.position;
        hacia.y = 0f;
        if (hacia.sqrMagnitude < 0.01f) return;
        Quaternion objetivo = Quaternion.LookRotation(hacia);
        transform.rotation = gradosMax < 0f ? objetivo : Quaternion.RotateTowards(transform.rotation, objetivo, gradosMax);
    }

    void Desistir()
    {
        CambiarEstado(EstadoEstudiante.Desistido);
        OnDesistido?.Invoke(this);
        Vector3 desde = jugador != null ? jugador.position : transform.position + transform.forward;
        Salir(desde, agente.speed);
    }

    // Administración mojada: suelta el trato, se aleja y vuelve a buscar dónde colarse.
    void Retirarse()
    {
        Decir("¡Ya vuelvo!");
        TerminarTrato();
        if (Fila.Instancia != null) Fila.Instancia.Liberar(this);
        Puesto = -1;
        MostrarTell(false);
        PrepararAgente(transform.position);
        EntrarMerodeo();
    }

    void Salir(Vector3 lejosDe, float velocidad)
    {
        MostrarTell(false);
        TerminarTrato();
        QuitarAccesorio();
        if (colision != null) colision.enabled = false;
        if (Fila.Instancia != null) Fila.Instancia.Liberar(this);
        Puesto = -1;
        PrepararAgente(transform.position);
        if (agente.enabled) agente.speed = velocidad;
        Vector3 dir = transform.position - lejosDe;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = -transform.forward;
        IrA(transform.position + dir.normalized * 15f);
        Destroy(gameObject, Cfg.segundosParaDesaparecer);
    }

    void IrAlFinalDeLaFila()
    {
        CambiarEstado(EstadoEstudiante.Merodeo);
        int p = Fila.Instancia != null ? Fila.Instancia.ReservarFinal(this) : -1;
        if (p < 0)
        {
            tipoInocente = TipoInocente.PasaDeLargo; // la fila está llena: sigue de largo
            IrA(salida);
            return;
        }
        Puesto = p;
        IrA(Fila.Instancia.Posicion(p));
    }

    void TerminarDuda()
    {
        dudando = false;
        yaDudo = true;
        QuitarAccesorio();
        if (Puesto >= 0 && Fila.Instancia != null) IrA(Fila.Instancia.Posicion(Puesto));
    }

    // =============================== Modo cómplice (GDD 7.1) ===============================

    void HacerTrato(Estudiante complice)
    {
        Trato = complice;
        complice.Trato = this;
        // El cómplice levanta la mano y lo llama.
        complice.PonerAccesorio(new Vector3(0.42f, 1.75f, 0f), new Vector3(0.14f, 0.7f, 0.14f), ColorMano);
        complice.Decir("¡Acá, parce!");
    }

    // El trato termina sin castigo para nadie (el colado entró, se fue o lo sacaron).
    void TerminarTrato()
    {
        if (Trato == null) return;
        var otro = Trato;
        Trato = null;
        if (otro != null)
        {
            otro.Trato = null;
            if (otro.EsInocente) otro.QuitarAccesorio();
        }
        if (EsInocente) QuitarAccesorio();
    }

    // Lo expusieron (al cómplice o al colado): el colado desiste.
    void RomperTrato()
    {
        var colado = EsInocente ? Trato : this;
        var complice = EsInocente ? this : Trato;
        if (complice != null) complice.Decir("¡Yo no lo conozco!");
        if (colado == null) return;
        colado.TerminarTrato();
        OnTratoRoto?.Invoke(colado);
        if (colado.Vulnerable) colado.Desistir();
    }

    // =============================== Utilidades ===============================

    IEnumerator RutinaBano(Vector3 bano, float segundos)
    {
        puestoPropio = Puesto;
        tipoInocente = TipoInocente.VuelveDelBano;
        entrando = false;
        Fila.Instancia.SalirTemporal(this, puestoPropio);
        Puesto = -1;
        CambiarEstado(EstadoEstudiante.Merodeo);
        PrepararAgente(transform.position);
        agente.speed = Cfg.velocidadInocente;
        IrA(bano);
        yield return null;
        float t = 0f;
        while (!Llego() && t < 20f)
        {
            t += Time.deltaTime;
            yield return null;
        }
        yield return new WaitForSeconds(segundos);
        if (Fila.Instancia == null) yield break;
        int p = Fila.Instancia.Regresar(this, puestoPropio); // su puesto, o el final si un colado se lo quitó
        puestoPropio = -1;
        if (p < 0) { Destroy(gameObject); yield break; }
        Puesto = p;
        IrA(Fila.Instancia.Posicion(p));
    }

    IEnumerator Deslizar(Vector3 destino, float segundos, bool asegurarAlFinal)
    {
        if (agente.enabled) agente.enabled = false;
        Vector3 desde = transform.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.01f, segundos))
        {
            transform.position = Vector3.Lerp(desde, destino, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        transform.position = destino;
        if (asegurarAlFinal) Asegurar();
    }

    void CambiarEstado(EstadoEstudiante nuevo)
    {
        Estado = nuevo;
        reloj = 0f;
        ActualizarAnillo();
        OnCambioEstado?.Invoke(this, nuevo);
    }

    void PrepararAgente(Vector3 cerca)
    {
        if (obstaculo != null) obstaculo.enabled = false;
        Vector3 pos = cerca;
        if (NavMesh.SamplePosition(cerca, out NavMeshHit hit, 4f, NavMesh.AllAreas)) pos = hit.position;
        transform.position = pos;
        agente.enabled = true;
        if (!agente.isOnNavMesh)
        {
            // El NavMesh pudo quedar descargado (Play sin recargar escena): se registra otra vez.
            agente.enabled = false;
            AsegurarNavMesh.Reparar();
            if (NavMesh.SamplePosition(cerca, out hit, 4f, NavMesh.AllAreas)) pos = hit.position;
            transform.position = pos;
            agente.enabled = true;
        }
        if (agente.isOnNavMesh) agente.Warp(pos);
        else Debug.LogWarning($"[Saldaña] '{name}' quedó fuera del NavMesh en {pos}. ¿Horneaste el NavMesh? (objeto NavMesh → NavMeshSurface → Bake)", this);
    }

    void IrA(Vector3 destino)
    {
        if (!agente.enabled || !agente.isOnNavMesh) return;
        if (NavMesh.SamplePosition(destino, out NavMeshHit hit, 4f, NavMesh.AllAreas)) destino = hit.position;
        agente.isStopped = false;
        agente.SetDestination(destino);
    }

    bool Llego() =>
        agente.enabled && agente.isOnNavMesh && !agente.pathPending &&
        agente.remainingDistance <= agente.stoppingDistance + 0.3f;

    void Mirar(Vector3 punto)
    {
        Vector3 d = punto - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 10f * Time.deltaTime);
    }

    bool JugadorCerca(float radio)
    {
        if (radio <= 0f) return false;
        if (jugador == null)
        {
            var cc = FindAnyObjectByType<CharacterController>();
            if (cc == null) return false;
            jugador = cc.transform;
        }
        return DistanciaPlana(jugador.position, transform.position) < radio;
    }

    static float DistanciaPlana(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    void CrearTell()
    {
        if (tell != null) Destroy(tell);
        tell = null;
        if (facultad == null || facultad.tellPrefab == null) return;
        tell = Instantiate(facultad.tellPrefab, puntoTell != null ? puntoTell : transform, false);
        tell.SetActive(false);
        if (piel != null) AjustarTellAlModelo();
    }

    // Los tells se hicieron para la cápsula (gruesa). Sobre un modelo 3D, la "camiseta" y la "bata"
    // eran barriles que lo envolvían: se quitan (Deportes ya viste ropa deportiva) y lo demás
    // (cruz, número, balón, celular, maqueta) se acerca al cuerpo.
    // Modelos 3D de los tells sobre un estudiante con modelo: nombre de la pieza → (modelo, centro
    // respecto al PuntoTell, alto en metros, giro). Las piezas sin modelo se acercan al cuerpo.
    static readonly System.Collections.Generic.Dictionary<string, (string modelo, Vector3 centro, float alto, Vector3 giro)> ModelosTell = new()
    {
        { "Audifonos", ("Audifonos", new Vector3(0f, 0.36f, 0f), 0.2f, Vector3.zero) },
        { "Celular", ("Celular", new Vector3(0.1f, -0.05f, 0.26f), 0.15f, new Vector3(-135f, 0f, 0f)) },
        { "Maqueta", ("Maqueta", new Vector3(0f, -0.22f, 0.33f), 0.3f, Vector3.zero) },
        { "Balon", ("Balon", new Vector3(-0.27f, -0.42f, 0.06f), 0.23f, Vector3.zero) },
        { "Numero", ("Numero", new Vector3(0f, 0.02f, -0.16f), 0.2f, new Vector3(0f, 180f, 0f)) },
        { "Cruz horizontal", ("Cruz", new Vector3(0f, 0f, 0.16f), 0.14f, Vector3.zero) },
        { "Cruz espalda h", ("Cruz", new Vector3(0f, 0f, -0.16f), 0.14f, new Vector3(0f, 180f, 0f)) },
    };

    void AjustarTellAlModelo()
    {
        if (tell == null || tell.transform.Find("Modelos (piel)") != null) return;
        new GameObject("Modelos (piel)").transform.SetParent(tell.transform, false);
        foreach (Transform t in tell.GetComponentsInChildren<Transform>(true))
        {
            if (t == tell.transform || t.name == "Modelos (piel)" || t.parent != tell.transform) continue;
            if (t.name == "Cruz vertical" || t.name == "Cruz espalda v") { t.gameObject.SetActive(false); continue; }
            if (ModelosTell.TryGetValue(t.name, out var m))
            {
                var go = DecoracionPlazoleta.ModeloCentrado(m.modelo, m.alto, m.giro);
                if (go != null)
                {
                    go.name = t.name + " (modelo)";
                    go.transform.SetParent(tell.transform, false);
                    go.transform.localPosition += m.centro;
                    t.gameObject.SetActive(false);
                    continue;
                }
            }
            if (t.name == "Camiseta" || t.name == "Bata") { t.gameObject.SetActive(false); continue; }
            Vector3 p = t.localPosition;
            if (Mathf.Abs(p.z) > 0.3f) p.z *= 0.55f;
            if (Mathf.Abs(p.x) > 0.3f) p.x *= 0.75f;
            t.localPosition = p;
        }
    }

    void MostrarTell(bool ver)
    {
        if (tell != null) tell.SetActive(ver);
    }

    // Pieza extra sobre el cuerpo: la mano levantada del cómplice o el reloj del primíparo.
    void PonerAccesorio(Vector3 posLocal, Vector3 escala, Color color)
    {
        QuitarAccesorio();
        // Con modelo 3D, el reloj del primíparo es un reloj de pulsera en la muñeca derecha.
        if (piel != null && color == ColorReloj)
        {
            accesorio = DecoracionPlazoleta.ModeloCentrado("Reloj", 0.1f, new Vector3(0f, 90f, 0f));
            if (accesorio != null)
            {
                accesorio.name = "Accesorio (reloj)";
                accesorio.transform.SetParent(transform, false);
                accesorio.transform.localPosition += new Vector3(0.23f, 0.9f, 0.03f);
                return;
            }
        }
        accesorio = GameObject.CreatePrimitive(PrimitiveType.Cube);
        accesorio.name = "Accesorio";
        Destroy(accesorio.GetComponent<Collider>());
        accesorio.layer = gameObject.layer;
        accesorio.transform.SetParent(transform, false);
        accesorio.transform.localPosition = posLocal;
        accesorio.transform.localScale = escala;
        var r = accesorio.GetComponent<Renderer>();
        if (cuerpo != null) r.sharedMaterial = cuerpo.sharedMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var b = new MaterialPropertyBlock();
        b.SetColor(IdBaseColor, color);
        b.SetColor(IdColor, color);
        r.SetPropertyBlock(b);
    }

    void QuitarAccesorio()
    {
        if (accesorio != null) Destroy(accesorio);
        accesorio = null;
    }

    // Lo llama PielEstudiante cuando a este estudiante le toca un modelo 3D: la cápsula deja de
    // dibujarse y los avisos de color (evidencia, frenado, golpe) se aplican sobre el modelo.
    public void UsarPiel(Renderer[] renderers)
    {
        piel = renderers;
        foreach (string n in new[] { "Cuerpo", "Frente" })
        {
            var t = transform.Find(n);
            if (t != null && t.TryGetComponent(out Renderer r)) r.enabled = false;
        }
        colorPintado = new Color(-1f, -1f, -1f, -1f);
        AjustarTellAlModelo();
    }

    void Pintar()
    {
        if (cuerpo == null && piel == null) return;
        // Con modelo 3D la base es blanco (se ve su textura tal cual); con cápsula, su color apagado
        // (un poco más clara: la fila está bajo el techo, a la sombra).
        Color c = piel != null ? new Color(1.15f, 1.15f, 1.15f) : colorCuerpo;
        if (TieneEvidencia) c = Color.Lerp(c, Color.magenta, 0.35f);
        if (Time.time < frenadoHasta) c = Color.Lerp(c, Color.cyan, 0.6f);
        if (destello > 0f) c = piel != null ? new Color(2.5f, 2.5f, 2.5f) : Color.white;
        if (c == colorPintado) return;
        colorPintado = c;
        if (piel != null)
        {
            foreach (var r in piel) PintarRenderer(r, c);
            return;
        }
        PintarRenderer(cuerpo, c);
    }

    void PintarRenderer(Renderer r, Color c)
    {
        if (r == null) return;
        r.GetPropertyBlock(bloque);
        bloque.SetColor(IdBaseColor, c);
        bloque.SetColor(IdColor, c);
        r.SetPropertyBlock(bloque);
    }

    // Anillo en el piso (GDD 12.3): amarillo = Aproximación, rojo = Intento.
    void ActualizarAnillo()
    {
        if (anillo == null) return;
        bool ver = !EsInocente && (Estado == EstadoEstudiante.Aproximacion || Estado == EstadoEstudiante.Intento);
        anillo.enabled = ver;
        if (!ver) return;
        Color c = Estado == EstadoEstudiante.Intento ? new Color(1f, 0.2f, 0.15f) : new Color(1f, 0.85f, 0.1f);
        anillo.GetPropertyBlock(bloque);
        bloque.SetColor(IdBaseColor, c);
        bloque.SetColor(IdColor, c);
        anillo.SetPropertyBlock(bloque);
    }

    void ActualizarEtiqueta()
    {
        if (etiqueta == null) return;
        bool hablando = Time.time < burbujaHasta;
        bool ver = Cfg.mostrarEtiqueta || hablando;
        if (etiqueta.gameObject.activeSelf != ver) etiqueta.gameObject.SetActive(ver);
        if (!ver) return;
        if (hablando)
        {
            if (claveEtiqueta != int.MaxValue) { claveEtiqueta = int.MaxValue; etiqueta.text = burbuja; }
        }
        else
        {
            int clave = ((int)Estado * 1000 + Mathf.RoundToInt(Verguenza)) * 8 + (int)tipoInocente;
            if (clave != claveEtiqueta)
            {
                claveEtiqueta = clave;
                etiqueta.text = EsInocente
                    ? $"Inocente\n{tipoInocente}"
                    : $"{(facultad != null ? facultad.nombre : "Colado")}\n{Estado}  V {Verguenza:0}";
            }
        }
        var cam = Camera.main;
        if (cam != null) etiqueta.transform.rotation = cam.transform.rotation;
    }
}
