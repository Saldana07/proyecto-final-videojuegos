using System.Collections.Generic;
using UnityEngine;

// Una fase de la partida (GDD 5).
[System.Serializable]
public class FaseSpawn
{
    public string nombre = "Fase";
    [Tooltip("Segundo de partida en que empieza (0–240).")]
    public float desde;
    public float hasta = 240f;
    [Tooltip("Segundos entre llegadas.")]
    public float intervalo = 10f;
    [Tooltip("Cuántos llegan juntos en cada llegada (mín, máx).")]
    public int grupoMin = 1;
    public int grupoMax = 1;
    [Tooltip("Oleada que llega de golpe al empezar la fase.")]
    public int oleadaAlEmpezar;
    [Tooltip("Cuántas facultades de la lista pueden aparecer en esta fase.")]
    public int facultadesActivas = 1;
    [Tooltip("Multiplica la Aproximación y el Intento. Estampida: 0,7 (ventanas 30 % más cortas).")]
    public float multiplicadorVentana = 1f;

    public FaseSpawn() { }

    public FaseSpawn(string nombre, float desde, float hasta, float intervalo, int grupoMin, int grupoMax,
                     int oleadaAlEmpezar, int facultadesActivas, float multiplicadorVentana)
    {
        this.nombre = nombre;
        this.desde = desde;
        this.hasta = hasta;
        this.intervalo = intervalo;
        this.grupoMin = grupoMin;
        this.grupoMax = grupoMax;
        this.oleadaAlEmpezar = oleadaAlEmpezar;
        this.facultadesActivas = facultadesActivas;
        this.multiplicadorVentana = multiplicadorVentana;
    }
}

// Hace llegar estudiantes por fases (GDD 5). Dueño: Saldaña.
// Usa su propio reloj; Héctor puede conectar el del GameManager con:
//   SpawnerEstudiantes.RelojExterno = () => segundosDePartida;
public class SpawnerEstudiantes : MonoBehaviour
{
    public static System.Func<float> RelojExterno;
    // Héctor: multiplica los segundos entre llegadas (el Escándalo los acorta). null = 1.
    public static System.Func<float> MultiplicadorIntervalo;
    public static event System.Action<FaseSpawn> OnCambioFase;

    public Estudiante prefab;
    public ConfigEstudiantes config;
    [Tooltip("En orden de aparición: las primeras se usan en las fases con menos facultades.")]
    public FacultadData[] facultades;
    public Transform[] puntosAparicion;
    [Tooltip("GDD 4.3: entre 30 % y 50 % de los que llegan son inocentes.")]
    [Range(0f, 1f)] public float proporcionInocentes = 0.4f;
    public float duracionPartida = 240f;
    [Tooltip("Segundos hasta el primer colado (para no esperar 12 s al probar).")]
    public float primeraLlegada = 3f;
    [Tooltip("-1 = usar el día de la semana (Semana.Dia). 1–3 = forzar un día para probar (1 = lunes, 2 = miércoles, 3 = viernes).")]
    public int diaPrueba = -1;
    [Tooltip("Probabilidad de que un colado sea de la facultad nueva del día (GDD 11: una novedad por día).")]
    [Range(0f, 1f)] public float probabilidadNovedad = 0.4f;
    [Tooltip("GDD 4.3: el primíparo confundido imita sin querer los tells. Parte de los inocentes desde este día.")]
    public int diaPrimiparos = 2;
    [Range(0f, 1f)] public float probabilidadPrimiparo = 0.3f;
    public List<FaseSpawn> fases = FasesGDD();

    public FaseSpawn FaseActual { get; private set; }
    public float Tiempo => RelojExterno != null ? RelojExterno() : Time.time - inicio;
    public int Aparecidos { get; private set; }

    float inicio;
    float proxima;
    int turnoCalma;   // en la Calma, las novedades del día llegan por turnos

    // Tabla de la sección 5 del GDD.
    public static List<FaseSpawn> FasesGDD() => new List<FaseSpawn>
    {
        new FaseSpawn("Calma",            0f,   80f, 12f, 1, 1, 0, 1, 1f),
        new FaseSpawn("Salida de clases", 80f, 120f, 40f, 1, 1, 5, 2, 1f),
        new FaseSpawn("Media mañana",     120f, 180f, 7f, 1, 1, 0, 2, 1f),
        new FaseSpawn("Hora pico",        180f, 230f, 4f, 1, 2, 6, 2, 1f),
        new FaseSpawn("Estampida",        230f, 240f, 3f, 1, 2, 0, 2, 0.7f),
    };

    void Reset() => fases = FasesGDD();

    // Con "Enter Play Mode Options" el reloj de la partida anterior quedaría conectado.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstaticos()
    {
        RelojExterno = null;
        MultiplicadorIntervalo = null;
        OnCambioFase = null;
    }

    void Start()
    {
        inicio = Time.time;
        proxima = primeraLlegada;
    }

