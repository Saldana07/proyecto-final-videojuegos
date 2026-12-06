using UnityEngine;

// Sonido ambiente de la plazoleta (GDD 12.4): murmullo de gente, pasos y algún pájaro, en loop.
// Sube a medida que avanza la partida (la Estampida suena más llena que la Calma), baja en la
// pausa y se apaga despacio al sonar el timbre. En 2D, como el resto del audio.
[RequireComponent(typeof(AudioSource))]
public class AmbientePartida : MonoBehaviour
{
    public PartidaManager partida;
    public AudioClip ambiente;

    [Range(0f, 1f)] public float volumenInicio = 0.18f;   // pantalla de inicio y Calma
    [Range(0f, 1f)] public float volumenFinal = 0.4f;     // Estampida
    [Range(0f, 1f)] public float factorPausa = 0.4f;
    [Tooltip("Segundos para pasar de un volumen a otro.")]
    public float suavizado = 1.2f;

    AudioSource fuente;

    void Awake()
    {
        if (partida == null) partida = FindAnyObjectByType<PartidaManager>();
        fuente = GetComponent<AudioSource>();
        fuente.clip = ambiente;
        fuente.loop = true;
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        fuente.volume = 0f;
    }

    void Start()
    {
        if (ambiente == null) return;
        // Cada partida empieza en otro punto del loop para que no suene siempre igual.
        fuente.time = Random.Range(0f, ambiente.length * 0.9f);
        fuente.Play();
    }

    void Update()
    {
        if (fuente == null || ambiente == null) return;
        float objetivo = Objetivo();
        // Tiempo real: en la intro y la pausa el juego tiene timeScale 0.
        fuente.volume = Mathf.MoveTowards(fuente.volume, objetivo, Time.unscaledDeltaTime / Mathf.Max(0.05f, suavizado));
    }

    float Objetivo()
    {
        if (partida == null) return volumenInicio;
        float jugando = Mathf.Lerp(volumenInicio, volumenFinal, partida.Progreso);
        switch (partida.Estado)
        {
            case EstadoPartida.Intro: return volumenInicio;
            case EstadoPartida.Pausa: return jugando * factorPausa;
            case EstadoPartida.Terminada: return volumenInicio * 0.5f;
            default: return jugando;
        }
    }
}
