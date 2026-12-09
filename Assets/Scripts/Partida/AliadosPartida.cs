using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public enum TipoAliado { Sapo, Vendedor, Chismoso, Vigilante }

// Aliados de la fila (GDD 9). Dueño: Héctor.
// Se contratan durante la partida con Dignidad: Q abre el menú y 1–4 eligen.
//  · Sapo (toda la partida, máx. 2): marca con "!" a los colados que se acercan a su lado de la
//    fila, aunque la fila tape la vista, y revela como inocente al que vuelve del baño.
//  · Vendedor de tinto (15 s): se estaciona y bloquea el paso; los colados lo tienen que rodear.
//  · Chismoso (20 s): riega el chisme. A los colados con anillo que pasan cerca les sube la
//    Vergüenza sola (hasta expulsarlos) y las herramientas les dan 50 % más. Sirve con cualquier herramienta.
//  · Vigilante (1 vez, con Escándalo 50 o más): saca a los colados que se están metiendo cerca.
// En la historia (GDD 2.1) son estudiantes de la fila que se unen a tu causa.
public class AliadosPartida : MonoBehaviour
{
    public PartidaManager partida;

    public bool MenuAbierto { get; private set; }
    public bool VigilanteUsado { get; private set; }
    // Texto corto para el HUD y si fue un éxito (contratado) o no (motivo del rechazo).
    public event Action<string, bool> Aviso;

    class Activo { public TipoAliado tipo; public GameObject go; public float hasta; }
    readonly List<Activo> activos = new List<Activo>();
    readonly HashSet<Estudiante> revelados = new HashSet<Estudiante>();
    float proximaRevision, proximoChisme;
    readonly HashSet<Estudiante> chismeados = new HashSet<Estudiante>();
    bool avisoVigilante;
    static readonly Dictionary<Color, Material> materiales = new Dictionary<Color, Material>();

    PartidaConfig Cfg => partida.Cfg;

    void Awake()
    {
        if (partida == null) partida = GetComponent<PartidaManager>();
        if (partida == null) partida = FindAnyObjectByType<PartidaManager>();
    }

    void OnEnable()
    {
        Estudiante.MultiplicadorVerguenza = MultiplicadorVerguenza;
        if (partida != null) partida.EstadoCambiado += AlEstado;
    }

    void OnDisable()
    {
        Estudiante.MultiplicadorVerguenza = null;
        if (partida != null) partida.EstadoCambiado -= AlEstado;
    }

    void AlEstado(EstadoPartida estado)
    {
        if (estado != EstadoPartida.Jugando && MenuAbierto) CerrarMenu();
    }

