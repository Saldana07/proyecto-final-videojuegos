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
    [Tooltip("Baja cada vez que frustras a un colado (expulsado o desistido): la fila se calma.")]
    public float escandaloPorFrustrado = 5f;
    [Tooltip("Con el Escándalo al tope los colados llegan este tanto más seguido (0,35 = 35 % más). Si nadie dice nada, más se animan.")]
    [Range(0f, 1f)] public float ritmoExtraConEscandalo = 0.35f;
    [Tooltip("Escándalo desde el que se puede llamar al vigilante (Q, 4).")]
    public float escandaloVigilante = 50f;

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
    [Tooltip("Vergüenza por segundo que el chisme le sube a los colados con anillo cerca del chismoso (sin usar herramientas).")]
    public float verguenzaChismoso = 35f;
    [Tooltip("Metros alrededor del vigilante en los que saca a los colados.")]
    public float radioVigilante = 6f;

    [Header("Resultados (GDD 10)")]
    [Tooltip("Puntos de Efectividad que resta cada falso positivo.")]
    public float penalEfectividadPorFalso = 5f;
    [Tooltip("Minutos que tarda cada persona en entrar y servirse. Con 0,6 y el puesto #40 te sirves a las 12:24 " +
             "sin colados: unos 10 colados delante te hacen llegar tarde al parcial (y repetir el día).")]
    public float minutosPorPersona = 0.6f;
    [Tooltip("Personas que ya van más adelante, dentro del edificio, y no se ven en la fila. " +
             "Con 29 y el puesto 11 de la fila, el protagonista es el #40 del GDD.")]
    public int personasMasAdelante = 29;

    [Header("Historia (GDD 2.1)")]
    [Tooltip("Hora límite para servirse el almuerzo y llegar comido al parcial de la 1:00 (12:30 = 750).")]
    public int minutoLimiteParcial = 750;
    [Tooltip("Historia de cada día (lunes, miércoles, viernes): viñetas al empezar y tarjeta de cierre al sonar el timbre.")]
    public HistoriaDia[] historiaSemana =
    {
        new HistoriaDia
        {
            nombre = "Lunes",
            // Historieta: cada viñeta tiene su imagen en Resources/Historia/Lunes/01…09.
            vinetas = new[]
            {
                "Universidad del Valle, Cali.\nLunes, 9:58 a. m.",
                "Llevas media hora en la fila. Eres el #40.\nA la 1:00 tienes parcial.",
                "El viernes pasado se te colaron veinticinco.\nTe serviste a las 12:39… y llegaste tarde al parcial.",
                "Y hoy, otra vez: uno de Sistemas se mete delante de ti, fingiendo una llamada.",
                "—¡Oiga! ¡La fila es atrás!",
                "—¡Estaba en una llamada!\nY se va, muerto de la vergüenza.",
                "La fila aplaude. La del #41 te dice:\n—Yo te guardo el puesto. Tú cuídanos la fila.",
                "Los de Sistemas llegan con audífonos y el celular: con un GRITO se van.\nLos de Artes se tapan con maquetas: un GLOBO DE AGUA y se acabó.",
                "Tienes una bolsa de globos de agua, buena garganta y dos horas.\nSírvete antes de las 12:30.",
            },
            cierre = "La fila ya habla de ti. El miércoles: dicen que los de Salud llegan de afán y no frenan.",
        },
        new HistoriaDia
        {
            nombre = "Miércoles",
            vinetas = new[]
            {
                "Miércoles, 9:58 a. m.\nHoy la fila te saluda: «¡Llegó el de la maleta!».",
                "Pero los de Salud llegan corriendo: «¡Permiso, voy de turno!».\nCasi no se detienen antes de meterse.",
                "No da tiempo de reaccionar: hay que adelantarse.\nEl de mantenimiento te deja conos y cinta:\n—Ciérreles el hueco antes de que lleguen.\nNuevo: CONOS, clic derecho sobre un hueco.",
            },
            cierre = "Le ganaste al afán de Salud. El viernes: los de Deportes vienen en manada.",
        },
        new HistoriaDia
        {
            nombre = "Viernes",
            vinetas = new[]
            {
                "Viernes, 9:58 a. m.\nEs el último día antes del parcial final.",
                "Los de Deportes llegan trotando en grupo de a tres, con uniforme.\nSi uno se mete, los otros entran detrás.",
                "Un buen GRITO alcanza a varios a la vez.\nToda la fila cuenta contigo.",
            },
            cierre = "Sobreviviste a la semana: nadie te quitó el almuerzo y la fila te aplaude.",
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
// Si existe Resources/Historia/<nombre>/01, 02… (16:9), cada viñeta se ve como historieta a
// pantalla completa con su texto abajo; si no, el texto va sobre la escena del juego.
[System.Serializable]
public class HistoriaDia
{
    public string nombre = "Lunes";
    [TextArea(2, 4)] public string[] vinetas;
    [Tooltip("Lo que descubriste hoy y qué viene mañana; sale en los resultados si sonó el timbre.")]
    [TextArea(2, 3)] public string cierre;

    // Imagen de la viñeta 'paso' (0 = la primera), o null si no hay.
    public Texture2D Imagen(int paso) => Resources.Load<Texture2D>($"Historia/{nombre}/{paso + 1:00}");
}
