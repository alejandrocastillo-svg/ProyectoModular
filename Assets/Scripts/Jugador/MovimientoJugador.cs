using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class MovimientoJugador : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidadMovimiento = 7f;

    [Header("Rotación visual")]
    [Tooltip("Transform del modelo 3D hijo. Si se deja vacío, se busca automáticamente el hijo con Animator.")]
    public Transform modeloVisual;
    public float anguloDerecha = 90f;
    public float anguloIzquierda = -90f;
    public float velocidadRotacion = 18f;

    public float DireccionActual { get; private set; } = 1f;
    public bool EstaCorriendoEnSuelo { get; private set; } = false;

    private Rigidbody rb;
    private SaltoJugador salto;
    private Animator anim;
    private float inputHorizontal = 0f;
    private float finBloqueoEmpuje = 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        salto = GetComponent<SaltoJugador>();
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

        // Material sin fricción para que el jugador nunca se quede enganchado en suspensión
        // al rozar lateralmente los obstáculos de Nivel 1 o las hormigas al saltar/caer.
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            PhysicsMaterial sinFriccion = new PhysicsMaterial("JugadorSinFriccion")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            col.material = sinFriccion;
        }

        if (modeloVisual == null)
        {
            Animator animHijo = GetComponentInChildren<Animator>();
            if (animHijo != null && animHijo.transform != transform)
            {
                modeloVisual = animHijo.transform;
            }
            else if (transform.childCount > 0)
            {
                modeloVisual = transform.GetChild(0);
            }
        }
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

    public void AplicarEmpuje(Vector3 velocidadEmpuje, float duracionBloqueo = 0.28f)
    {
        finBloqueoEmpuje = Mathf.Max(finBloqueoEmpuje, Time.time + duracionBloqueo);
        rb.linearVelocity = new Vector3(velocidadEmpuje.x, velocidadEmpuje.y, 0f);
    }

    void Update()
    {
        inputHorizontal = 0f;

        if (Keyboard.current != null)
        {
            bool izquierda = Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed;
            bool derecha = Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed;

            if (izquierda && !derecha)
            {
                inputHorizontal = -1f;
                DireccionActual = -1f;
            }
            else if (derecha && !izquierda)
            {
                inputHorizontal = 1f;
                DireccionActual = 1f;
            }
        }

        bool enSuelo = salto == null || salto.EstaEnSuelo;
        EstaCorriendoEnSuelo = Mathf.Abs(inputHorizontal) > 0.01f && enSuelo;

        if (anim != null)
        {
            anim.SetBool("Corriendo", EstaCorriendoEnSuelo);
            anim.SetBool("EnAire", !enSuelo);
        }

        ActualizarRotacionVisual();
    }

    void OnDisable()
    {
        EstaCorriendoEnSuelo = false;
    }

    void FixedUpdate()
    {
        if (Time.time < finBloqueoEmpuje)
        {
            return;
        }

        Vector3 vel = rb.linearVelocity;
        vel.x = inputHorizontal * velocidadMovimiento;
        vel.z = 0f;
        rb.linearVelocity = vel;
    }

    void ActualizarRotacionVisual()
    {
        if (modeloVisual == null) return;

        float anguloObjetivo = DireccionActual >= 0f ? anguloDerecha : anguloIzquierda;
        Quaternion rotObjetivo = Quaternion.Euler(0f, anguloObjetivo, 0f);
        modeloVisual.localRotation = Quaternion.Slerp(
            modeloVisual.localRotation,
            rotObjetivo,
            velocidadRotacion * Time.deltaTime
        );
    }
}
