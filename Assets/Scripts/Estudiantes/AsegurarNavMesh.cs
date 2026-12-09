using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.SceneManagement;

// El proyecto entra a Play sin recargar el dominio ni la escena. A veces, después de compilar o
// de salir de Play, el NavMesh horneado queda descargado: los estudiantes aparecen pero no se
// pueden mover ("quedó fuera del NavMesh") y se amontonan. Al entrar a Play (y en cada carga de
// escena) se vuelve a registrar el NavMesh horneado de cada NavMeshSurface. (Saldaña)
public static class AsegurarNavMesh
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar()
    {
        SceneManager.sceneLoaded -= AlCargar;
        SceneManager.sceneLoaded += AlCargar;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AlEntrar() => Reparar();

    static void AlCargar(Scene s, LoadSceneMode m) => Reparar();

    public static void Reparar()
    {
        foreach (var s in Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Exclude))
        {
            if (s == null || s.navMeshData == null || !s.isActiveAndEnabled) continue;
            s.RemoveData();
            s.AddData();
        }
    }
}
