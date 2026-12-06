using System.Collections.Generic;
using UnityEngine;

// Silbato (GDD 8, tecla 3, día 2): área de 2 m alrededor del jugador. Detiene 2 s a todos
// y rompe los tratos de cómplice; recarga 8 s. Riesgo bajo: no resta Paciencia aunque
// alcance a inocentes o a los que ya están en la fila (sinCastigo en el HerramientaData).
// Counter de Administración; Salud lo resiste ("es una emergencia").
// Detección: Physics.OverlapSphere centrado en el jugador, no hacia donde apunta.
public class Silbato : Herramienta
{
    static readonly Collider[] buffer = new Collider[64];

    protected override void Ejecutar(Vector3 origen, Vector3 direccion, GameObject usuario)
    {
        Vector3 centro = usuario != null ? usuario.transform.position : origen;
        int n = Physics.OverlapSphereNonAlloc(centro + Vector3.up, datos.alcance, buffer, datos.MascaraObjetivos, QueryTriggerInteraction.Collide);
        var alcanzados = new HashSet<IReceptorHerramienta>();
        for (int i = 0; i < n; i++)
            Impactar(buffer[i], centro, usuario, alcanzados);

        EfectosHerramienta.Circulo(centro + Vector3.up * 0.05f, datos.alcance, datos.color, 0.3f, datos.materialEfecto);
        EfectosHerramienta.Onda(centro + Vector3.up * 0.1f, Vector3.forward, datos.alcance, 360f, datos.color, 0.3f, 0f, datos.materialEfecto);
        EfectosHerramienta.Onda(centro + Vector3.up * 0.1f, Vector3.forward, datos.alcance, 360f, Color.white, 0.3f, 0.1f, datos.materialEfecto);
    }

    void OnDrawGizmosSelected()
    {
        if (datos == null) return;
        Gizmos.color = datos.color;
        Gizmos.DrawWireSphere(transform.position, datos.alcance);
    }
}
