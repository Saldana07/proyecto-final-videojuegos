using UnityEngine;
using UnityEngine.SceneManagement;

// Música de la partida (Héctor): "Scheming Weasel (faster version)" de Kevin MacLeod (CC BY 4.0),
// recortada como un loop exacto de 68,6 s en Resources/Audio/MusicaPartida.
// La tensión sube con el reloj, hacia el timbre de las 12:00:
//  · Intro y preparación: lenta (pitch 0,9), apagada (filtro de graves) y baja.
//  · Jugando: el filtro se abre en el primer tercio y la música se acelera de a poco; en el
//    último cuarto acelera más (hasta 15 % más rápida). Si ya vas tarde para el parcial, un poco más.
//  · Últimos 30 s: tic-tac de reloj (generado aquí, sin archivo) que se apura en los últimos 10.
//  · Pausa: se oye apagada y más baja. Timbre o derrota: se frena como un casete y se apaga.
// Se agrega sola en la escena que tenga PartidaManager. Todo en tiempo real: la intro y la pausa
// usan timeScale 0.
[RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
public class MusicaPartida : MonoBehaviour
{
    public PartidaManager partida;
    public AudioClip musica;

    [Header("Volumen")]
    [Range(0f, 1f)] public float volumenIntro = 0.22f;
    [Range(0f, 1f)] public float volumenInicio = 0.32f;
    [Range(0f, 1f)] public float volumenFinal = 0.45f;
    [Range(0f, 1f)] public float factorPausa = 0.5f;

    [Header("Velocidad (pitch: más alto = más rápida y más aguda)")]
    public float pitchIntro = 0.9f;
    public float pitchInicio = 0.92f;
    [Tooltip("Velocidad al sonar el timbre.")]
    public float pitchFinal = 1.15f;
    [Tooltip("Desde qué parte de la partida (0–1) se acelera más fuerte.")]
    [Range(0f, 1f)] public float inicioApuro = 0.75f;
    [Tooltip("Extra si ya vas tarde para el parcial.")]
    public float pitchExtraTarde = 0.03f;

    [Header("Tic-tac final")]
    public float segundosTicTac = 30f;
    [Range(0f, 1f)] public float volumenTicTac = 0.35f;

    AudioSource fuente, reloj;
    AudioLowPassFilter filtro;
    AudioClip tic;
    bool vaTarde, terminada;
    float proximoTic;
    int nTic;

    // ------------------------------------------------------------ instalación
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    // El proyecto entra a Play sin recargar la escena: ahí no llega sceneLoaded.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AlEntrar() => AlCargarEscena(default, LoadSceneMode.Single);

    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (FindAnyObjectByType<MusicaPartida>() != null) return;
        var p = FindAnyObjectByType<PartidaManager>();
        if (p == null) return;
        var go = new GameObject("Música");
        go.AddComponent<MusicaPartida>().partida = p;
    }

    // ------------------------------------------------------------ ciclo de vida
    void Awake()
    {
        if (partida == null) partida = FindAnyObjectByType<PartidaManager>();
        if (musica == null) musica = Resources.Load<AudioClip>("Audio/MusicaPartida");

        fuente = GetComponent<AudioSource>();
        fuente.clip = musica;
        fuente.loop = true;
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        fuente.volume = 0f;
        fuente.pitch = pitchIntro;
        fuente.priority = 0;

        filtro = GetComponent<AudioLowPassFilter>();
        filtro.cutoffFrequency = 2500f;
        filtro.lowpassResonanceQ = 1f;

        reloj = gameObject.AddComponent<AudioSource>();
        reloj.playOnAwake = false;
        reloj.spatialBlend = 0f;
        reloj.bypassEffects = true;   // el filtro es solo para la música
        tic = CrearTic();
    }

    void OnEnable()
    {
        if (partida == null) return;
        partida.Evento += AlEvento;
        partida.EstadoCambiado += AlEstado;
    }

    void OnDisable()
    {
        if (partida == null) return;
        partida.Evento -= AlEvento;
        partida.EstadoCambiado -= AlEstado;
    }

    void Start()
    {
        if (musica != null) fuente.Play();
    }

    void AlEvento(EventoPartida tipo, Estudiante e, string texto)
    {
        if (tipo == EventoPartida.VasTarde) vaTarde = true;
    }

    void AlEstado(EstadoPartida estado)
    {
        if (estado == EstadoPartida.Terminada) terminada = true;
    }

    void Update()
    {
        if (fuente == null || musica == null) return;
        float dt = Time.unscaledDeltaTime;

        if (terminada)
        {
            // Se frena como un casete y se apaga.
            fuente.pitch = Mathf.MoveTowards(fuente.pitch, 0.45f, dt * 0.7f);
            fuente.volume = Mathf.MoveTowards(fuente.volume, 0f, dt / 1.4f);
            if (fuente.volume <= 0f && fuente.isPlaying) fuente.Stop();
            return;
        }

        float volumen, pitch, corte;
        var estado = partida != null ? partida.Estado : EstadoPartida.Intro;
        if (estado == EstadoPartida.Intro || partida == null)
        {
            volumen = volumenIntro;
            pitch = pitchIntro;
            corte = 2500f;
        }
        else
        {
            float p = partida.Progreso;
            // Sube parejo toda la partida y se apura en el último cuarto.
            float parejo = Mathf.Lerp(pitchInicio, Mathf.Lerp(pitchInicio, pitchFinal, 0.5f), p);
            float apuro = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inicioApuro, 1f, p));
            pitch = Mathf.Lerp(parejo, pitchFinal, apuro) + (vaTarde ? pitchExtraTarde : 0f);
            volumen = Mathf.Lerp(volumenInicio, volumenFinal, p);
            corte = Mathf.Lerp(3000f, 22000f, Mathf.SmoothStep(0f, 1f, p / 0.35f));
            if (estado == EstadoPartida.Pausa)
            {
                volumen *= factorPausa;
                corte = 800f;
            }
            else TicTac();
        }

        fuente.volume = Mathf.MoveTowards(fuente.volume, volumen, dt / 1.2f);
        fuente.pitch = Mathf.MoveTowards(fuente.pitch, pitch, dt * 0.15f);
        // El corte se mueve en escala logarítmica para que se abra parejo al oído.
        float logActual = Mathf.Log(filtro.cutoffFrequency), logObjetivo = Mathf.Log(corte);
        filtro.cutoffFrequency = Mathf.Exp(Mathf.MoveTowards(logActual, logObjetivo, dt * 2.5f));
    }

    // Tic-tac en los últimos segundos: cada 0,5 s, y cada 0,25 s en los últimos 10.
    void TicTac()
    {
        if (partida.Estado != EstadoPartida.Jugando || tic == null) return;
        float quedan = partida.Cfg.duracion - partida.Segundos;
        if (quedan > segundosTicTac || quedan <= 0f) { proximoTic = 0f; return; }
        if (Time.unscaledTime < proximoTic) return;
        proximoTic = Time.unscaledTime + (quedan <= 10f ? 0.25f : 0.5f);
        reloj.pitch = (nTic++ % 2 == 0) ? 1f : 0.78f;   // tic y tac
        float fuerza = Mathf.Lerp(0.6f, 1f, 1f - quedan / segundosTicTac);
        reloj.PlayOneShot(tic, volumenTicTac * fuerza);
    }

    // Golpecito de reloj: un clic corto y seco (seno agudo con caída rápida y algo de ruido).
    static AudioClip CrearTic()
    {
        const int frecuencia = 44100;
        int n = (int)(frecuencia * 0.06f);
        var datos = new float[n];
        var azar = new System.Random(7);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)frecuencia;
            float caida = Mathf.Exp(-t * 90f);
            float tono = Mathf.Sin(2f * Mathf.PI * 2100f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 3400f * t) * 0.3f;
            float ruido = ((float)azar.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 400f);
            datos[i] = (tono * caida * 0.8f + ruido * 0.35f) * 0.9f;
        }
        var clip = AudioClip.Create("TicTac", n, 1, frecuencia, false);
        clip.SetData(datos, 0);
        return clip;
    }
}
