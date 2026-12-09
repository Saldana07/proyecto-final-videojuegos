using System;
using System.Collections.Generic;
using UnityEngine;

// Clase base de todas las herramientas: recarga, munición, congelamiento y
// entrega del impacto al estudiante. Cada herramienta solo implementa Ejecutar
// (cómo detecta a quién alcanza).
public abstract class Herramienta : MonoBehaviour
{
    public HerramientaData datos;

    public TipoHerramienta Tipo => datos.tipo;
    public int Municion { get; private set; }
    public bool UsaMunicion => datos != null && datos.municionMax > 0;
    public bool TieneMunicion => !UsaMunicion || Municion > 0;
    public bool EnRecarga => Time.time < listaEn;
    public bool Congelada => Time.time < congeladaHasta;
    public bool Lista => datos != null && !EnRecarga && !Congelada && TieneMunicion;
    public float SegundosRestantes => Mathf.Max(0f, Mathf.Max(listaEn, congeladaHasta) - Time.time);

    // 0 = recién usada, 1 = lista. Es lo que dibuja la recarga circular del HUD.
    public float ProgresoRecarga
    {
        get
        {
            if (Congelada) return 0f;
            if (!EnRecarga || datos.recarga <= 0f) return 1f;
            return Mathf.Clamp01(1f - (listaEn - Time.time) / datos.recarga);
        }
    }

    // Para el HUD y el audio de Héctor.
    public event Action<Herramienta> Usada;
    public event Action<Herramienta> SinMunicion;
    public event Action<Herramienta> MunicionCambiada;
    public event Action<Herramienta> SinObjetivo;
    // Estático para que la telemetría (CSV) escuche todas las herramientas sin buscarlas.
    public static event Action<Herramienta, IReceptorHerramienta> Impacto;

    float listaEn;
    int alcanzadosEsteUso;
    float congeladaHasta;

    HerramientaData original;

    protected virtual void Awake()
    {
        original = datos;
        if (datos != null) datos = Mejoras.Aplicar(datos);
        Reiniciar();
    }

    // Después de comprar en la tienda: vuelve a sumar las mejoras sobre el asset original.
    public void AplicarMejoras()
    {
        if (original == null) return;
        datos = Mejoras.Aplicar(original);
        Reiniciar();
    }

    // Munición llena y sin recarga pendiente (inicio de partida o de un día nuevo).
    public void Reiniciar()
    {
        Municion = datos != null ? datos.municionMax : 0;
        listaEn = 0f;
        congeladaHasta = 0f;
        MunicionCambiada?.Invoke(this);
    }

    // Lo llama el CinturonHerramientas con el clic izquierdo. Devuelve true si se usó.
    public bool IntentarUsar(Vector3 origen, Vector3 direccion, GameObject usuario)
    {
        if (datos == null || EnRecarga || Congelada) return false;
        if (!TieneMunicion)
        {
            Sonar(datos.sonidoVacio, origen);
            SinMunicion?.Invoke(this);
            return false;
        }

        if (direccion.sqrMagnitude < 1e-4f) direccion = transform.forward;
        direccion.Normalize();
        // Sin objetivo válido (conos lejos de un hueco) no se gasta nada.
        if (!PuedeEjecutar(origen, direccion, usuario))
        {
            SinObjetivo?.Invoke(this);
            return false;
        }

        // Usar contra un inocente también gasta la recarga (GDD 4.3); eso lo decide quien recibe.
        alcanzadosEsteUso = 0;
        Ejecutar(origen, direccion, usuario);
        if (alcanzadosEsteUso > 0) CamaraIsometrica.Sacudir(0.06f + 0.03f * Mathf.Min(alcanzadosEsteUso, 4), 0.18f);

        if (UsaMunicion)
        {
            Municion--;
            MunicionCambiada?.Invoke(this);
        }
        listaEn = Time.time + datos.recarga;
        Sonar(datos.sonidoUso, origen);
        if (datos.efectoPrefab != null)
            Destroy(Instantiate(datos.efectoPrefab, origen, Quaternion.LookRotation(direccion)), 3f);
        Usada?.Invoke(this);
        return true;
    }

    protected abstract void Ejecutar(Vector3 origen, Vector3 direccion, GameObject usuario);
    protected virtual bool PuedeEjecutar(Vector3 origen, Vector3 direccion, GameObject usuario) => true;

    // Bebedero o mejoras. Devuelve cuántas cargas entraron.
    public int Rellenar(int cantidad)
    {
        if (!UsaMunicion) return 0;
        int antes = Municion;
        Municion = Mathf.Clamp(Municion + cantidad, 0, datos.municionMax);
        if (Municion != antes) MunicionCambiada?.Invoke(this);
        return Municion - antes;
    }

