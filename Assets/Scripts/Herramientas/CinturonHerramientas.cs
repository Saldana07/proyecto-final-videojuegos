using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// Las herramientas que lleva el protagonista en la partida (máximo 3, GDD 8).
// Teclas 1–5 eligen la ranura, la rueda del mouse pasa a la siguiente/anterior
// y el clic izquierdo usa la herramienta actual hacia donde apunta el IApuntadorJugador.
// Manos libres (Indice = -1): se empieza así; la misma tecla otra vez guarda la herramienta
// y la rueda también pasa por "nada". Sin herramienta el clic no hace nada y el jugador
// mira hacia donde camina en vez de al cursor.
// El clic derecho pone conos (si están en el cinturón) sin cambiar de ranura.
// Corre antes que el movimiento del jugador: así el clic que empieza la partida no dispara.
[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(EntradaJugador))]
public class CinturonHerramientas : MonoBehaviour
{
    public const int MaximoPorPartida = 3;

    [Tooltip("Si queda vacío se toman las herramientas hijas del jugador, en orden.")]
    [SerializeField] List<Herramienta> herramientas = new();

    public IReadOnlyList<Herramienta> Herramientas => herramientas;
    public int Indice { get; private set; } = -1;
    public Herramienta Actual => Indice >= 0 && Indice < herramientas.Count ? herramientas[Indice] : null;

    // Para el HUD de Héctor: ranura elegida y resultado de cada clic.
    public event Action<int, Herramienta> Cambiada;
    public event Action<Herramienta, bool> UsoIntentado;

    EntradaJugador entrada;
    IApuntadorJugador apuntador;

    void Awake()
    {
        entrada = GetComponent<EntradaJugador>();
        apuntador = GetComponent<IApuntadorJugador>();
        if (apuntador == null)
            Debug.LogError("CinturonHerramientas necesita un IApuntadorJugador (p. ej. JugadorIsometrico) en el jugador.", this);
        herramientas.RemoveAll(h => h == null);
        if (herramientas.Count == 0) herramientas.AddRange(GetComponentsInChildren<Herramienta>());
        // Puede traer más de 3: SeleccionHerramientas deja solo las elegidas al empezar (Equipar).
    }

    void Start() => Cambiada?.Invoke(Indice, Actual);   // empieza con las manos libres

    void Update()
    {
        for (int i = 0; i < entrada.Ranuras.Length; i++)
            if (entrada.Ranuras[i].WasPressedThisFrame())
            {
                if (i == Indice) Guardar();   // la misma tecla otra vez: manos libres
                else Seleccionar(i);
            }

        float rueda = entrada.Rueda.ReadValue<float>();
        if (rueda > 0.01f) Ciclar(-1);
        else if (rueda < -0.01f) Ciclar(+1);

        if (entrada.Usar.WasPressedThisFrame() && !PunteroSobreUI()) Usar();
        // Clic derecho: conos sobre el hueco bajo el mouse, sin cambiar de herramienta.
        if (entrada.Secundario.WasPressedThisFrame() && !PunteroSobreUI()) Usar(Buscar(TipoHerramienta.Conos));
    }

    public bool Usar() => Usar(Actual);

    public bool Usar(Herramienta h)
    {
        if (h == null || apuntador == null || !apuntador.PuedeUsarHerramientas) return false;
        bool ok = h.IntentarUsar(apuntador.OrigenHerramientas, apuntador.DireccionApuntado, gameObject);
        UsoIntentado?.Invoke(h, ok);
        return ok;
    }

    public void Seleccionar(int indice)
    {
        if (indice < 0 || indice >= herramientas.Count || indice == Indice) return;
        Indice = indice;
        Cambiada?.Invoke(Indice, Actual);
    }

    // Guarda la herramienta: manos libres.
    public void Guardar()
    {
        if (Indice == -1) return;
        Indice = -1;
        Cambiada?.Invoke(Indice, null);
    }

    // La rueda recorre "manos libres" y las ranuras: -1, 0, 1, 2, -1...
    public void Ciclar(int paso)
    {
        if (herramientas.Count == 0) return;
        int n = herramientas.Count + 1;
        int siguiente = ((Indice + 1 + paso) % n + n) % n - 1;
        if (siguiente < 0) Guardar();
        else Seleccionar(siguiente);
    }

    // Antes de la partida: reemplaza las herramientas (selección de 3 del GDD 8).
    public void Equipar(IEnumerable<Herramienta> nuevas)
    {
        herramientas.Clear();
        foreach (var h in nuevas)
            if (h != null && herramientas.Count < MaximoPorPartida) herramientas.Add(h);
        Indice = -1;
        Cambiada?.Invoke(Indice, null);   // la partida empieza con las manos libres
    }

    public Herramienta Buscar(TipoHerramienta tipo) => herramientas.Find(h => h != null && h.datos != null && h.Tipo == tipo);

    static bool PunteroSobreUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
}
