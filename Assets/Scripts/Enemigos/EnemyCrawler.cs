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
    [Tooltip("Segundos mínimos patrullando al chocar con un obstáculo antes de volver a perseguir.")]
    public float tiempoPatrullaTrasObstaculo = 1.5f;
    [Tooltip("Diferencia máxima de altura (Y) para perseguir al jugador; si sube a un obstáculo, la hormiga vuelve a patrullar.")]
    public float maxDiferenciaAlturaPersecucion = 1.6f;

    [Header("Rotación visual")]
    public Transform modeloVisual;
    public float anguloDerecha = 90f;
    public float anguloIzquierda = -90f;
    public float velocidadRotacion = 12f;

    [Header("Animación de caminar")]
    [Tooltip("Activa la animación procedural de caminata para el modelo de hormiga (funciona sin Animator).")]
    public bool activarAnimacionCaminar = true;
    public float frecuenciaPaso = 4.2f;
    public float amplitudBote = 0.09f;
    public float inclinacionCabeceo = 5.5f;
    public float inclinacionBalanceo = 7.5f;
    public float intensidadSquashStretch = 0.045f;

    private Rigidbody rb;
    private Animator animador;
    private float direccionActual = -1f;
    private float direccionPatrulla = 1f;
    private float finBloqueoEmpuje = 0f;
    private float finPausaPersecucion = 0f;
    private float anguloYActual = -90f;
    private float faseCaminar = 0f;
    private float pesoMovimiento = 0f;
    private bool estaPersiguiendo = false;
    private Vector3 posBaseModelo;
    private Vector3 escalaBaseModelo = Vector3.one;
    private bool baseModeloInicializada = false;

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

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            PhysicsMaterial sinFriccion = new PhysicsMaterial("HormigaSinFriccion")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            col.material = sinFriccion;
        }

        if (modeloVisual == null && transform.childCount > 0)
        {
            modeloVisual = transform.GetChild(0);
        }

        if (modeloVisual != null)
        {
            posBaseModelo = modeloVisual.localPosition;
            escalaBaseModelo = modeloVisual.localScale;
            anguloYActual = direccionActual >= 0f ? anguloDerecha : anguloIzquierda;
            baseModeloInicializada = true;
            animador = modeloVisual.GetComponentInChildren<Animator>(true);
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

        if (!baseModeloInicializada)
        {
            posBaseModelo = modeloVisual.localPosition;
            escalaBaseModelo = modeloVisual.localScale;
            baseModeloInicializada = true;
        }

        float anguloObjetivo = direccionActual >= 0f ? anguloDerecha : anguloIzquierda;
        anguloYActual = Mathf.LerpAngle(anguloYActual, anguloObjetivo, velocidadRotacion * Time.deltaTime);

        float velHorizontal = rb != null ? Mathf.Abs(rb.linearVelocity.x) : 0f;
        bool caminando = velHorizontal > 0.12f && Time.time >= finBloqueoEmpuje;

        // Si en el futuro el modelo de la hormiga incluye un AnimatorController, se actualiza automáticamente
        if (animador != null && animador.runtimeAnimatorController != null)
        {
            ActualizarParametrosAnimator(caminando, velHorizontal);
            modeloVisual.localRotation = Quaternion.Euler(0f, anguloYActual, 0f);
            return;
        }

        if (!activarAnimacionCaminar)
        {
            modeloVisual.localRotation = Quaternion.Euler(0f, anguloYActual, 0f);
            return;
        }

        pesoMovimiento = Mathf.MoveTowards(pesoMovimiento, caminando ? 1f : 0f, Time.deltaTime * 8f);

        if (caminando)
        {
            float velocidadCiclo = Mathf.Max(1.4f, velHorizontal) * frecuenciaPaso;
            faseCaminar += Time.deltaTime * velocidadCiclo;
        }

        // Ciclo de caminata de hormiga (bote rítmico, balanceo alterno de patas y leve inclinación al perseguir)
        float bote = Mathf.Abs(Mathf.Sin(faseCaminar)) * amplitudBote * pesoMovimiento;
        float respiracionIdle = Mathf.Sin(Time.time * 2.6f) * 0.015f * (1f - pesoMovimiento);

        float cabeceo = Mathf.Sin(faseCaminar * 2f) * inclinacionCabeceo * pesoMovimiento;
        if (estaPersiguiendo && caminando)
        {
            cabeceo += 5f * pesoMovimiento;
        }
        float balanceo = Mathf.Sin(faseCaminar) * inclinacionBalanceo * pesoMovimiento;

        modeloVisual.localPosition = new Vector3(
            posBaseModelo.x,
            posBaseModelo.y + bote + respiracionIdle,
            posBaseModelo.z
        );

        modeloVisual.localRotation = Quaternion.Euler(cabeceo, anguloYActual, balanceo);

        float squash = Mathf.Sin(faseCaminar * 2f) * intensidadSquashStretch * pesoMovimiento;
        modeloVisual.localScale = new Vector3(
            escalaBaseModelo.x * (1f - squash * 0.5f),
            escalaBaseModelo.y * (1f + squash),
            escalaBaseModelo.z * (1f - squash * 0.5f)
        );
    }

    void ActualizarParametrosAnimator(bool caminando, float velHorizontal)
    {
        foreach (AnimatorControllerParameter p in animador.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Bool &&
                (p.name == "Caminando" || p.name == "Corriendo" || p.name == "Walking"))
            {
                animador.SetBool(p.name, caminando);
            }
            else if (p.type == AnimatorControllerParameterType.Float &&
                (p.name == "Velocidad" || p.name == "Speed"))
            {
                animador.SetFloat(p.name, velHorizontal);
            }
        }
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

        // Comprobar si el jugador está cerca, a una altura alcanzable y sin agujero ni obstáculo en medio
        bool puedePerseguir = false;
        float dirJugador = 0f;
        if (jugador != null && Time.time >= finPausaPersecucion)
        {
            float diferenciaX = jugador.position.x - transform.position.x;
            float distAbs = Mathf.Abs(diferenciaX);
            float difY = Mathf.Abs(jugador.position.y - transform.position.y);

            if (distAbs <= distanciaDeteccion && distAbs >= 0.25f && difY <= maxDiferenciaAlturaPersecucion)
            {
                dirJugador = Mathf.Sign(diferenciaX);
                if (HayParedEnDireccion(dirJugador))
                {
                    // Tocó/detectó un obstáculo persiguiendo -> girar y volver a patrullar
                    VolverAPatrullarTrasObstaculo(dirJugador);
                }
                else if (HaySueloEnDireccion(dirJugador, distanciaDeteccionBorde) &&
                         !HayAgujeroHastaJugador(diferenciaX) &&
                         !HayObstaculoHastaJugador(diferenciaX))
                {
                    puedePerseguir = true;
                }
            }
        }

        if (puedePerseguir)
        {
            estaPersiguiendo = true;
            direccionActual = dirJugador;
            rb.linearVelocity = new Vector3(dirJugador * velocidad, rb.linearVelocity.y, 0f);
        }
        else
        {
            estaPersiguiendo = false;
            // Patrullar continuamente su tramo seguro dando la vuelta al llegar a cualquier borde o pared/obstáculo
            if (!HaySueloEnDireccion(direccionPatrulla, distanciaDeteccionBorde) || HayParedEnDireccion(direccionPatrulla))
            {
                direccionPatrulla = -direccionPatrulla;
            }

            if (!HaySueloEnDireccion(direccionPatrulla, distanciaDeteccionBorde) || HayParedEnDireccion(direccionPatrulla))
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                return;
            }

            direccionActual = direccionPatrulla;
            rb.linearVelocity = new Vector3(direccionPatrulla * velocidadPatrulla, rb.linearVelocity.y, 0f);
        }
    }

    void VolverAPatrullarTrasObstaculo(float dirBloqueada)
    {
        estaPersiguiendo = false;
        direccionPatrulla = dirBloqueada >= 0f ? -1f : 1f;
        direccionActual = direccionPatrulla;
        finPausaPersecucion = Time.time + tiempoPatrullaTrasObstaculo;
    }

    void OnCollisionEnter(Collision collision)
    {
        ComprobarChoqueConObstaculo(collision);
    }

    void OnCollisionStay(Collision collision)
    {
        ComprobarChoqueConObstaculo(collision);
    }

    void ComprobarChoqueConObstaculo(Collision collision)
    {
        if (collision == null || collision.gameObject == null) return;
        if (collision.gameObject.CompareTag("Player") || collision.gameObject.CompareTag("Enemigo")) return;

        foreach (ContactPoint contacto in collision.contacts)
        {
            // Colisión lateral con un obstáculo/caja/pared (normal mayormente horizontal)
            if (Mathf.Abs(contacto.normal.x) > 0.55f)
            {
                float dirHaciaObstaculo = -Mathf.Sign(contacto.normal.x);
                if (estaPersiguiendo || Mathf.Sign(direccionPatrulla) == dirHaciaObstaculo)
                {
                    VolverAPatrullarTrasObstaculo(dirHaciaObstaculo);
                }
                break;
            }
        }
    }

    bool HayObstaculoHastaJugador(float diferenciaX)
    {
        float dist = Mathf.Min(Mathf.Abs(diferenciaX), distanciaDeteccion);
        if (dist <= 0.25f) return false;

        float dir = Mathf.Sign(diferenciaX);
        Vector3 origen = new Vector3(transform.position.x, transform.position.y + 0.55f, transform.position.z);
        RaycastHit[] hits = Physics.RaycastAll(origen, Vector3.right * dir, dist);
        foreach (RaycastHit hit in hits)
        {
            if (EsColliderObstaculo(hit.collider))
            {
                return true;
            }
        }
        return false;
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
        float[] alturas = { 0.35f, 0.95f };
        foreach (float h in alturas)
        {
            Vector3 origen = new Vector3(transform.position.x, transform.position.y + h, transform.position.z);
            RaycastHit[] hits = Physics.RaycastAll(origen, Vector3.right * dirX, 1.25f);
            foreach (RaycastHit hit in hits)
            {
                if (EsColliderObstaculo(hit.collider))
                {
                    return true;
                }
            }
        }
        return false;
    }

    bool EsColliderObstaculo(Collider c)
    {
        if (c == null || c.isTrigger) return false;
        if (c.transform.IsChildOf(transform) || c.gameObject == gameObject) return false;
        if (c.CompareTag("Player") || c.CompareTag("Enemigo")) return false;

        string nombre = c.gameObject.name;
        return nombre.StartsWith("Limite") ||
               c.CompareTag("Suelo") ||
               nombre.StartsWith("Bloque") ||
               nombre.StartsWith("Escalon") ||
               nombre.StartsWith("Plataforma") ||
               nombre.StartsWith("Pilar") ||
               nombre.StartsWith("Escalera") ||
               nombre.StartsWith("Obstaculo") ||
               nombre.StartsWith("Caja");
    }
}
