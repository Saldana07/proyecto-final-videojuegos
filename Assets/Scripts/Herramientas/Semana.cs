using UnityEngine;

// La campaña de lunes a viernes (GDD 11). Solo guarda en qué día va el jugador;
// cada día desbloquea una herramienta (HerramientaData.diaDesbloqueo).
// Quien cierre el día (pantalla de resultados) llama a Semana.Avanzar().
public static class Semana
{
    public const int Dias = 5;
    const string Clave = "semana_dia";
    static readonly string[] nombres = { "Lunes", "Martes", "Miércoles", "Jueves", "Viernes" };

    public static int Dia
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(Clave, 0), 0, Dias - 1);
        set { PlayerPrefs.SetInt(Clave, Mathf.Clamp(value, 0, Dias - 1)); PlayerPrefs.Save(); }
    }

    public static string Nombre(int dia) => nombres[Mathf.Clamp(dia, 0, Dias - 1)];
    public static string NombreHoy => Nombre(Dia);

    public static bool Desbloqueada(HerramientaData d) => d != null && d.diaDesbloqueo <= Dia;

    public static void Avanzar() => Dia = Dia + 1;
    public static void Reiniciar() => Dia = 0;
}
