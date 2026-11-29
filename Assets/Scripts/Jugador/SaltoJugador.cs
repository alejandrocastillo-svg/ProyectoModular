using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class SaltoJugador : MonoBehaviour
{
    [Header("Configuración de salto")]
    public float fuerzaSalto = 7.5f;
    public int maxSaltos = 2;

    private Rigidbody rb;
    private int contadorSaltos = 0;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (contadorSaltos < maxSaltos)
            {
                EjecutarSalto();
            }
        }
    }

    void EjecutarSalto()
    {
        // Reiniciar la velocidad vertical antes de saltar garantiza que el primer
        // y el segundo salto alcancen exactamente la misma altura sin importar el timing.
        Vector3 vel = rb.linearVelocity;
        vel.y = fuerzaSalto;
        vel.z = 0f;
        rb.linearVelocity = vel;

        contadorSaltos++;
    }

    void OnCollisionEnter(Collision collision)
    {
        ComprobarSuelo(collision);
    }

    void OnCollisionStay(Collision collision)
    {
        ComprobarSuelo(collision);
    }

    void ComprobarSuelo(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Suelo") && collision.gameObject.name != "Suelo")
        {
            return;
        }

        foreach (ContactPoint contacto in collision.contacts)
        {
            if (contacto.normal.y > 0.5f && rb.linearVelocity.y <= 0.1f)
            {
                contadorSaltos = 0;
                break;
            }
        }
    }
}