    // Derecho "argumenta" y congela la herramienta 3 s (GDD 7.2).
    public void Congelar(float segundos)
    {
        congeladaHasta = Mathf.Max(congeladaHasta, Time.time + segundos);
    }

    // Busca un receptor en el collider (o sus padres) y le entrega el impacto.
    // 'yaAlcanzados' evita golpear dos veces al mismo estudiante si tiene varios colliders.
    protected bool Impactar(Collider col, Vector3 origen, GameObject usuario, HashSet<IReceptorHerramienta> yaAlcanzados = null, bool colateral = false)
    {
        var receptor = col.GetComponentInParent<IReceptorHerramienta>();
        if (receptor == null) return false;
        if (yaAlcanzados != null && !yaAlcanzados.Add(receptor)) return false;

        receptor.RecibirHerramienta(new ImpactoHerramienta
        {
            tipo = datos.tipo,
            verguenza = datos.verguenza,
            frenarSegundos = datos.frenarSegundos,
            origen = origen,
            usuario = usuario,
            sinCastigo = datos.sinCastigo,
            rompeTratos = datos.rompeTratos,
            marcaEvidencia = datos.marcaEvidencia,
            ralentizar = datos.ralentizar,
            colateral = colateral,
        });
        Impacto?.Invoke(this, receptor);
        alcanzadosEsteUso++;
        EfectosHerramienta.Chispas(col.bounds.center + Vector3.up * 0.4f, datos.color, 7, 3.5f, 0.45f, datos.materialEfecto);
        return true;
    }

    // Herramientas de área (grito, salpicadura del globo). Si alcanzó a algún colado con anillo, los
    // demás (inocentes de la fila, los que ya entraron) son daño colateral y no restan Paciencia:
    // usar bien la herramienta no castiga. Si no alcanzó a ninguno, solo cuenta el principal (el
    // golpe directo o el más cercano a 'centro'): un mal uso cuesta una vez, no una por cabeza.
    // Devuelve a cuántos alcanzó.
    protected int ImpactarArea(IEnumerable<Collider> cols, Vector3 origen, Vector3 centro, GameObject usuario, Collider principal = null)
    {
        var porReceptor = new Dictionary<IReceptorHerramienta, Collider>();
        if (principal != null)
        {
            var rp = principal.GetComponentInParent<IReceptorHerramienta>();
            if (rp != null) porReceptor[rp] = principal;
        }
        foreach (var c in cols)
        {
            var r = c != null ? c.GetComponentInParent<IReceptorHerramienta>() : null;
            if (r != null && !porReceptor.ContainsKey(r)) porReceptor[r] = c;
        }

        bool hayCulpable = false;
        foreach (var r in porReceptor.Keys)
            if (r is Estudiante e && e.Vulnerable) { hayCulpable = true; break; }

        IReceptorHerramienta elegido = null;
        if (!hayCulpable)
        {
            if (principal != null) elegido = principal.GetComponentInParent<IReceptorHerramienta>();
            float mejor = float.MaxValue;
            if (elegido == null)
                foreach (var kv in porReceptor)
                {
                    float d = (kv.Value.bounds.center - centro).sqrMagnitude;
                    if (d < mejor) { mejor = d; elegido = kv.Key; }
                }
        }

        int n = 0;
        foreach (var kv in porReceptor)
        {
            bool culpable = kv.Key is Estudiante e && e.Vulnerable;
            bool colateral = hayCulpable ? !culpable : kv.Key != elegido;
            if (Impactar(kv.Value, origen, usuario, null, colateral)) n++;
        }
        return n;
    }

    protected void Sonar(AudioClip clip, Vector3 donde) => Sonar2D(clip, datos.volumen);

    // En 2D: con la cámara isométrica lejos del jugador, un sonido 3D casi no se oye.
    // Solo suena si la herramienta trae su propio clip en el HerramientaData; los que no
    // traen clip los pone AudioPartida (Héctor) según el tipo.
    static AudioSource fuente2D;
    public static void Sonar2D(AudioClip clip, float volumen = 1f)
    {
        if (clip == null) return;
        if (fuente2D == null)
        {
            var go = new GameObject("Sonidos de herramientas");
            DontDestroyOnLoad(go);
            fuente2D = go.AddComponent<AudioSource>();
            fuente2D.playOnAwake = false;
            fuente2D.spatialBlend = 0f;
        }
        fuente2D.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
        fuente2D.PlayOneShot(clip, volumen);
    }
}
