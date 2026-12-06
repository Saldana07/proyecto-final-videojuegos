using UnityEngine;

// Cámara del celular (GDD 8, tecla 4): foto a distancia hacia donde apunta el jugador.
// El colado fotografiado queda con Evidencia: va 50 % más lento, suma +30 Vergüenza y
// Derecho ya no puede argumentar. Recarga 12 s. Fotografiar a un inocente solo gasta la
// recarga (sinCastigo en el HerramientaData).
// Detección: el mismo rayo grueso del agua, pero largo; las paredes tapan la foto.
public class CamaraCelular : Herramienta
{
    [Tooltip("Qué tapa la foto además de los estudiantes. Se ignora siempre la capa Jugador.")]
    public LayerMask obstaculos = ~0;

    protected override void Ejecutar(Vector3 origen, Vector3 direccion, GameObject usuario)
    {
        var col = BotellaAgua.Chorro(origen, direccion, datos.alcance, datos.radioRayo, datos.MascaraObjetivos, obstaculos.value, out Vector3 fin);
        if (col != null) Impactar(col, origen, usuario);

        // Línea fina del "enfoque" y un destello donde cae la foto.
        EfectosHerramienta.Linea(new[] { origen, fin }, datos.color, 0.04f, 0.12f, datos.materialEfecto);
        EfectosHerramienta.Circulo(fin + Vector3.up * 0.05f, col != null ? 0.7f : 0.3f, Color.white, 0.12f, datos.materialEfecto);
        EfectosHerramienta.DestelloPantalla(col != null ? 0.55f : 0.3f, 0.2f);
        EfectosHerramienta.Chispas(fin, Color.white, 8, 3f, 0.3f, datos.materialEfecto, 0.08f);
    }

    void OnDrawGizmosSelected()
    {
        if (datos == null) return;
        Gizmos.color = datos.color;
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * datos.alcance);
    }
}
