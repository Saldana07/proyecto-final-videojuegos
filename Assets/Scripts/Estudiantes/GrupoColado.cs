using System.Collections.Generic;

// Colados que llegan juntos (Deportes, GDD 7.2: "entran los tres a la vez"). Dueño: Saldaña.
// El primero que sigue en juego es el líder: busca el hueco y los demás lo siguen. Al terminar
// el Intento se meten apretados, uno detrás del otro (Fila.EntrarEnGrupo).
public class GrupoColado
{
    public readonly List<Estudiante> miembros = new List<Estudiante>();
    public int puestoBase = -1;          // hueco que apartó el líder
    public Estudiante ultimoEntrado;     // el último del grupo que quedó en la fila
    public UnityEngine.Vector3 puntoMerodeo;
    public bool tienePuntoMerodeo;

    public bool Formado => puestoBase >= 0;

    public Estudiante Lider
    {
        get
        {
            foreach (var m in miembros)
                if (m != null && m.Estado != EstadoEstudiante.Expulsado && m.Estado != EstadoEstudiante.Desistido)
                    return m;
            return null;
        }
    }

    public int Orden(Estudiante e) => miembros.IndexOf(e);
}
