using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class MovimientoInsecto : MonoBehaviour
{
    private enum EstadoVuelo
    {
        Patrulla,
        Acechando,
        PreparandoPlacaje,
        Embestida,
        Retroceso,
        Espera
    }

    private static readonly List<MovimientoInsecto> todosLosVoladores = new List<MovimientoInsecto>();
    private static MovimientoInsecto atacanteActual;

    [Header("Objetivo")]
    public Transform jugador;

    [Header("Patrulla y Detección")]
    public float velocidadPatrulla = 3.5f;
    public float distanciaPatrulla = 5f;
    public float distanciaDeteccion = 30f;

    [Header("Acecho y Separación")]
    public float velocidadAcecho = 6.5f;
    public float distanciaAcecho = 6.5f;
    public float alturaAcecho = 3.8f;
    public float distanciaSeparacion = 4.5f;
    public float fuerzaSeparacion = 6f;

    [Header("Placaje (Embestida -> Retroceso -> Espera)")]
    public float alturaMinimaAtaque = 1.35f;
    public float tiempoPreparacion = 0.4f;
    public float velocidadPlacaje = 10.5f;
    public float duracionPlacaje = 0.5f;
    public float radioDanioJugador = 0.65f;
    public float velocidadRetroceso = 8f;
    public float duracionRetroceso = 0.55f;
    public float tiempoEspera = 0.55f;
    public int danioPlacaje = 1;

    [Header("Rotación visual")]
    public Transform modeloVisual;
    public float anguloDerecha = 90f;
    public float anguloIzquierda = -90f;
    public float velocidadRotacion = 12f;

    private Rigidbody rb;
    private Collider col;
    private Vector3 posicionInicial;
    private float direccionPatrulla = 1f;
    private float direccionVisual = -1f;
    private EstadoVuelo estado = EstadoVuelo.Patrulla;
    private float temporizadorEstado = 0f;
    private Vector3 direccionEmbestida;
    private Vector3 direccionRetroceso;
    private bool impactoRealizado = false;

    void OnEnable()
    {
        if (!todosLosVoladores.Contains(this))
            todosLosVoladores.Add(this);
    }

    void OnDisable()
    {
        todosLosVoladores.Remove(this);
        if (atacanteActual == this)
            atacanteActual = null;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

        if (modeloVisual == null && transform.childCount > 0)
        {
            modeloVisual = transform.GetChild(0);
        }

        // Ocultar siempre la esfera placeholder del objeto raíz si ya tiene el modelo 3D hijo
        if (transform.childCount > 0)
        {
            MeshRenderer rootMr = GetComponent<MeshRenderer>();
            if (rootMr != null) rootMr.enabled = false;
        }

        posicionInicial = transform.position;
        BuscarJugador();
    }

    void Update()
    {
        if (modeloVisual == null) return;

        if (estado == EstadoVuelo.Patrulla)
        {
            direccionVisual = direccionPatrulla;
        }
        else if (jugador != null)
        {
            direccionVisual = jugador.position.x >= transform.position.x ? 1f : -1f;
        }

        float anguloObjetivo = direccionVisual >= 0f ? anguloDerecha : anguloIzquierda;
        Quaternion rotObjetivo = Quaternion.Euler(0f, anguloObjetivo, 0f);
        modeloVisual.localRotation = Quaternion.Slerp(
            modeloVisual.localRotation,
            rotObjetivo,
            velocidadRotacion * Time.deltaTime
        );
    }

    void BuscarJugador()
    {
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
            BuscarJugador();
            if (jugador == null) return;
        }

        // Asegurar que nunca baje a ras del suelo
        if (transform.position.y < alturaMinimaAtaque)
        {
            Vector3 pos = transform.position;
            pos.y = alturaMinimaAtaque;
            transform.position = pos;
        }

        switch (estado)
        {
            case EstadoVuelo.Patrulla:
                ActualizarPatrulla();
                break;
            case EstadoVuelo.Acechando:
                ActualizarAcecho();
                break;
            case EstadoVuelo.PreparandoPlacaje:
                ActualizarPreparacion();
                break;
            case EstadoVuelo.Embestida:
                ActualizarEmbestida();
                break;
            case EstadoVuelo.Retroceso:
                ActualizarRetroceso();
                break;
            case EstadoVuelo.Espera:
                ActualizarEspera();
                break;
        }
    }

    void ActualizarPatrulla()
    {
        float distX = Mathf.Abs(jugador.position.x - transform.position.x);
        if (distX < distanciaDeteccion)
        {
            estado = EstadoVuelo.Acechando;
            return;
        }

        if (transform.position.x > posicionInicial.x + distanciaPatrulla)
            direccionPatrulla = -1f;
        else if (transform.position.x < posicionInicial.x - distanciaPatrulla)
            direccionPatrulla = 1f;

        float velY = (alturaAcecho - transform.position.y) * 2f;
        rb.linearVelocity = new Vector3(direccionPatrulla * velocidadPatrulla, velY, 0f);
    }

    void ActualizarAcecho()
    {
        float lado = transform.position.x >= jugador.position.x ? 1f : -1f;
        Vector3 puntoAcecho = new Vector3(
            jugador.position.x + lado * distanciaAcecho,
            Mathf.Max(jugador.position.y + alturaAcecho, alturaAcecho),
            transform.position.z
        );

        Vector3 velDeseada = (puntoAcecho - transform.position);
        if (velDeseada.magnitude > 1f) velDeseada = velDeseada.normalized * velocidadAcecho;
        else velDeseada *= velocidadAcecho;

        velDeseada += CalcularSeparacion();
        velDeseada.z = 0f;

        // Evitar que baje por debajo de la altura mínima al acechar
        if (transform.position.y <= alturaMinimaAtaque + 0.3f && velDeseada.y < 0f)
            velDeseada.y = 0f;

        rb.linearVelocity = velDeseada;

        // Solo un volador ataca a la vez para no amontonarse ni bloquear al jugador
        float distHorizontal = Mathf.Abs(jugador.position.x - transform.position.x);
        if ((atacanteActual == null || !atacanteActual.gameObject.activeInHierarchy) &&
            distHorizontal <= distanciaAcecho + 4f)
        {
            atacanteActual = this;
            estado = EstadoVuelo.PreparandoPlacaje;
            temporizadorEstado = tiempoPreparacion;
            rb.linearVelocity = Vector3.zero;
        }
    }

    void ActualizarPreparacion()
    {
        // Pequeño retroceso / elevación de aviso antes del placaje
        float lado = transform.position.x >= jugador.position.x ? 1f : -1f;
        rb.linearVelocity = new Vector3(lado * 1.5f, 1.2f, 0f);

        temporizadorEstado -= Time.fixedDeltaTime;
        if (temporizadorEstado <= 0f)
        {
            // Fija el objetivo levitando (nunca rozando el suelo) para que el jugador pueda esquivarlo
            Vector3 objetivoPlacaje = new Vector3(
                jugador.position.x,
                Mathf.Max(jugador.position.y + 1.1f, alturaMinimaAtaque),
                transform.position.z
            );
            direccionEmbestida = (objetivoPlacaje - transform.position).normalized;
            direccionEmbestida.z = 0f;
            if (direccionEmbestida.sqrMagnitude < 0.01f) direccionEmbestida = Vector3.left;

            impactoRealizado = false;
            estado = EstadoVuelo.Embestida;
            temporizadorEstado = duracionPlacaje;
        }
    }

    void ActualizarEmbestida()
    {
        Vector3 vel = direccionEmbestida * velocidadPlacaje;
        if (transform.position.y <= alturaMinimaAtaque && vel.y < 0f)
            vel.y = 0f;

        rb.linearVelocity = new Vector3(vel.x, vel.y, 0f);

        // Comprobar golpe al jugador solo cuando el cuerpo real del murciélago está encima (radio compacto)
        if (!impactoRealizado)
        {
            float radio = radioDanioJugador > 0.1f ? radioDanioJugador : 0.65f;
            Collider[] hits = Physics.OverlapSphere(transform.position, radio);
            foreach (Collider h in hits)
            {
                if (h.CompareTag("Player"))
                {
                    ColisionJugador cj = h.GetComponentInParent<ColisionJugador>();
                    if (cj != null)
                    {
                        cj.RecibirDanio(danioPlacaje, transform.position, 6f, 2.5f, 0.2f);
                    }
                    impactoRealizado = true;
                    IniciarRetroceso();
                    return;
                }
            }
        }

        temporizadorEstado -= Time.fixedDeltaTime;
        if (temporizadorEstado <= 0f)
        {
            IniciarRetroceso();
        }
    }

    void IniciarRetroceso()
    {
        if (atacanteActual == this)
            atacanteActual = null;

        float lado = transform.position.x >= jugador.position.x ? 1f : -1f;
        direccionRetroceso = new Vector3(lado * 0.85f, 0.55f, 0f).normalized;
        estado = EstadoVuelo.Retroceso;
        temporizadorEstado = duracionRetroceso;
    }

    void ActualizarRetroceso()
    {
        Vector3 vel = direccionRetroceso * velocidadRetroceso + CalcularSeparacion();
        vel.z = 0f;
        rb.linearVelocity = vel;

        temporizadorEstado -= Time.fixedDeltaTime;
        if (temporizadorEstado <= 0f)
        {
            estado = EstadoVuelo.Espera;
            temporizadorEstado = tiempoEspera;
        }
    }

    void ActualizarEspera()
    {
        Vector3 vel = CalcularSeparacion();
        vel.y += (alturaAcecho - transform.position.y) * 1.5f;
        vel.z = 0f;
        rb.linearVelocity = vel;

        temporizadorEstado -= Time.fixedDeltaTime;
        if (temporizadorEstado <= 0f)
        {
            estado = EstadoVuelo.Acechando;
        }
    }

    Vector3 CalcularSeparacion()
    {
        Vector3 empuje = Vector3.zero;
        foreach (MovimientoInsecto otro in todosLosVoladores)
        {
            if (otro == null || otro == this) continue;
            Vector3 diff = transform.position - otro.transform.position;
            diff.z = 0f;
            float dist = diff.magnitude;
            if (dist > 0.001f && dist < distanciaSeparacion)
            {
                empuje += diff.normalized * ((distanciaSeparacion - dist) / distanciaSeparacion) * fuerzaSeparacion;
            }
        }
        return empuje;
    }

    void OnCollisionEnter(Collision collision)
    {
        // Si llega a tocar físicamente al jugador, retrocede de inmediato para nunca atraparlo ni elevarlo
        if (collision.gameObject.CompareTag("Player"))
        {
            IniciarRetroceso();
        }
    }
}
