using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemyCrawler : MonoBehaviour
{
    public float velocidad = 2.5f;
    public float distanciaDeteccion = 25f;
    public Transform jugador;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }
    }

    void FixedUpdate()
    {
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

        rb.linearVelocity = new Vector3(
            direccion * velocidad,
            rb.linearVelocity.y,
            0f
        );
    }
}
