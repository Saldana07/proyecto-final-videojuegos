using UnityEngine;

// Le dice al CinturonHerramientas desde dónde y hacia dónde se usan las herramientas.
// Así las herramientas no dependen de la cámara (primera persona hoy, otra mañana).
public interface IApuntadorJugador
{
    Vector3 OrigenHerramientas { get; }
    Vector3 DireccionApuntado { get; }
    // Falso cuando el mouse no está capturado (el clic es para capturarlo, no para disparar).
    bool PuedeUsarHerramientas { get; }
    // Punto del piso bajo el mouse (conos). Si el apuntador no lo sabe, un poco al frente.
    Vector3 PuntoApuntado => OrigenHerramientas + DireccionApuntado * 2f;
}
