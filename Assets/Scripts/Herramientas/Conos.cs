using UnityEngine;

// Conos y cinta (GDD 8, tecla 5 o clic derecho): cierran el hueco de la fila más cercano
// al mouse durante 15 s; ningún colado lo puede reservar mientras tanto. 3 por partida.
// Solo se gasta un cono si de verdad había un hueco libre cerca (PuedeEjecutar).
// Alcance: el hueco debe estar a 'alcance' m del jugador y a 'radioRayo' m del mouse.
public class Conos : Herramienta
{
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int ColorId = Shader.PropertyToID("_Color");

    [Tooltip("Color de la cinta entre los conos.")]
    public Color colorCinta = new Color(1f, 0.9f, 0.1f);

    int puestoElegido = -1;

    protected override bool PuedeEjecutar(Vector3 origen, Vector3 direccion, GameObject usuario)
    {
        puestoElegido = -1;
        var fila = Fila.Instancia;
        if (fila == null) return false;

        var apuntador = usuario != null ? usuario.GetComponent<IApuntadorJugador>() : null;
        Vector3 punto = apuntador != null ? apuntador.PuntoApuntado : origen + direccion * 2f;
        // Con la cámara al hombro es más difícil apuntar justo al hueco: se busca un poco más lejos.
        int i = fila.HuecoMasCercano(punto, CamaraHombro.Activa ? Mathf.Max(datos.radioRayo, 3.5f) : datos.radioRayo);
        if (i < 0) return false;

        Vector3 jugador = usuario != null ? usuario.transform.position : origen;
        Vector3 d = fila.Posicion(i) - jugador;
        d.y = 0f;
        if (d.magnitude > datos.alcance) return false;

        puestoElegido = i;
        return true;
    }

    protected override void Ejecutar(Vector3 origen, Vector3 direccion, GameObject usuario)
    {
        var fila = Fila.Instancia;
        if (fila == null || puestoElegido < 0) return;
        if (!fila.BloquearPuesto(puestoElegido, datos.duracionEfecto)) return;
        CrearVisual(fila, puestoElegido);
        EfectosHerramienta.Circulo(fila.Posicion(puestoElegido) + Vector3.up * 0.05f, 0.8f, datos.color, 0.25f, datos.materialEfecto);
    }

    void CrearVisual(Fila fila, int puesto)
    {
        Vector3 centro = fila.Posicion(puesto);
        // Los conos van a lo ancho de la fila (hacia la plazoleta), la cinta los une.
        Vector3 lado = fila.LadoPlazoleta;
        var raiz = new GameObject($"Conos (puesto {puesto + 1})");
        raiz.transform.position = centro;
        raiz.transform.rotation = Quaternion.LookRotation(lado, Vector3.up);

        // Conos de verdad (modelo 3D) si están; si no, los cilindros de prueba.
        if (!ConoModelo(raiz.transform, new Vector3(0f, 0f, -0.55f)) | !ConoModelo(raiz.transform, new Vector3(0f, 0f, 0.55f)))
        {
            Pieza(raiz.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.3f, -0.55f), new Vector3(0.25f, 0.3f, 0.25f), datos.color);
            Pieza(raiz.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.3f, 0.55f), new Vector3(0.25f, 0.3f, 0.25f), datos.color);
        }
        Pieza(raiz.transform, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.03f, 0.08f, 1.1f), colorCinta);

        raiz.AddComponent<ConosColocados>().Iniciar(fila, puesto);
        EfectosHerramienta.Aparecer(raiz.transform);
        EfectosHerramienta.Chispas(centro + Vector3.up * 0.3f, datos.color, 6, 2.5f, 0.35f, datos.materialEfecto, 0.1f);
    }

    // Cono naranja (Resources/Decoracion/Cono) de 0,6 m. (Saldaña)
    static bool ConoModelo(Transform padre, Vector3 local)
    {
        var go = DecoracionPlazoleta.Modelo("Cono", padre.TransformPoint(local), 0.6f, Random.Range(0f, 360f), padre);
        if (go == null) return false;
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return true;
    }

    void Pieza(Transform padre, PrimitiveType tipo, Vector3 pos, Vector3 escala, Color color)
    {
        var go = GameObject.CreatePrimitive(tipo);
        Destroy(go.GetComponent<Collider>());   // no estorban ni al jugador ni al agua
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        var r = go.GetComponent<Renderer>();
        if (datos.materialEfecto != null) r.sharedMaterial = datos.materialEfecto;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var bloque = new MaterialPropertyBlock();
        bloque.SetColor(BaseColor, color);
        bloque.SetColor(ColorId, color);
        r.SetPropertyBlock(bloque);
    }
}

// Quita los conos cuando la Fila suelta el bloqueo (se acabó el tiempo o alguien ocupó el puesto).
public class ConosColocados : MonoBehaviour
{
    Fila fila;
    int puesto;

    public void Iniciar(Fila f, int p) { fila = f; puesto = p; }

    void Update()
    {
        if (fila == null || !fila.Bloqueado(puesto)) Destroy(gameObject);
    }
}
