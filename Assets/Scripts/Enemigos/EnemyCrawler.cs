using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemyCrawler : MonoBehaviour
{
    public float velocidad = 2.6f;
    public float velocidadPatrulla = 1.9f;
    public float distanciaDeteccion = 14f;
    public Transform jugador;

    [Header("Evitar agujeros y patrulla")]
    [Tooltip("Distancia hacia delante donde comprueba que sigue habiendo suelo antes de avanzar.")]
    public float distanciaDeteccionBorde = 1.15f;

    [Header("Rotación visual")]
    public Transform modeloVisual;
    public float anguloDerecha = 90f;
    public float anguloIzquierda = -90f;
    public float velocidadRotacion = 12f;

    private Rigidbody rb;
    private float direccionActual = -1f;
    private float direccionPatrulla = 1f;
    private float finBloqueoEmpuje = 0f;

    public void AplicarEmpuje(float direccionX, float fuerzaHorizontal = 6f, float fuerzaVertical = 2.5f, float duracionBloqueo = 0.22f)
    {
        if (rb == null) return;
        float dir = direccionX >= 0f ? 1f : -1f;

        if (!HaySueloEnDireccion(dir, distanciaDeteccionBorde + 0.5f))
        {
            rb.linearVelocity = new Vector3(0f, fuerzaVertical * 0.5f, 0f);
            finBloqueoEmpuje = Mathf.Max(finBloqueoEmpuje, Time.time + duracionBloqueo);
            return;
        }

        finBloqueoEmpuje = Mathf.Max(finBloqueoEmpuje, Time.time + duracionBloqueo);
        rb.linearVelocity = new Vector3(dir * fuerzaHorizontal, fuerzaVertical, 0f);
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

        if (modeloVisual == null && transform.childCount > 0)
        {
            modeloVisual = transform.GetChild(0);
        }

        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }
    }

    void Update()
    {
        if (modeloVisual == null) return;

        float anguloObjetivo = direccionActual >= 0f ? anguloDerecha : anguloIzquierda;
        Quaternion rotObjetivo = Quaternion.Euler(0f, anguloObjetivo, 0f);
        modeloVisual.localRotation = Quaternion.Slerp(
            modeloVisual.localRotation,
            rotObjetivo,
            velocidadRotacion * Time.deltaTime
        );
    }

    void FixedUpdate()
    {
        if (Time.time < finBloqueoEmpuje)
        {
            if (Mathf.Abs(rb.linearVelocity.x) > 0.1f && !HaySueloEnDireccion(Mathf.Sign(rb.linearVelocity.x), distanciaDeteccionBorde))
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            }
            return;
        }

        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }

        // Comprobar si el jugador está cerca Y en el mismo tramo (sin agujero entre ambos)
        bool puedePerseguir = false;
        float dirJugador = 0f;
        if (jugador != null)
        {
            float diferenciaX = jugador.position.x - transform.position.x;
            float distAbs = Mathf.Abs(diferenciaX);
            if (distAbs <= distanciaDeteccion && distAbs >= 0.2f)
            {
                dirJugador = Mathf.Sign(diferenciaX);
                if (HaySueloEnDireccion(dirJugador, distanciaDeteccionBorde) && !HayAgujeroHastaJugador(diferenciaX))
                {
                    puedePerseguir = true;
                }
            }
        }

        if (puedePerseguir)
        {
            direccionActual = dirJugador;
            rb.linearVelocity = new Vector3(dirJugador * velocidad, rb.linearVelocity.y, 0f);
        }
        else
        {
            // Patrullar continuamente su tramo seguro dando la vuelta al llegar a cualquier borde o pared
            if (!HaySueloEnDireccion(direccionPatrulla, distanciaDeteccionBorde) || HayParedEnDireccion(direccionPatrulla))
            {
                direccionPatrulla = -direccionPatrulla;
            }

            if (!HaySueloEnDireccion(direccionPatrulla, distanciaDeteccionBorde))
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                return;
            }

            direccionActual = direccionPatrulla;
            rb.linearVelocity = new Vector3(direccionPatrulla * velocidadPatrulla, rb.linearVelocity.y, 0f);
        }
    }

    bool HayAgujeroHastaJugador(float diferenciaX)
    {
        float dist = Mathf.Min(Mathf.Abs(diferenciaX), distanciaDeteccion);
        float dir = Mathf.Sign(diferenciaX);
        int pasos = Mathf.Clamp(Mathf.CeilToInt(dist / 1.5f), 1, 10);
        for (int i = 1; i <= pasos; i++)
        {
            float d = (dist * i) / pasos;
            if (!HaySueloEnDireccion(dir, d)) return true;
        }
        return false;
    }

    bool HaySueloEnDireccion(float dirX, float alcanceX)
    {
        Vector3 origen = new Vector3(transform.position.x + dirX * alcanceX, transform.position.y + 0.8f, transform.position.z);
        RaycastHit[] hits = Physics.RaycastAll(origen, Vector3.down, 3.0f);
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider != null && (hit.collider.CompareTag("Suelo") || hit.collider.gameObject.name.StartsWith("Suelo")))
            {
                return true;
            }
        }
        return false;
    }

    bool HayParedEnDireccion(float dirX)
    {
        Vector3 origen = new Vector3(transform.position.x, transform.position.y + 0.6f, transform.position.z);
        RaycastHit[] hits = Physics.RaycastAll(origen, Vector3.right * dirX, 1.0f);
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider != null && hit.collider.gameObject.name.StartsWith("Limite"))
            {
                return true;
            }
        }
        return false;
    }
}
