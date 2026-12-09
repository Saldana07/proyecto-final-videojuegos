using UnityEngine;

// Una facultad = un acertijo (GDD 7). Todos los números se ajustan desde el Inspector.
[CreateAssetMenu(menuName = "No te me colés/Facultad", fileName = "Facultad")]
public class FacultadData : ScriptableObject
{
    public string nombre = "Facultad";
    [TextArea] public string tell;
    [TextArea] public string tactica;
    [Tooltip("Color del objeto del tell (el cuerpo de todos es apagado: la facultad se reconoce por el tell).")]
    public Color colorAcento = Color.white;
    [Tooltip("Objeto que aparece en Aproximación: celular y audífonos, maqueta...")]
    public GameObject tellPrefab;

    [Header("Herramientas (de Carlos)")]
    [Tooltip("La herramienta que lo expulsa al instante.")]
    public TipoHerramienta counter = TipoHerramienta.Megafono;
    [Tooltip("La herramienta que no le hace nada.")]
    public TipoHerramienta resistencia = TipoHerramienta.Agua;

    [Header("Ritmo")]
    [Tooltip("Segundos que tarda en meterse al hueco (la última oportunidad). Sistemas 2, Artes 2,5.")]
    public float tiempoIntento = 2f;
    [Tooltip("Metros por segundo caminando.")]
    public float velocidad = 1.8f;
    [Tooltip("Día en que aparece (1 = lunes, 2 = miércoles, 3 = viernes). 99 = fuera del juego (recortada).")]
    public int diaAparicion = 1;

    [Header("Comportamiento especial (GDD 7.2)")]
    [Tooltip("Derecho: si lo atacas sin Evidencia (foto de la cámara) \"argumenta\" y congela tu herramienta.")]
    public bool argumentaSinEvidencia;
    [Tooltip("Segundos que queda congelada la herramienta cuando argumenta.")]
    public float segundosCongelar = 3f;
    [Tooltip("Multiplica el tiempo de Aproximación. Salud: 0,3 (casi no se detiene antes del hueco).")]
    [Range(0.05f, 1f)] public float multiplicadorAproximacion = 1f;
    [Tooltip("Frase que grita en una burbuja al ser expulsado o al argumentar (GDD 12.4).")]
    public string frase;
    [Tooltip("Deportes: cuántos llegan juntos y se meten apretados uno detrás del otro.")]
    [Min(1)] public int tamanoGrupo = 1;
    [Tooltip("Administración: se cuela con un cómplice que ya está en la fila (GDD 7.1).")]
    public bool usaComplice;
    [Tooltip("Administración: si le aplican su resistencia (agua) se aleja y vuelve a intentar.")]
    public bool vuelveAIntentar;
}
