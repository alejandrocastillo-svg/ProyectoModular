using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemyCrawler : MonoBehaviour
{
    public float velocidad = 2.5f;
    public float distanciaDeteccion = 25f;
    public Transform jugador;

    [Header("Rotación visual")]
    public Transform modeloVisual;
    public float anguloDerecha = 90f;
    public float anguloIzquierda = -90f;
    public float velocidadRotacion = 12f;

    private Rigidbody rb;
    private float direccionActual = -1f;
    private float finBloqueoEmpuje = 0f;

    public void AplicarEmpuje(float direccionX, float fuerzaHorizontal = 6f, float fuerzaVertical = 2.5f, float duracionBloqueo = 0.22f)
    {
        if (rb == null) return;
        float dir = direccionX >= 0f ? 1f : -1f;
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
            return;
        }

        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
            else return;
        }

        float diferenciaX = jugador.position.x - transform.position.x;

        if (Mathf.Abs(diferenciaX) > distanciaDeteccion || Mathf.Abs(diferenciaX) < 0.15f)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        float direccion = Mathf.Sign(diferenciaX);
        direccionActual = direccion;

        rb.linearVelocity = new Vector3(
            direccion * velocidad,
            rb.linearVelocity.y,
            0f
        );
    }
}
