using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// La fila del restaurante (GDD 4.1). Dueño: Saldaña.
// Lista de puestos frente a la puerta, en línea recta o en L. Un hueco = puesto vacío con alguien
// detrás: es lo que buscan los colados. Cada cierto tiempo alguien va al baño (hueco temporal) o
// se cansa y se va; si un hueco queda solo mucho rato, la fila se compacta y lo cierra.
// Los que se cuelan con cómplice o en grupo no usan huecos: empujan la fila hacia atrás.
public class Fila : MonoBehaviour
{
    public static Fila Instancia { get; private set; }

    [Header("Forma (GDD 4.1)")]
    public int cantidadPuestos = 20;
    [Tooltip("Metros entre un puesto y el siguiente.")]
    public float separacion = 1.3f;
    [Tooltip("Hacia dónde crece la fila desde el primer puesto (el frente, junto a la puerta).")]
    public Vector3 direccion = Vector3.right;
    [Tooltip("Lado por donde llegan los colados (la plazoleta).")]
    public Vector3 ladoPlazoleta = Vector3.back;
    [Tooltip("Puestos del primer tramo antes de doblar (fila en L). 0 = fila recta.")]
    public int puestosAntesDelGiro = 0;
    [Tooltip("Hacia dónde sigue la fila después del giro.")]
    public Vector3 direccionGiro = Vector3.forward;
    [Tooltip("Puesto reservado del protagonista (0 = el primero). Los de adelante son la zona caliente.")]
    public int puestoJugador = 10;

    [Header("Al empezar")]
    public Estudiante prefabEstudiante;
    public ConfigEstudiantes config;
    [Tooltip("Cuántos puestos arrancan ocupados por inocentes, desde el frente.")]
    public int ocupadosAlEmpezar = 14;
    [Tooltip("Puestos que arrancan vacíos: los primeros huecos.")]
    public int[] huecosIniciales = { 6 };

    [Header("Huecos temporales")]
    public Transform puntoBano;
    [Tooltip("Cada cuántos segundos (mín, máx) alguien deja su puesto.")]
    public Vector2 intervaloHuecos = new Vector2(10f, 18f);
    public float segundosEnBano = 6f;
    [Tooltip("Probabilidad de que el que sale se vaya para siempre en vez de ir al baño.")]
    [Range(0f, 1f)] public float probabilidadAbandono = 0.3f;
    [Tooltip("Segundos que un hueco sin dueño queda abierto antes de que la fila se compacte.")]
    public float segundosAntesDeCompactar = 10f;

    [Header("Marcadores")]
    [Tooltip("Material del disco que marca los huecos (GDD 4.1: los huecos son visibles).")]
    public Material materialHueco;

    class Puesto
    {
        public Vector3 pos;
        public Estudiante ocupante;   // quien está parado ahí
        public Estudiante reserva;    // quien va camino a ocuparlo
        public Estudiante ausente;    // su dueño fue al baño
        public float vacioDesde = -1f;
        public float bloqueadoHasta;  // conos de Carlos: ningún colado lo puede reservar
        public GameObject marcador;
    }

    readonly List<Puesto> puestos = new List<Puesto>();
    readonly List<Estudiante> candidatos = new List<Estudiante>();
    readonly List<int> indices = new List<int>();

    public int Cantidad => puestos.Count;
    public Vector3 Direccion => Plano(direccion, Vector3.right);
    public Vector3 LadoPlazoleta => Plano(ladoPlazoleta, Vector3.back);

