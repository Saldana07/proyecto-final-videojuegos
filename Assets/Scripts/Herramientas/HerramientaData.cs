using UnityEngine;

// Todos los números de una herramienta (GDD secciones 8 y 15.1).
// Se ajustan entre playtests desde el Inspector sin recompilar.
[CreateAssetMenu(menuName = "No te me colés/Herramienta", fileName = "Herramienta")]
public class HerramientaData : ScriptableObject
{
    public TipoHerramienta tipo;
    public string nombre = "Herramienta";
    [Tooltip("Para el HUD de Héctor.")]
    public Sprite icono;
    public Color color = Color.white;
    [Tooltip("Día en que se desbloquea (0 = lunes, 1 = miércoles, 2 = viernes). 9 = fuera del juego (recortada).")]
    [Range(0, 9)] public int diaDesbloqueo = 0;

    [Header("Alcance")]
    [Tooltip("Metros. Globos de agua: hasta dónde se lanzan (6). Grito: 5.")]
    public float alcance = 3f;
    [Tooltip("Apertura TOTAL del cono en grados (solo megáfono: 45).")]
    [Range(0f, 360f)] public float aperturaCono = 45f;
    [Tooltip("Agua: radio de la salpicadura del globo. Cámara: grosor del rayo.")]
    public float radioRayo = 0.35f;
    [Tooltip("Capas que puede alcanzar. Si queda en Nothing se usa la capa Estudiante.")]
    public LayerMask capaObjetivos;

    [Header("Recarga y munición")]
    [Tooltip("Segundos entre usos. Megáfono: 10.")]
    public float recarga = 0.5f;
    [Tooltip("Cargas máximas. 0 = munición infinita. Agua: 6.")]
    public int municionMax = 0;
    [Tooltip("Segundos que dura lo que deja la herramienta. Conos: 15.")]
    public float duracionEfecto = 0f;
    [Tooltip("Segundos parado en el bebedero por cada carga. 0 = no se rellena ahí.")]
    public float segundosPorRelleno = 0f;

    [Header("Efecto sobre el estudiante")]
    [Tooltip("Vergüenza que suma (0–100). Megáfono: 60.")]
    public float verguenza = 0f;
    [Tooltip("Segundos que frena a quien no es débil. Agua: 1, silbato: 2.")]
    public float frenarSegundos = 0f;
    [Tooltip("No castiga: alcanzar a un inocente o a un Asegurado no resta Paciencia (silbato, cámara).")]
    public bool sinCastigo = false;
    [Tooltip("Rompe tratos de cómplice (silbato).")]
    public bool rompeTratos = false;
    [Tooltip("Marca al colado con Evidencia: anula el argumento de Derecho (cámara).")]
    public bool marcaEvidencia = false;
    [Tooltip("Fracción de velocidad que pierde el marcado con Evidencia. Cámara: 0,5.")]
    [Range(0f, 0.9f)] public float ralentizar = 0f;

    [Header("Feedback")]
    public AudioClip sonidoUso;
    public AudioClip sonidoVacio;
    public AudioClip sonidoRelleno;
    [Tooltip("Suena cuando lo lanzado llega a su objetivo (splash del globo de agua).")]
    public AudioClip sonidoImpacto;
    [Range(0f, 1f)] public float volumen = 1f;
    [Tooltip("Material del efecto provisional (línea del chorro / cono).")]
    public Material materialEfecto;
    [Tooltip("Opcional: prefab de partículas que se crea al usarla.")]
    public GameObject efectoPrefab;

    [Header("Mejoras (tienda entre días, GDD 8)")]
    [Tooltip("Dos por herramienta. Se compran con Dignidad y suman a los números de arriba.")]
    public MejoraHerramienta[] mejoras = new MejoraHerramienta[0];

    public int MascaraObjetivos => capaObjetivos.value != 0 ? capaObjetivos.value : Capas.MascaraEstudiante;
}

// Lo que suma una mejora comprada. Los campos en 0 no cambian nada.
[System.Serializable]
public class MejoraHerramienta
{
    public string nombre = "Mejora";
    [TextArea] public string descripcion = "";
    public int costo = 40;
    public float alcance;      // + metros
    public float apertura;     // + grados del cono
    public float recarga;      // + segundos (negativo = recarga más rápido)
    public int municion;       // + cargas
    public float frenar;       // + segundos de freno / aturdimiento
    public float duracion;     // + segundos de lo que deja (conos)
}