    void Update()
    {
        if (prefab == null || puntosAparicion == null || puntosAparicion.Length == 0) return;
        float t = Tiempo;
        if (t >= duracionPartida) return;
        var fase = FaseEn(t);
        if (fase == null) return;

        if (fase != FaseActual)
        {
            bool primera = FaseActual == null;
            FaseActual = fase;
            OnCambioFase?.Invoke(fase);
            if (fase.oleadaAlEmpezar > 0) LlegarGrupo(fase, fase.oleadaAlEmpezar);
            if (!primera) proxima = t + Intervalo(fase);
        }
        if (t >= proxima)
        {
            LlegarGrupo(fase, Random.Range(fase.grupoMin, fase.grupoMax + 1));
            proxima = t + Intervalo(fase);
        }
    }

    float Intervalo(FaseSpawn fase) =>
        fase.intervalo * Random.Range(0.8f, 1.2f) * (MultiplicadorIntervalo != null ? Mathf.Clamp(MultiplicadorIntervalo(), 0.2f, 2f) : 1f);

    FaseSpawn FaseEn(float t)
    {
        foreach (var f in fases)
            if (t >= f.desde && t < f.hasta) return f;
        return null;
    }

    void LlegarGrupo(FaseSpawn fase, int cuantos)
    {
        int a = Random.Range(0, puntosAparicion.Length);
        int b = puntosAparicion.Length > 1 ? (a + Random.Range(1, puntosAparicion.Length)) % puntosAparicion.Length : a;
        Vector3 desde = puntosAparicion[a].position;
        Vector3 salida = puntosAparicion[b].position;
        for (int k = 0; k < cuantos; k++)
        {
            Vector2 r = Random.insideUnitCircle * 1.5f;
            Aparecer(fase, desde + new Vector3(r.x, 0f, r.y), salida);
        }
    }

    void Aparecer(FaseSpawn fase, Vector3 punto, Vector3 salida)
    {
        bool inocente = facultades == null || facultades.Length == 0 || Random.value < proporcionInocentes;
        if (inocente)
        {
            Crear(fase, punto).Llegar(punto, null, ElegirInocente(), salida);
            return;
        }
        var fac = ElegirFacultad(fase);
        int n = Mathf.Max(1, fac != null ? fac.tamanoGrupo : 1);
        var grupo = n > 1 ? new GrupoColado() : null;   // Deportes: llegan juntos
        for (int k = 0; k < n; k++)
        {
            Vector2 r = k == 0 ? Vector2.zero : Random.insideUnitCircle * 1.2f;
            Vector3 donde = punto + new Vector3(r.x, 0f, r.y);
            var e = Crear(fase, donde);
            e.UnirAGrupo(grupo);
            e.Llegar(donde, fac, TipoInocente.Ninguno, salida);
        }
    }

    Estudiante Crear(FaseSpawn fase, Vector3 punto)
    {
        var e = Instantiate(prefab, punto, Quaternion.identity, transform);
        Aparecidos++;
        e.name = $"Estudiante {Aparecidos}";
        e.config = config;
        e.MultiplicadorVentana = fase.multiplicadorVentana;
        return e;
    }

    TipoInocente ElegirInocente()
    {
        if (DiaActual >= diaPrimiparos && Random.value < probabilidadPrimiparo) return TipoInocente.Primiparo;
        return Random.value < 0.5f ? TipoInocente.Legal : TipoInocente.PasaDeLargo;
    }

    // Día de la campaña que se está jugando (1 = lunes ... 5 = viernes).
    public int DiaActual => diaPrueba > 0 ? Mathf.Clamp(diaPrueba, 1, Semana.Dias) : Semana.Dia + 1;

    static readonly List<FacultadData> disponibles = new List<FacultadData>();
    static readonly List<FacultadData> novedades = new List<FacultadData>();

    // Cada día llegan las facultades que ya aparecieron (diaAparicion <= hoy), y la nueva del día
    // sale más seguido. En las fases de una sola facultad (Calma) solo llegan las nuevas: es el
    // tutorial implícito del día (GDD 5 y 11). Si hay varias nuevas (el lunes: Sistemas y Artes)
    // llegan por turnos, empezando por la que saca el agua (la primera herramienta), para que el
    // primer colado del juego no sea uno al que el globo no le hace nada.
    FacultadData ElegirFacultad(FaseSpawn fase)
    {
        int hoy = DiaActual;
        disponibles.Clear();
        novedades.Clear();
        foreach (var f in facultades)
        {
            if (f == null || f.diaAparicion > hoy) continue;
            disponibles.Add(f);
            if (f.diaAparicion == hoy) novedades.Add(f);
        }
        if (disponibles.Count == 0) return facultades[0];
        if (novedades.Count > 0 && fase.facultadesActivas <= 1)
        {
            novedades.Sort((a, b) => (a.counter == TipoHerramienta.Agua ? 0 : 1).CompareTo(b.counter == TipoHerramienta.Agua ? 0 : 1));
            return novedades[turnoCalma++ % novedades.Count];
        }
        if (novedades.Count > 0 && Random.value < probabilidadNovedad) return novedades[Random.Range(0, novedades.Count)];
        return disponibles[Random.Range(0, disponibles.Count)];
    }

    void OnDrawGizmos()
    {
        if (puntosAparicion == null) return;
        Gizmos.color = Color.cyan;
        foreach (var p in puntosAparicion)
            if (p != null) Gizmos.DrawWireSphere(p.position + Vector3.up * 0.5f, 1.5f);
    }
}