    void Awake()
    {
        Instancia = this;
        for (int i = 0; i < Mathf.Max(1, cantidadPuestos); i++)
        {
            var p = new Puesto { pos = PosicionTeorica(i) };
            if (materialHueco != null)
            {
                var m = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                m.name = $"Hueco {i + 1}";
                Destroy(m.GetComponent<Collider>());
                m.transform.SetParent(transform, true);
                m.transform.position = p.pos + Vector3.up * 0.03f;
                m.transform.localScale = new Vector3(0.9f, 0.01f, 0.9f);
                m.GetComponent<Renderer>().sharedMaterial = materialHueco;
                m.SetActive(false);
                p.marcador = m;
            }
            puestos.Add(p);
        }
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    void Start()
    {
        int n = Mathf.Min(ocupadosAlEmpezar, puestos.Count);
        for (int i = 0; i < n; i++)
        {
            if (System.Array.IndexOf(huecosIniciales, i) >= 0)
            {
                puestos[i].vacioDesde = Time.time;
                continue;
            }
            if (prefabEstudiante == null) break;
            var e = Instantiate(prefabEstudiante, puestos[i].pos, Quaternion.LookRotation(-DireccionEn(i)), transform);
            e.name = $"En fila {i + 1}";
            e.config = config;
            e.ColocarEnFila(i);
        }
        StartCoroutine(RutinaHuecos());
    }

    void Update()
    {
        int ultimo = UltimoOcupado();
        for (int i = 0; i < puestos.Count; i++)
        {
            var p = puestos[i];
            bool vacio = p.ocupante == null && i < ultimo;
            if (p.marcador != null && p.marcador.activeSelf != vacio) p.marcador.SetActive(vacio);
        }
        for (int i = 0; i < ultimo; i++)
        {
            var p = puestos[i];
            if (p.ocupante == null && p.reserva == null && p.ausente == null && p.vacioDesde >= 0f && !Bloqueado(i) &&
                Time.time - p.vacioDesde > segundosAntesDeCompactar)
            {
                Compactar(i);
                break;
            }
        }
    }

    // =============================== Lo que usan los estudiantes ===============================

    public Vector3 Posicion(int i) => puestos[Mathf.Clamp(i, 0, puestos.Count - 1)].pos;
    public bool EsZonaCaliente(int i) => i >= 0 && i < puestoJugador;
    public bool EsHueco(int i) =>
        i >= 0 && i < puestos.Count && puestos[i].ocupante == null && puestos[i].reserva == null && i < UltimoOcupado();

    // Hacia dónde avanza la fila en el puesto i (cambia después del giro de la L).
    public Vector3 DireccionEn(int i) =>
        puestosAntesDelGiro > 0 && i >= puestosAntesDelGiro ? Plano(direccionGiro, Vector3.forward) : Direccion;

    // Lado por donde se acercan los colados en el puesto i (el mismo lado de la fila en los dos tramos).
    public Vector3 LadoEn(int i)
    {
        float giro = Vector3.SignedAngle(Direccion, LadoPlazoleta, Vector3.up);
        return Quaternion.AngleAxis(giro, Vector3.up) * DireccionEn(i);
    }

    // Conos y cinta (Carlos, GDD 8): el hueco queda cerrado para los colados unos segundos.
    // El dueño que vuelve del baño sí puede entrar (Regresar no lo mira).
    public bool Bloqueado(int i) => i >= 0 && i < puestos.Count && Time.time < puestos[i].bloqueadoHasta;

    // Se pueden poner conos en un hueco aunque un colado ya lo haya apartado: ese colado
    // se topa con los conos (Salud no alcanza a frenar y sale expulsado; el resto desiste).
    public bool BloquearPuesto(int i, float segundos)
    {
        if (!HuecoParaConos(i)) return false;
        var p = puestos[i];
        p.bloqueadoHasta = Time.time + segundos;
        if (p.reserva != null && !p.reserva.EsInocente) p.reserva.TopaConConos();
        return true;
    }

    bool HuecoParaConos(int i) =>
        i >= 0 && i < puestos.Count && puestos[i].ocupante == null && !Bloqueado(i) &&
        (puestos[i].reserva == null || !puestos[i].reserva.EsInocente) && i < UltimoOcupado();

    // El hueco libre (sin bloquear) más cercano a un punto, o -1 si no hay ninguno a menos de radioMax.
    public int HuecoMasCercano(Vector3 punto, float radioMax)
    {
        int mejor = -1;
        float mejorDist = radioMax * radioMax;
        for (int i = 0; i < puestos.Count; i++)
        {
            if (!HuecoParaConos(i)) continue;
            Vector3 d = puestos[i].pos - punto;
            d.y = 0f;
            if (d.sqrMagnitude <= mejorDist) { mejorDist = d.sqrMagnitude; mejor = i; }
        }
        return mejor;
    }

    // El colado elige el hueco libre más cercano y lo aparta. -1 = no hay huecos.
    public int ReservarHueco(Estudiante e, Vector3 desde)
    {
        int mejor = -1;
        float mejorDist = float.MaxValue;
        int ultimo = UltimoOcupado();
        for (int i = 0; i < ultimo; i++)
        {
            var p = puestos[i];
            if (p.ocupante != null || p.reserva != null || Bloqueado(i)) continue;
            float d = (p.pos - desde).sqrMagnitude;
            if (d < mejorDist) { mejorDist = d; mejor = i; }
        }
        if (mejor >= 0) puestos[mejor].reserva = e;
        return mejor;
    }

    // El que llega legal va al final. -1 = la fila está llena.
    public int ReservarFinal(Estudiante e)
    {
        int i = UltimoOcupado() + 1;
        if (i >= puestos.Count) return -1;
        puestos[i].reserva = e;
        return i;
    }

    public void Ocupar(int i, Estudiante e)
    {
        var p = puestos[i];
        p.ocupante = e;
        if (p.reserva == e) p.reserva = null;
        if (p.ausente == e) p.ausente = null;
        p.vacioDesde = -1f;
        p.bloqueadoHasta = 0f; // alguien ocupó el puesto: se quitan los conos
    }

    public void Liberar(Estudiante e)
    {
        foreach (var p in puestos)
        {
            if (p.ocupante == e) { p.ocupante = null; p.vacioDesde = Time.time; }
            if (p.reserva == e) { p.reserva = null; p.vacioDesde = Time.time; }
            if (p.ausente == e) p.ausente = null;
        }
    }

    public void SalirTemporal(Estudiante e, int i)
    {
        var p = puestos[i];
        if (p.ocupante == e) p.ocupante = null;
        p.ausente = e;
        p.vacioDesde = Time.time;
    }

    // Vuelve del baño: su puesto si sigue libre; si un colado se lo quitó, el final.
    public int Regresar(Estudiante e, int i)
    {
        var p = puestos[Mathf.Clamp(i, 0, puestos.Count - 1)];
        if (p.ausente == e) p.ausente = null;
        if (p.ocupante == null && p.reserva == null)
        {
            p.reserva = e;
            return puestos.IndexOf(p);
        }
        return ReservarFinal(e);
    }

    // Un punto en la plazoleta, frente a la fila, para dar vueltas antes de colarse.
    public Vector3 PuntoMerodeo()
    {
        int ultimo = Mathf.Max(0, UltimoOcupado());
        int i = Random.Range(0, ultimo + 1);
        return Posicion(i) + LadoEn(i) * Random.Range(3f, 6f) + DireccionEn(i) * Random.Range(-2f, 2f);
    }

    // Donde el primíparo se queda dudando (GDD 4.3): cerca de un hueco, como haría un colado.
    public Vector3 PuntoDuda()
    {
        indices.Clear();
        int ultimo = UltimoOcupado();
        for (int i = 0; i < ultimo; i++)
            if (puestos[i].ocupante == null) indices.Add(i);
        int k = indices.Count > 0 ? indices[Random.Range(0, indices.Count)] : Random.Range(0, Mathf.Max(1, ultimo));
        return Posicion(k) + LadoEn(k) * 2f;
    }

    // Modo cómplice (GDD 7.1): alguien que ya está en la fila le "guarda" el puesto al colado.
    public Estudiante BuscarComplice(Estudiante colado)
    {
        candidatos.Clear();
        int ultimo = UltimoOcupado();
        for (int i = 0; i < ultimo; i++) // nunca el último: el colado se mete detrás de él
        {
            var o = puestos[i].ocupante;
            if (o != null && o != colado && o.EsInocente && o.Estado == EstadoEstudiante.Asegurado && o.Trato == null)
                candidatos.Add(o);
        }
        return candidatos.Count > 0 ? candidatos[Random.Range(0, candidatos.Count)] : null;
    }

    // Abre un puesto justo detrás del puesto i corriendo un lugar hacia atrás a todos los de
    // atrás (el colado empuja la fila). Devuelve el puesto nuevo, ya apartado para e, o -1 si
    // la fila está llena.
    public int InsertarDetras(int i, Estudiante e)
    {
        int destino = Mathf.Max(0, i + 1);
        if (destino >= puestos.Count) return -1;
        var cola = puestos[puestos.Count - 1];
        if (cola.ocupante != null || cola.reserva != null || cola.ausente != null) return -1;
        for (int j = puestos.Count - 1; j > destino; j--) MoverContenido(j - 1, j);
        var d = puestos[destino];
        d.ocupante = null;
        d.reserva = e;
        d.ausente = null;
        d.vacioDesde = -1f;
        d.bloqueadoHasta = 0f;
        return destino;
    }

    // Deportes (GDD 7.2): el primero que termina se queda con el hueco del grupo y los demás
    // se meten apretados detrás del último que entró.
    public int EntrarEnGrupo(GrupoColado g, Estudiante e)
    {
        int p;
        if (g.ultimoEntrado == null || g.ultimoEntrado.Puesto < 0)
        {
            int b = Mathf.Clamp(g.puestoBase, 0, puestos.Count - 1);
            var pb = puestos[b];
            bool libre = pb.ocupante == null && (pb.reserva == null || pb.reserva == e || pb.reserva.Grupo == g);
            if (libre) { pb.reserva = e; p = b; }
            else p = InsertarDetras(b, e); // alguien les ganó el hueco: se aprietan detrás
        }
        else p = InsertarDetras(g.ultimoEntrado.Puesto, e);
        if (p >= 0) g.ultimoEntrado = e;
        return p;
    }

    // =============================== Interno ===============================

    int UltimoOcupado()
    {
        for (int i = puestos.Count - 1; i >= 0; i--)
        {
            var p = puestos[i];
            if (p.ocupante != null || p.reserva != null || p.ausente != null) return i;
        }
        return -1;
    }

    // Pasa todo lo del puesto 'desde' al puesto 'hacia' y avisa a los estudiantes afectados.
    void MoverContenido(int desde, int hacia)
    {
        var a = puestos[desde];
        var b = puestos[hacia];
        b.ocupante = a.ocupante;
        b.reserva = a.reserva;
        b.ausente = a.ausente;
        b.vacioDesde = a.vacioDesde;
        b.bloqueadoHasta = a.bloqueadoHasta;
        if (b.ocupante != null) b.ocupante.MoverAPuesto(hacia);
        if (b.reserva != null) b.reserva.CambiarPuesto(hacia);
        if (b.ausente != null) b.ausente.CambiarPuestoPropio(hacia);
    }

    void Compactar(int hueco)
    {
        // Si alguien de atrás va en camino o está en el baño, se espera para no moverle el puesto.
        for (int j = hueco + 1; j < puestos.Count; j++)
        {
            if (puestos[j].reserva != null || puestos[j].ausente != null)
            {
                puestos[hueco].vacioDesde = Time.time;
                return;
            }
        }
        for (int j = hueco; j < puestos.Count - 1; j++)
        {
            var siguiente = puestos[j + 1].ocupante;
            puestos[j].ocupante = siguiente;
            puestos[j].vacioDesde = siguiente == null ? Time.time : -1f;
            if (siguiente != null) siguiente.MoverAPuesto(j);
        }
        var ultimo = puestos[puestos.Count - 1];
        ultimo.ocupante = null;
        ultimo.vacioDesde = -1f;
    }

    IEnumerator RutinaHuecos()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(intervaloHuecos.x, intervaloHuecos.y));
            int ultimo = UltimoOcupado();
            candidatos.Clear();
            for (int i = 0; i < ultimo; i++)
            {
                var o = puestos[i].ocupante;
                if (o != null && o.EsInocente && o.Estado == EstadoEstudiante.Asegurado && o.Trato == null) candidatos.Add(o);
            }
            if (candidatos.Count == 0) continue;
            var elegido = candidatos[Random.Range(0, candidatos.Count)];
            if (Random.value < probabilidadAbandono) elegido.Abandonar();
            else elegido.IrAlBano(puntoBano != null ? puntoBano.position : transform.position + LadoPlazoleta * 8f, segundosEnBano);
        }
    }

    Vector3 PosicionTeorica(int i)
    {
        if (puestosAntesDelGiro <= 0 || i < puestosAntesDelGiro)
            return transform.position + Direccion * separacion * i;
        Vector3 esquina = transform.position + Direccion * separacion * (puestosAntesDelGiro - 1);
        return esquina + Plano(direccionGiro, Vector3.forward) * separacion * (i - puestosAntesDelGiro + 1);
    }

    static Vector3 Plano(Vector3 v, Vector3 siNo)
    {
        v.y = 0f;
        return v.sqrMagnitude > 1e-4f ? v.normalized : siNo;
    }

    void OnDrawGizmos()
    {
        for (int i = 0; i < cantidadPuestos; i++)
        {
            Gizmos.color = i < puestoJugador ? new Color(1f, 0.3f, 0.2f) : Color.white;
            Gizmos.DrawWireSphere(PosicionTeorica(i) + Vector3.up * 0.9f, 0.35f);
        }
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(PosicionTeorica(0), PosicionTeorica(0) + LadoPlazoleta * 3f);
    }
}
