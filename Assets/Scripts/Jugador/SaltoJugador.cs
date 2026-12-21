using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class SaltoJugador : MonoBehaviour
{
    [Header("Configuración de salto")]
    public float fuerzaSalto = 7.5f;
    public int maxSaltos = 2;

    public bool EstaEnSuelo { get; private set; } = true;

    private Rigidbody rb;
    private Animator anim;
    private AudioJugador audioJugador;
    private int contadorSaltos = 0;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        audioJugador = GetComponent<AudioJugador>();
    }

    void Start()
    {
        foreach (Animator a in GetComponentsInChildren<Animator>(true))
        {
            if (a != null && a.runtimeAnimatorController != null)
            {
                anim = a;
                break;
            }
        }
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
        bool estabaEnSuelo = EstaEnSuelo;

        Vector3 vel = rb.linearVelocity;
        vel.y = fuerzaSalto;
        vel.z = 0f;
        rb.linearVelocity = vel;

        contadorSaltos++;
        EstaEnSuelo = false;

        if (audioJugador == null) audioJugador = GetComponent<AudioJugador>();
        audioJugador?.ReproducirSalto(esDobleSalto: !estabaEnSuelo || contadorSaltos > 1);

        if (anim != null)
        {
            anim.SetBool("EnAire", true);
            if (!estabaEnSuelo)
            {
                anim.ResetTrigger("Saltar");
                anim.SetTrigger("Saltar");
            }
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        ComprobarSuelo(collision);
    }

    void OnCollisionStay(Collision collision)
    {
        ComprobarSuelo(collision);
    }

    void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Suelo") || collision.gameObject.name == "Suelo")
        {
            EstaEnSuelo = false;
        }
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
                EstaEnSuelo = true;
                break;
            }
        }
    }
}
