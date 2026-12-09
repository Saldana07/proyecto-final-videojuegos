using UnityEngine;

// Números de balance de la partida (GDD 5, 6 y 10). Dueño: Héctor.
// Como todo el balance del equipo, vive en un ScriptableObject y no dentro del código.
[CreateAssetMenu(menuName = "No te me colés/Config partida", fileName = "PartidaConfig")]
public class PartidaConfig : ScriptableObject
{
    [Header("Tiempo (GDD 5)")]
    [Tooltip("Segundos reales que dura la partida: 240 s = de 10:00 a 12:00.")]
    public float duracion = 240f;
    [Tooltip("Hora de juego al empezar, en minutos desde la medianoche (10:00 = 600).")]
    public int minutoInicio = 600;
    [Tooltip("Hora de juego al sonar el timbre (12:00 = 720).")]
    public int minutoFin = 720;

    [Header("Paciencia de la fila (GDD 6)")]
    public float pacienciaInicial = 100f;
    [Tooltip("Lo que cuesta atacar a un inocente.")]
    public float penalFalsoPositivo = 15f;
    [Tooltip("Lo que cuesta usar una herramienta sobre alguien que ya está Asegurado.")]
    public float penalSobreAsegurado = 5f;
    [Tooltip("Lo que se recupera al expulsar a un colado que iba a la zona caliente.")]
    public float bonoExpulsadoZonaCaliente = 2f;

    [Header("Escándalo (GDD 9)")]
    [Tooltip("Sube cada vez que un colado se asegura en la zona caliente.")]
    public float escandaloPorInfiltrado = 10f;

    [Header("Dignidad (GDD 6)")]
    public int dignidadExpulsado = 10;
    public int dignidadDesistido = 5;

    [Header("Aliados (GDD 9) · Q abre el menú")]
    [Tooltip("Dignidad que cuesta cada aliado.")]
    public int costoSapo = 30;
    public int costoVendedor = 20;
    public int costoChismoso = 25;
    public int costoVigilante = 80;
    [Tooltip("Sapos a la vez (duran toda la partida).")]
    public int maxSapos = 2;
    [Tooltip("Metros alrededor del Sapo en los que marca colados.")]
    public float radioSapo = 4f;
    [Tooltip("Segundos que el vendedor de tinto bloquea el paso.")]
    public float duracionVendedor = 15f;
    public float duracionChismoso = 20f;
    [Tooltip("Metros alrededor del chismoso en los que la Vergüenza sube más.")]
    public float radioChismoso = 3.5f;
    public float multiplicadorChismoso = 1.5f;
    [Tooltip("Metros alrededor del vigilante en los que saca a los colados.")]
    public float radioVigilante = 6f;

    [Header("Resultados (GDD 10)")]
    [Tooltip("Puntos de Efectividad que resta cada falso positivo.")]
    public float penalEfectividadPorFalso = 5f;
    [Tooltip("Minutos que tarda cada persona en entrar y servirse.")]
    public float minutosPorPersona = 0.5f;
    [Tooltip("Personas que ya van más adelante, dentro del edificio, y no se ven en la fila. " +
             "Con 29 y el puesto 11 de la fila, el protagonista es el #40 del GDD.")]
    public int personasMasAdelante = 29;

