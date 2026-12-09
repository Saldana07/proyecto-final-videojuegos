using UnityEngine;

// La campaña (GDD 11), recortada a 3 días: lunes, miércoles y viernes. Solo guarda en qué día
// va el jugador; cada día desbloquea herramientas (HerramientaData.diaDesbloqueo: 0, 1 o 2).
// Lo recortado (Silbato, Cámara, Administración, Derecho) no se borró: tiene un día fuera de la
// semana (herramientas 9, facultades 99) y por eso nunca aparece. Para volver a la semana de 5
// días basta con cambiar Dias, los nombres y esos números.
// Quien cierre el día (pantalla de resultados) llama a Semana.Avanzar().
public static class Semana
{
    public const int Dias = 3;
    const string Clave = "semana_dia";
    static readonly string[] nombres = { "Lunes", "Miércoles", "Viernes" };

    public static int Dia
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(Clave, 0), 0, Dias - 1);
        set { PlayerPrefs.SetInt(Clave, Mathf.Clamp(value, 0, Dias - 1)); PlayerPrefs.Save(); }
    }

    public static string Nombre(int dia) => nombres[Mathf.Clamp(dia, 0, Dias - 1)];
    public static string NombreHoy => Nombre(Dia);

    public static bool Desbloqueada(HerramientaData d) => d != null && d.diaDesbloqueo <= Dia;

    // Si la herramienta es parte de esta campaña (las recortadas tienen un día fuera de la semana).
    public static bool EnCampana(HerramientaData d) => d != null && d.diaDesbloqueo < Dias;

    // El último día de la semana (viernes): si se gana, se completó la semana.
    public static bool EsUltimoDia(int dia) => dia >= Dias - 1;

    public static void Avanzar() => Dia = Dia + 1;

    // Dignidad guardada entre días (GDD 6): se gana en la partida y se gasta en la tienda.
    const string ClaveDignidad = "semana_dignidad";
    public static int Dignidad
    {
        get => Mathf.Max(0, PlayerPrefs.GetInt(ClaveDignidad, 0));
        set { PlayerPrefs.SetInt(ClaveDignidad, Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    // Semana nueva: lunes, sin Dignidad y sin mejoras.
    public static void Reiniciar()
    {
        Dia = 0;
        Dignidad = 0;
        Mejoras.Olvidar();
    }
}
