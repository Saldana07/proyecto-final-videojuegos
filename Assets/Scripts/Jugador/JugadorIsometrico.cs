using UnityEngine;

// Protagonista con cámara isométrica.
// WASD mueve relativo a la cámara (W = hacia arriba en pantalla) y el personaje
// mira al punto del piso que señala el mouse. Ese punto se calcula con un plano a
// la altura de los pies, no con física, para que techos y paredes (aunque estén
// ocultos por la cámara) no desvíen la puntería.
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(EntradaJugador))]
public class JugadorIsometrico : MonoBehaviour, IApuntadorJugador
{
    public JugadorConfig config;
    public Camera camara;
    [Tooltip("Opcional: un marcador que se pone en el punto apuntado.")]
    public Transform marcadorApuntado;

    public Vector3 PuntoApuntado { get; private set; }
    public Vector3 DireccionApuntado { get; private set; } = Vector3.forward;
    public Vector3 OrigenHerramientas => transform.position + Vector3.up * config.alturaManos;
    // Con la cámara al hombro, el primer clic solo captura el mouse.
    public bool PuedeUsarHerramientas => !CamaraHombro.Activa || Cursor.lockState == CursorLockMode.Locked;
    public Vector3 Velocidad => velPlano;
    // Cámara al hombro: el estudiante que está bajo la mira (null = ninguno) y el alcance de la
    // herramienta en la mano (0 = manos libres). Los usa la mira para cambiar de color.
    public Estudiante ObjetivoMira { get; private set; }
    public float AlcanceActual => cinturon != null && cinturon.Actual != null && cinturon.Actual.datos != null ? cinturon.Actual.datos.alcance : 0f;
    // Falso con las manos libres (sin herramienta en la mano).
    public bool Apuntando => cinturon == null || cinturon.Actual != null;

    CharacterController cc;
    EntradaJugador entrada;
    CinturonHerramientas cinturon;
    Vector3 velPlano;
    float velY;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        entrada = GetComponent<EntradaJugador>();
        cinturon = GetComponent<CinturonHerramientas>();
        if (config == null) config = ScriptableObject.CreateInstance<JugadorConfig>();
        if (camara == null) camara = Camera.main;
        DireccionApuntado = transform.forward;
        PuntoApuntado = transform.position + transform.forward;
    }

    void Start()
    {
        // En isométrica el cursor se necesita para apuntar.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        // Cámara al hombro (Saldaña): por si no se agregó sola al entrar a Play.
        var iso = FindAnyObjectByType<CamaraIsometrica>();
        if (iso != null && iso.GetComponent<CamaraHombro>() == null) iso.gameObject.AddComponent<CamaraHombro>();
    }

    void Update()
    {
        Apuntar();
        Mover();
    }

    void Apuntar()
    {
        if (camara == null) return;
        if (CamaraHombro.Activa)
        {
            // Cámara al hombro: apunta lo que está bajo la mira del centro de la pantalla.
            Ray mira = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            int mascara = ~(Capas.MascaraJugador | (1 << 2));   // la mira atraviesa la barrera azul
            bool hay = Physics.Raycast(mira, out RaycastHit golpe, 80f, mascara, QueryTriggerInteraction.Ignore);
            PuntoApuntado = hay ? golpe.point : mira.GetPoint(30f);
            ObjetivoMira = hay ? golpe.collider.GetComponentInParent<Estudiante>() : null;
            // Un poco de "imán": si la mira pasa cerca de un estudiante (y nada lo tapa), lo toma.
            if (ObjetivoMira == null && Physics.SphereCast(mira, 0.45f, out RaycastHit cerca, 80f, Capas.MascaraEstudiante, QueryTriggerInteraction.Ignore)
                && (!hay || cerca.distance <= golpe.distance + 0.5f))
            {
                ObjetivoMira = cerca.collider.GetComponentInParent<Estudiante>();
                if (ObjetivoMira != null) PuntoApuntado = new Vector3(ObjetivoMira.transform.position.x, cerca.point.y, ObjetivoMira.transform.position.z);
            }
            // Los globos y los conos van al piso a los pies del objetivo.
            if (ObjetivoMira != null) PuntoApuntado = ObjetivoMira.transform.position;
        }
        else
        {
            ObjetivoMira = null;
            Ray rayo = camara.ScreenPointToRay(entrada.Puntero.ReadValue<Vector2>());
            if (new Plane(Vector3.up, transform.position).Raycast(rayo, out float d))
                PuntoApuntado = rayo.GetPoint(d);
        }

        Vector3 dir = PuntoApuntado - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.04f) DireccionApuntado = dir.normalized;

        if (marcadorApuntado != null)
        {
            marcadorApuntado.position = PuntoApuntado + Vector3.up * 0.03f;
            if (marcadorApuntado.gameObject.activeSelf != Apuntando) marcadorApuntado.gameObject.SetActive(Apuntando);
        }
    }

    void Mover()
    {
        float dt = Time.deltaTime;
        Vector2 m = entrada.Mover.ReadValue<Vector2>();

        // Ejes de la cámara proyectados en el piso.
        Vector3 adelante = Vector3.forward, derecha = Vector3.right;
        if (camara != null)
        {
            derecha = Vector3.ProjectOnPlane(camara.transform.right, Vector3.up).normalized;
            adelante = Vector3.Cross(derecha, Vector3.up);
        }

        Vector3 deseada = Vector3.ClampMagnitude(adelante * m.y + derecha * m.x, 1f) * config.velocidad;
        velPlano = Vector3.MoveTowards(velPlano, deseada, config.aceleracion * dt);

        if (cc.isGrounded && velY < 0f) velY = -2f;
        velY += config.gravedad * dt;
        cc.Move((velPlano + Vector3.up * velY) * dt);

        // Con herramienta mira al cursor; con las manos libres mira hacia donde camina.
        Vector3 mirar = DireccionApuntado;
        // (Con la cámara al hombro siempre mira hacia la mira, como en Fortnite.)
        if (!Apuntando && !CamaraHombro.Activa) mirar = velPlano.sqrMagnitude > 0.05f ? velPlano.normalized : transform.forward;
        Quaternion objetivo = Quaternion.LookRotation(mirar, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, objetivo, config.velocidadGiro * dt);
    }
}
