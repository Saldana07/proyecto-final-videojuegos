using UnityEngine;

// Lo que viaja de una herramienta a quien la recibe. Los números salen del
// HerramientaData de la herramienta, así Saldaña no tiene que copiarlos.
public struct ImpactoHerramienta
{
    public TipoHerramienta tipo;
    public float verguenza;       // cuánta Vergüenza suma (megáfono +60, cámara +30...)
    public float frenarSegundos;  // freno para quien NO es débil (agua: 1 s)
    public Vector3 origen;        // desde dónde se usó (para que el colado huya en sentido contrario)
    public GameObject usuario;    // el protagonista
    // Herramientas de bajo riesgo (silbato, cámara): alcanzar a un inocente o a un Asegurado
    // no cuenta como ataque, así que no resta Paciencia (GDD 8: "casi no afecta Paciencia").
    public bool sinCastigo;
    // Silbato: rompe el trato entre un colado y su cómplice (GDD 7.1). Lo usa el Estudiante.
    public bool rompeTratos;
    // Cámara: deja al colado marcado con Evidencia (Estudiante.TieneEvidencia) y le quita
    // esta fracción de velocidad (0,5 = va 50 % más lento) mientras siga en el juego.
    public bool marcaEvidencia;
    public float ralentizar;
    // Le tocó de rebote: el grito o la salpicadura iban por un colado con anillo y este estaba al
    // lado. Si es inocente (o ya está adentro) se queja, pero no resta Paciencia.
    public bool colateral;
}

// Todo lo que puede ser alcanzado por una herramienta implementa esta interfaz.
// El Estudiante de Saldaña solo necesita implementar RecibirHerramienta(TipoHerramienta),
// que es la firma del contrato 14.4; si quiere los números completos implementa también
// la versión con ImpactoHerramienta.
public interface IReceptorHerramienta
{
    void RecibirHerramienta(TipoHerramienta tipo);

    void RecibirHerramienta(ImpactoHerramienta impacto) { RecibirHerramienta(impacto.tipo); }
}

// Nombres de las capas físicas del proyecto (Project Settings > Tags and Layers).
public static class Capas
{
    public const string Estudiante = "Estudiante";
    public const string Jugador = "Jugador";

    public static int MascaraEstudiante => LayerMask.GetMask(Estudiante);
    public static int MascaraJugador => LayerMask.GetMask(Jugador);
}