    [Header("Historia (GDD 2.1)")]
    [Tooltip("Hora límite para servirse el almuerzo y llegar comido al parcial de la 1:00 (12:30 = 750).")]
    public int minutoLimiteParcial = 750;
    [Tooltip("Historia de cada día de la semana: viñetas al empezar y tarjeta de cierre al sonar el timbre.")]
    public HistoriaDia[] historiaSemana =
    {
        new HistoriaDia
        {
            nombre = "Lunes",
            vinetas = new[]
            {
                "Lunes, 9:58 a. m.\nLlevas media hora en la fila. Eres el #40.",
                "El viernes se te colaron veinticinco.\nTe serviste a las 12:33 y llegaste tarde al parcial de la 1:00.",
                "Un estudiante de Sistemas se mete delante de ti mirando el celular.\n—¡Oiga, la fila es atrás!\nSe va avergonzado.",
                "La fila aplaude. La del #41 te dice:\n—Yo te cuido la maleta. Tú cuídanos la fila.",
                "Tienes una botella de agua, el megáfono que te prestó tu amigo de la emisora y dos horas.\nSírvete antes de las 12:30.",
            },
            cierre = "La fila ya habla de ti. Mañana: dicen que los de Administración están vendiendo puestos.",
        },
        new HistoriaDia
        {
            nombre = "Martes",
            vinetas = new[]
            {
                "Martes, 9:58 a. m.\nSobreviviste al lunes. Hoy la fila te saluda: «¡Llegó el de la maleta!».",
                "Pero hay rumores: los de Administración venden puestos.\nAlguien que ya está en la fila les guarda el lugar a cambio de un dulce.",
                "El árbitro del torneo interfacultades te presta su silbato:\n—Si ves un trato, píteselo.\nNuevo: SILBATO, rompe los tratos de los cómplices.",
            },
            cierre = "Se acabaron los tratos de Administración. Mañana: los de Derecho no se van a dejar sin pruebas.",
        },
        new HistoriaDia
        {
            nombre = "Miércoles",
            vinetas = new[]
            {
                "Miércoles, 9:58 a. m.\nLos de Derecho llegaron con libro bajo el brazo.",
                "Si los acusas sin pruebas, alegan que «ya estaban ahí» y te congelan la herramienta.",
                "La de Comunicación Social te presta su celular:\n—Con foto no hay discusión.\nNuevo: CÁMARA, marca al colado con Evidencia.",
            },
            cierre = "Con evidencia, ni Derecho pudo alegar. Mañana: los de Salud llegan de afán.",
        },
        new HistoriaDia
        {
            nombre = "Jueves",
            vinetas = new[]
            {
                "Jueves, 9:58 a. m.\nLos de Salud llegan corriendo: «¡Permiso, voy de turno!».\nCasi no se detienen antes de meterse.",
                "No da tiempo de reaccionar: hay que adelantarse.\nEl de mantenimiento te deja conos y cinta:\n—Ciérreles el hueco antes de que lleguen.\nNuevo: CONOS, clic derecho sobre un hueco.",
            },
            cierre = "Le ganaste al afán de Salud. Mañana: el que organiza a todos los colados da la cara.",
        },
        new HistoriaDia
        {
            nombre = "Viernes",
            vinetas = new[]
            {
                "Viernes, 9:58 a. m.\nToda la semana alguien les avisó a los colados dónde había huecos.",
                "Hoy lo descubres: es el Rey del Colado, y trajo a los de Deportes en grupo.",
                "Es el último día antes del parcial final.\nToda la fila cuenta contigo.",
            },
            cierre = "Venciste al Rey del Colado. Esta semana nadie te quitó el almuerzo: la fila te aplaude.",
        },
    };

    // La historia del día (0 = lunes). Si faltan días, se usa el último.
    public HistoriaDia HistoriaDe(int dia) =>
        historiaSemana != null && historiaSemana.Length > 0 ? historiaSemana[Mathf.Clamp(dia, 0, historiaSemana.Length - 1)] : null;

    [Header("Depuración")]
    [Tooltip("F4 acelera el tiempo x3 y F5 termina la partida (solo en el editor o en builds de desarrollo).")]
    public bool teclasDeDepuracion = true;
}

// Historia de un día (GDD 2.1): viñetas antes de la pantalla de reglas y tarjeta de cierre.
[System.Serializable]
public class HistoriaDia
{
    public string nombre = "Lunes";
    [TextArea(2, 4)] public string[] vinetas;
    [Tooltip("Lo que descubriste hoy y qué viene mañana; sale en los resultados si sonó el timbre.")]
    [TextArea(2, 3)] public string cierre;
}
