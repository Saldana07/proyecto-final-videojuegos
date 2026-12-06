using UnityEngine;

// Mejoras compradas en la tienda (GDD 8). Se guardan en PlayerPrefs por tipo de herramienta
// y se aplican sobre una COPIA del HerramientaData, así el asset del proyecto nunca cambia.
public static class Mejoras
{
    static string Clave(TipoHerramienta tipo, int i) => $"mejora_{tipo}_{i}";

    public static bool Comprada(HerramientaData d, int i) =>
        d != null && PlayerPrefs.GetInt(Clave(d.tipo, i), 0) == 1;

    public static bool PuedeComprar(HerramientaData d, int i) =>
        d != null && d.mejoras != null && i >= 0 && i < d.mejoras.Length &&
        !Comprada(d, i) && Semana.Desbloqueada(d) && Semana.Dignidad >= d.mejoras[i].costo;

    public static bool Comprar(HerramientaData d, int i)
    {
        if (!PuedeComprar(d, i)) return false;
        Semana.Dignidad -= d.mejoras[i].costo;
        PlayerPrefs.SetInt(Clave(d.tipo, i), 1);
        PlayerPrefs.Save();
        return true;
    }

    // Copia del asset con todas las mejoras compradas sumadas.
    public static HerramientaData Aplicar(HerramientaData original)
    {
        var d = Object.Instantiate(original);
        d.name = original.name + " (con mejoras)";
        if (original.mejoras == null) return d;
        for (int i = 0; i < original.mejoras.Length; i++)
        {
            if (!Comprada(original, i)) continue;
            var m = original.mejoras[i];
            d.alcance += m.alcance;
            d.aperturaCono = Mathf.Clamp(d.aperturaCono + m.apertura, 0f, 360f);
            d.recarga = Mathf.Max(0.1f, d.recarga + m.recarga);
            if (d.municionMax > 0) d.municionMax = Mathf.Max(1, d.municionMax + m.municion);
            d.frenarSegundos += m.frenar;
            d.duracionEfecto += m.duracion;
        }
        return d;
    }

    public static void Olvidar()
    {
        foreach (TipoHerramienta t in System.Enum.GetValues(typeof(TipoHerramienta)))
            for (int i = 0; i < 4; i++) PlayerPrefs.DeleteKey(Clave(t, i));
        PlayerPrefs.Save();
    }
}