    void Update()
    {
        if (partida == null || partida.Estado != EstadoPartida.Jugando) return;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.qKey.wasPressedThisFrame)
            {
                if (MenuAbierto) CerrarMenu();
                else AbrirMenu();
            }
            else if (MenuAbierto)
            {
                if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) Contratar(TipoAliado.Sapo);
                else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) Contratar(TipoAliado.Vendedor);
                else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) Contratar(TipoAliado.Chismoso);
                else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) Contratar(TipoAliado.Vigilante);
            }
        }

        for (int i = activos.Count - 1; i >= 0; i--)
        {
            if (activos[i].go != null && Time.time < activos[i].hasta) continue;
            if (activos[i].go != null) Destroy(activos[i].go);
            activos.RemoveAt(i);
        }

        // Una sola vez: el Escándalo ya alcanza para llamar al vigilante.
        if (!avisoVigilante && !VigilanteUsado && partida.Escandalo >= Cfg.escandaloVigilante)
        {
            avisoVigilante = true;
            Aviso?.Invoke("¡La fila está que arde! Q y 4 para llamar al vigilante", true);
        }

        if (Time.time >= proximoChisme && Contar(TipoAliado.Chismoso) > 0)
        {
            const float paso = 0.25f;
            proximoChisme = Time.time + paso;
            RegarChisme(paso);
        }

        if (Time.time >= proximaRevision && Contar(TipoAliado.Sapo) > 0)
        {
            proximaRevision = Time.time + 0.25f;
            RevelarInocentes();
        }
    }

    // El Sapo conoce a todo el mundo: avisa cuando el que llega es el que volvió del baño.
    void RevelarInocentes()
    {
        revelados.RemoveWhere(e => e == null);
        foreach (var e in FindObjectsByType<Estudiante>())
        {
            if (e == null || e.tipoInocente != TipoInocente.VuelveDelBano || e.Puesto >= 0) continue;
            bool cerca = LoVeUnSapo(e.transform.position);
            if (cerca && revelados.Add(e)) e.Decir("¡Viene del baño, es su puesto!", 2f);
            else if (!cerca) revelados.Remove(e);
        }
    }

    // El chisme corre: los colados con anillo cerca del chismoso se van poniendo rojos.
    void RegarChisme(float segundos)
    {
        chismeados.RemoveWhere(e => e == null);
        Vector3 desde = transform.position;
        foreach (var a in activos) if (a.tipo == TipoAliado.Chismoso && a.go != null) desde = a.go.transform.position;
        foreach (var e in FindObjectsByType<Estudiante>())
        {
            if (e == null || !e.Vulnerable || !DentroDe(TipoAliado.Chismoso, e.transform.position, Cfg.radioChismoso)) continue;
            if (chismeados.Add(e)) e.Decir("¡Todos me están mirando!");
            e.SumarVerguenza(Cfg.verguenzaChismoso * segundos, desde);
        }
    }

    // Mientras el menú está abierto, 1–4 eligen aliado y no cambian de herramienta.
    void AbrirMenu()
    {
        MenuAbierto = true;
        partida.BloquearHerramientas(true);
    }

    void CerrarMenu()
    {
        MenuAbierto = false;
        partida.BloquearHerramientas(false);
    }

    // =============================== Contratar ===============================

    public int Costo(TipoAliado t)
    {
        switch (t)
        {
            case TipoAliado.Sapo: return Cfg.costoSapo;
            case TipoAliado.Vendedor: return Cfg.costoVendedor;
            case TipoAliado.Chismoso: return Cfg.costoChismoso;
            default: return Cfg.costoVigilante;
        }
    }

    public static string Nombre(TipoAliado t)
    {
        switch (t)
        {
            case TipoAliado.Sapo: return "Sapo";
            case TipoAliado.Vendedor: return "Vendedor de tinto";
            case TipoAliado.Chismoso: return "Chismoso";
            default: return "Vigilante";
        }
    }

    public int Contar(TipoAliado t)
    {
        int n = 0;
        foreach (var a in activos) if (a.tipo == t && a.go != null) n++;
        return n;
    }

    // Segundos que le quedan al aliado temporal más reciente de ese tipo (0 si no hay).
    public float SegundosRestantes(TipoAliado t)
    {
        float max = 0f;
        foreach (var a in activos)
            if (a.tipo == t && a.go != null && !float.IsPositiveInfinity(a.hasta)) max = Mathf.Max(max, a.hasta - Time.time);
        return max;
    }

    // null si se puede contratar; si no, el motivo en pocas palabras.
    public string Motivo(TipoAliado t)
    {
        if (partida.Estado != EstadoPartida.Jugando) return "solo en la partida";
        if (t == TipoAliado.Vigilante)
        {
            if (VigilanteUsado) return "ya vino hoy";
            if (partida.Escandalo < Cfg.escandaloVigilante) return $"con Escándalo {Cfg.escandaloVigilante:0}";
        }
        else if (t == TipoAliado.Sapo && Contar(t) >= Cfg.maxSapos) return $"máximo {Cfg.maxSapos}";
        else if (t != TipoAliado.Sapo && Contar(t) > 0) return "ya hay uno";
        if (partida.DignidadDisponible < Costo(t)) return "falta Dignidad";
        return null;
    }

    public bool Contratar(TipoAliado t)
    {
        string motivo = Motivo(t);
        if (motivo != null)
        {
            Aviso?.Invoke($"{Nombre(t)}: {motivo}", false);
            return false;
        }
        partida.GastarDignidad(Costo(t));
        switch (t)
        {
            case TipoAliado.Sapo: CrearSapo(); break;
            case TipoAliado.Vendedor: CrearVendedor(); break;
            case TipoAliado.Chismoso: CrearChismoso(); break;
            default: LlamarVigilante(); break;
        }
        CerrarMenu();
        return true;
    }

    // =============================== Cada aliado ===============================

    void CrearSapo()
    {
        // Se para al lado de la fila, en el puesto más cercano al jugador.
        Vector3 pos = PuestoCercano(out Vector3 lado) + lado * 0.9f;
        var go = Figura("Sapo", PrimitiveType.Capsule, pos, new Vector3(0.6f, 0.85f, 0.6f), new Color(0.3f, 0.75f, 0.35f), "SAPO");
        // Un estudiante de camiseta verde, quieto al lado de la fila.
        VestirPersona(go, pos, "Estudiantes/Skins/Camiseta", Resources.Load<Texture2D>("Estudiantes/Skins/Texturas/Camiseta/Camiseta_verde_negro"),
            "Estudiantes/Animaciones/Quieto", "Sapo");
        Anillo(go.transform, pos, Cfg.radioSapo, new Color(0.3f, 0.9f, 0.4f, 0.6f));
        activos.Add(new Activo { tipo = TipoAliado.Sapo, go = go, hasta = float.PositiveInfinity });
        Aviso?.Invoke("¡El Sapo vigila este lado de la fila!", true);
    }

    void CrearVendedor()
    {
        Vector3 pos = DelanteDelJugador(1.6f);
        var go = Figura("Vendedor de tinto", PrimitiveType.Cube, pos, new Vector3(1.4f, 1f, 0.9f), new Color(0.55f, 0.35f, 0.2f), "TINTO");
        Vestir(go, "CarritoTinto", pos, 2.2f, 2.7f);
        // Bloquea el paso de verdad: los colados recalculan su camino y lo rodean.
        var obstaculo = go.AddComponent<NavMeshObstacle>();
        obstaculo.shape = NavMeshObstacleShape.Box;
        obstaculo.size = Vector3.one;
        obstaculo.carving = true;
        obstaculo.carveOnlyStationary = true;
        activos.Add(new Activo { tipo = TipoAliado.Vendedor, go = go, hasta = Time.time + Cfg.duracionVendedor });
        Aviso?.Invoke("¡El de los tintos se parqueó aquí!", true);
    }

    void CrearChismoso()
    {
        Vector3 pos = DelanteDelJugador(1.2f);
        var go = Figura("Chismoso", PrimitiveType.Capsule, pos, new Vector3(0.6f, 0.85f, 0.6f), new Color(0.65f, 0.35f, 0.85f), "CHISMOSO");
        VestirChismoso(go, pos);
        Anillo(go.transform, pos, Cfg.radioChismoso, new Color(0.8f, 0.4f, 1f, 0.6f));
        activos.Add(new Activo { tipo = TipoAliado.Chismoso, go = go, hasta = Time.time + Cfg.duracionChismoso });
        Aviso?.Invoke("¡El chismoso ya está regando el chisme!", true);
    }

    void LlamarVigilante()
    {
        VigilanteUsado = true;
        partida.ConsumirEscandalo();
        Vector3 pos = DelanteDelJugador(1f);
        var go = Figura("Vigilante", PrimitiveType.Capsule, pos, new Vector3(0.7f, 0.95f, 0.7f), new Color(0.2f, 0.3f, 0.6f), "VIGILANTE");
        Vestir(go, "Vigilante", pos, 1.8f, 2.3f);
        activos.Add(new Activo { tipo = TipoAliado.Vigilante, go = go, hasta = Time.time + 3f });

        int sacados = 0;
        float r2 = Cfg.radioVigilante * Cfg.radioVigilante;
        foreach (var e in FindObjectsByType<Estudiante>())
        {
            if (e == null || !e.Vulnerable || e.Estado == EstadoEstudiante.Merodeo) continue;
            if (Plano(e.transform.position - pos).sqrMagnitude > r2) continue;
            if (e.LlegaElVigilante(pos)) sacados++;
        }
        Aviso?.Invoke(sacados > 0 ? $"¡El vigilante sacó a {sacados} colado{(sacados == 1 ? "" : "s")}!" : "El vigilante dio una vuelta: nadie se estaba metiendo.", true);
    }

    // =============================== Lo que consultan el HUD y el Estudiante ===============================

    public bool LoVeUnSapo(Vector3 punto) => DentroDe(TipoAliado.Sapo, punto, Cfg.radioSapo);

    float MultiplicadorVerguenza(Estudiante e) =>
        e != null && DentroDe(TipoAliado.Chismoso, e.transform.position, Cfg.radioChismoso) ? Cfg.multiplicadorChismoso : 1f;

    bool DentroDe(TipoAliado t, Vector3 punto, float radio)
    {
        float r2 = radio * radio;
        foreach (var a in activos)
            if (a.tipo == t && a.go != null && Plano(a.go.transform.position - punto).sqrMagnitude <= r2) return true;
        return false;
    }

    // =============================== Utilidades ===============================

    static Vector3 Plano(Vector3 v) { v.y = 0f; return v; }

    Vector3 DelanteDelJugador(float metros)
    {
        var j = partida.Jugador;
        if (j == null) return transform.position;
        Vector3 f = Plano(j.forward);
        if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
        Vector3 p = j.position + f.normalized * metros;
        if (NavMesh.SamplePosition(p, out NavMeshHit hit, 2f, NavMesh.AllAreas)) p = hit.position;
        return p;
    }

    Vector3 PuestoCercano(out Vector3 lado)
    {
        var fila = partida.fila;
        var j = partida.Jugador;
        lado = fila != null ? fila.LadoPlazoleta : Vector3.back;
        if (fila == null || j == null) return j != null ? j.position : transform.position;
        int mejor = 0;
        float d = float.MaxValue;
        for (int i = 0; i < fila.Cantidad; i++)
        {
            float di = Plano(fila.Posicion(i) - j.position).sqrMagnitude;
            if (di < d) { d = di; mejor = i; }
        }
        lado = fila.LadoEn(mejor);
        return fila.Posicion(mejor);
    }

    // =============================== Modelos 3D (Saldaña) ===============================
    // La figura provisional (cápsula o caja) deja de dibujarse y se pone el modelo: el carrito de
    // tintos, el policía (vigilante) o un clon del protagonista (chismoso). El letrero se sube para
    // que quede por encima del modelo. Si el modelo no está, se queda la figura.

    // Mirando hacia el jugador.
    float GiroHaciaJugador(Vector3 pos)
    {
        var j = partida.Jugador;
        if (j == null) return 0f;
        Vector3 d = Plano(j.position - pos);
        return d.sqrMagnitude > 0.01f ? Quaternion.LookRotation(d).eulerAngles.y : 0f;
    }

    void Vestir(GameObject figura, string recurso, Vector3 pies, float alto, float alturaLetrero)
    {
        var m = DecoracionPlazoleta.Modelo(recurso, pies, alto, GiroHaciaJugador(pies), figura.transform);
        if (m == null) return;
        OcultarFigura(figura, pies, alturaLetrero);
    }

    void VestirChismoso(GameObject figura, Vector3 pies) =>
        VestirPersona(figura, pies, "Jugador/Mixamo/Protagonista", Resources.Load<Texture2D>("Jugador/ModeloJugador_Albedo"),
            "Jugador/Mixamo/Quieto", "Chismoso");

    // Una persona animada (modelo con esqueleto + animación en bucle) en lugar de la figura.
    void VestirPersona(GameObject figura, Vector3 pies, string recurso, Texture2D textura, string animacion, string nombre)
    {
        var prefab = Resources.Load<GameObject>(recurso);
        if (prefab == null) return;
        var go = Instantiate(prefab);
        go.name = nombre + " (modelo)";
        foreach (var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) { Destroy(go); return; }
        go.transform.rotation = Quaternion.Euler(0f, GiroHaciaJugador(pies), 0f);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        go.transform.localScale *= 1.75f / Mathf.Max(0.01f, b.size.y);
        b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        go.transform.position += pies - new Vector3(b.center.x, b.min.y, b.center.z);
        // Mismo material que el protagonista (ModeloJugador).
        var mat = EstiloVisual.MaterialPersonaje(textura, nombre);
        foreach (var r in rs)
        {
            if (mat != null) r.sharedMaterial = mat;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
        }
        AnimationClip quieto = null;
        foreach (var c in Resources.LoadAll<AnimationClip>(animacion))
            if (c != null && !c.name.StartsWith("__preview__")) { quieto = c; break; }
        if (quieto != null) go.AddComponent<AnimarEnBucle>().Iniciar(quieto);
        go.transform.SetParent(figura.transform, true);
        OcultarFigura(figura, pies, 2.25f);
    }

    static void OcultarFigura(GameObject figura, Vector3 pies, float alturaLetrero)
    {
        if (figura.TryGetComponent(out Renderer r)) r.enabled = false;
        var letrero = figura.transform.Find("Letrero");
        if (letrero != null) letrero.position = pies + Vector3.up * alturaLetrero;
    }

    // Figura provisional (primitiva) con su letrero encima, del mismo estilo que los estudiantes.
    static GameObject Figura(string nombre, PrimitiveType forma, Vector3 pies, Vector3 escala, Color color, string letrero)
    {
        var go = GameObject.CreatePrimitive(forma);
        go.name = $"Aliado: {nombre}";
        Destroy(go.GetComponent<Collider>());   // las herramientas no lo alcanzan
        float mitad = forma == PrimitiveType.Capsule ? escala.y : escala.y * 0.5f;
        go.transform.position = pies + Vector3.up * mitad;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().sharedMaterial = EstiloVisual.MaterialColor(color) ?? MaterialDe(color, false);

        var t = new GameObject("Letrero").AddComponent<TextMesh>();
        t.transform.SetParent(go.transform, false);
        t.transform.position = pies + Vector3.up * (mitad * 2f + 0.5f);
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.GetComponent<MeshRenderer>().sharedMaterial = t.font.material;
        t.text = letrero;
        t.anchor = TextAnchor.LowerCenter;
        t.alignment = TextAlignment.Center;
        t.fontSize = 48;
        t.characterSize = 0.07f;
        t.fontStyle = FontStyle.Bold;
        t.color = color * 1.3f;
        var cam = Camera.main;
        if (cam != null) t.transform.rotation = cam.transform.rotation;   // la cámara isométrica no gira
        return go;
    }

    // Círculo en el piso con el radio de efecto.
    static void Anillo(Transform padre, Vector3 pies, float radio, Color color)
    {
        const int n = 48;
        var lr = new GameObject("Radio").AddComponent<LineRenderer>();
        lr.transform.SetParent(padre, false);
        lr.useWorldSpace = true;
        lr.loop = true;
        lr.positionCount = n;
        Vector3 centro = pies + Vector3.up * 0.05f;
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            lr.SetPosition(i, centro + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radio);
        }
        lr.widthMultiplier = 0.07f;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.sharedMaterial = MaterialDe(color, true);
    }

    static Material MaterialDe(Color color, bool unlit)
    {
        if (materiales.TryGetValue(color, out var m) && m != null) return m;
        var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        m = new Material(shader) { name = "Aliado (auto)" };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        materiales[color] = m;
        return m;
    }
}
