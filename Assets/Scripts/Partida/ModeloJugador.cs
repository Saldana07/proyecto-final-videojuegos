using UnityEngine;
using UnityEngine.Rendering;

// Modelo 3D del protagonista (arte, Héctor). Reemplaza la cápsula de prueba del jugador
// ("Cuerpo" y "Frente") por el estudiante de chaqueta verde y morral.
// Si está el modelo con esqueleto de Mixamo (Resources/Jugador/Mixamo) usa sus animaciones
// (AnimacionJugador); si no, usa el modelo quieto, que al caminar se balancea y se inclina
// hacia donde va para que no se vea como una estatua deslizándose.
// El PartidaManager lo agrega solo al jugador; si el modelo no está, se queda la cápsula.
public class ModeloJugador : MonoBehaviour
{
    [Tooltip("Ruta dentro de Resources del modelo y de su textura.")]
    public string recurso = "Jugador/ModeloJugador";
    [Tooltip("Carpeta dentro de Resources con Protagonista.fbx y sus animaciones (Mixamo).")]
    public string carpetaAnimado = "Jugador/Mixamo";
    [Tooltip("Altura del personaje en metros (la cápsula medía 1,8).")]
    public float altura = 1.75f;
    [Header("Al caminar")]
    public float rebote = 0.045f;
    public float pasosPorSegundo = 2.2f;
    public float inclinacion = 6f;

    JugadorIsometrico jugador;
    Transform modelo;
    float fase;
    Vector3 basePos;
    bool animado;

    void Awake()
    {
        jugador = GetComponent<JugadorIsometrico>();
        var prefab = Resources.Load<GameObject>(carpetaAnimado + "/Protagonista");
        animado = prefab != null;
        if (!animado) prefab = Resources.Load<GameObject>(recurso);
        if (prefab == null) { Debug.LogWarning($"ModeloJugador: no encontré Resources/{recurso}; queda la cápsula.", this); return; }

        // Un pivote: el balanceo se aplica aquí y el modelo queda escalado y con los pies en el piso.
        modelo = new GameObject("Modelo").transform;
        modelo.SetParent(transform, false);
        var go = Instantiate(prefab, modelo);
        go.name = "ModeloJugador";
        foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);

        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        Bounds b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        float escala = altura / Mathf.Max(0.01f, b.size.y);
        go.transform.localScale *= escala;
        // Pies en el origen del jugador (donde estaba la base de la cápsula), centrado en X y Z.
        Vector3 bajo = transform.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z));
        go.transform.localPosition -= bajo * escala;

        var mat = CrearMaterial();
        foreach (var r in renderers)
        {
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
        }

        // La cápsula de prueba ya no se dibuja (los objetos se quedan por si alguien los usa).
        foreach (string n in new[] { "Cuerpo", "Frente" })
        {
            var t = transform.Find(n);
            if (t != null && t.TryGetComponent(out Renderer viejo)) viejo.enabled = false;
        }
        basePos = modelo.localPosition;

        if (animado)
        {
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>()) smr.updateWhenOffscreen = true;
            animado = go.AddComponent<AnimacionJugador>().Iniciar(jugador, carpetaAnimado);
        }
    }

    // Material del estilo del juego (EstiloVisual) con la textura del modelo.
    Material CrearMaterial() =>
        EstiloVisual.MaterialPersonaje(Resources.Load<Texture2D>(recurso + "_Albedo"), "Protagonista");

    void LateUpdate()
    {
        if (modelo == null || jugador == null) return;
        Vector3 v = jugador.Velocidad;
        v.y = 0f;
        float rapidez = jugador.config != null ? Mathf.Clamp01(v.magnitude / Mathf.Max(0.1f, jugador.config.velocidad)) : Mathf.Clamp01(v.magnitude / 4f);
        if (animado)
        {
            // Las piernas las mueve la animación: aquí solo una inclinación leve hacia donde camina.
            Vector3 dir = transform.InverseTransformDirection(v.normalized) * rapidez;
            Quaternion inclinado = Quaternion.Euler(dir.z * inclinacion * 0.5f, 0f, -dir.x * inclinacion * 0.5f);
            modelo.localRotation = Quaternion.Slerp(modelo.localRotation, inclinado, 1f - Mathf.Exp(-10f * Time.deltaTime));
            return;
        }
        if (rapidez > 0.05f) fase += Time.deltaTime * pasosPorSegundo * Mathf.PI * 2f * Mathf.Lerp(0.6f, 1f, rapidez);
        else fase = Mathf.MoveTowards(fase, Mathf.Round(fase / Mathf.PI) * Mathf.PI, Time.deltaTime * 6f);

        modelo.localPosition = basePos + Vector3.up * (Mathf.Abs(Mathf.Sin(fase)) * rebote * rapidez);
        // Se inclina hacia donde camina (en el espacio del jugador, que gira hacia el mouse).
        Vector3 local = transform.InverseTransformDirection(v.normalized) * rapidez;
        Quaternion objetivo = Quaternion.Euler(local.z * inclinacion, 0f, -local.x * inclinacion + Mathf.Sin(fase) * 2f * rapidez);
        modelo.localRotation = Quaternion.Slerp(modelo.localRotation, objetivo, 1f - Mathf.Exp(-10f * Time.deltaTime));
    }
}
