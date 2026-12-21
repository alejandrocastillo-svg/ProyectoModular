using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BossPlantaAI : MonoBehaviour, IDaniable
{
    [Header("Jugador")]
    public Transform jugador;

    [Header("Movimiento y Detección")]
    public float velocidadDeslizamiento = 2.2f;
    public float distanciaDeteccion = 35f;
    public float distanciaAtaque = 9f;

    [Header("Rotación visual")]
    public Transform modeloVisual;
    public float anguloDerecha = 90f;
    public float anguloIzquierda = -90f;
    public float velocidadRotacion = 10f;

    [Header("Animación")]
    [Tooltip("AnimatorController de la Planta (Planta.controller). Se asigna automáticamente al modelo visual.")]
    public RuntimeAnimatorController controladorAnimaciones;
    [Tooltip("Hueso de la cabeza/boca (se busca automáticamente: 'head'). Usado para origen del ácido y hitbox del mordisco.")]
    public Transform huesoCabeza;
    public float radioHitboxCabeza = 1.25f;

    [Header("Ataque 1: Mordisco Rápido (Cabeza)")]
    public float preparacionMordisco = 0.95f;
    public float velocidadMordisco = 11f;
    public float duracionMordisco = 0.42f;
    public float pausaTrasMordisco = 0.75f;
    public int danioMordisco = 2;

    [Header("Ataque 2: Escupitajo Ácido (Bilis)")]
    public GameObject prefabProyectil;
    public float preparacionEscupitajo = 0.8f;
    public int cantidadProyectiles = 3;
    public float intervaloProyectiles = 0.42f;
    public float pausaTrasEscupitajo = 0.55f;
    public float velocidadProyectilX = 9f;
    public float velocidadProyectilY = 6.5f;
    public int danioProyectil = 1;

    [Header("Ataque 3: Azote de Raíces (Hojas)")]
    public float preparacionRaices = 0.85f;
    public float duracionBarridoRaices = 0.45f;
    public float pausaTrasRaices = 0.85f;
    public float alcanceRaices = 6f;
    public float alturaRaices = 1.6f;
    public int danioRaices = 2;

    [Header("Recuperación")]
    public float recuperacionEntreAtaques = 1.1f;

    [Header("Vida del Boss")]
    public float vidaMaxima = 35f;
    public GameObject objetoAlMorir;

    [Header("Generación de enemigos voladores")]
    public GameObject prefabEnemigoVolador;
    public int enemigosPorTanda = 2;
    public int maximoEnemigosGenerados = 6;
    public float alturaGeneracion = 5f;

    private float vidaActual;
    private int enemigosGenerados = 0;
    private int tandasGeneradas = 0;
    private Rigidbody rb;
    private Collider col;
    private Renderer rend;
    private Color colorBase;
    private bool atacando = false;
    private bool derrotado = false;
    private float direccionActual = -1f;
    private Renderer[] renderersModelo;
    private Coroutine rutinaParpadeo;
    private BarraVidaBossHUD barraVidaHud;
    private bool combateIniciado = false;
    private Animator anim;
    private static readonly int ParamAtaqueAcido = Animator.StringToHash("AtaqueAcido");
    private static readonly int ParamAtaqueDevorar = Animator.StringToHash("AtaqueDevorar");
    private static readonly int ParamAtaqueBrotes = Animator.StringToHash("AtaqueBrotes");

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        rend = GetComponentInChildren<Renderer>();
        renderersModelo = GetComponentsInChildren<Renderer>(true);

        if (modeloVisual == null && transform.childCount > 0)
        {
            modeloVisual = transform.GetChild(0);
        }

        InicializarAnimator();
        BuscarHuesoCabeza();

        if (rend != null)
        {
            colorBase = rend.material.color;
        }

        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

        // Asignar capa Boss e ignorar colisión física con el Jugador para poder atravesarlo.
        gameObject.layer = ConfiguracionCapas.LAYER_BOSS;
        ConfiguracionCapas.IgnorarColisionConJugador(gameObject);

        vidaActual = vidaMaxima;
        // Barra de vida continua verde (oculta hasta iniciar combate)
        barraVidaHud = BarraVidaBossHUD.Crear("Planta Carnívora", new Color(0.18f, 0.76f, 0.28f, 1f));
        barraVidaHud.ActualizarVida(vidaActual, vidaMaxima);

        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }
    }

    void InicializarAnimator()
    {
        if (modeloVisual != null)
        {
            anim = modeloVisual.GetComponent<Animator>();
            if (anim == null) anim = modeloVisual.GetComponentInChildren<Animator>(true);
            if (anim == null) anim = modeloVisual.gameObject.AddComponent<Animator>();
        }
        else
        {
            anim = GetComponentInChildren<Animator>(true);
        }

        if (anim != null)
        {
            if (controladorAnimaciones != null && anim.runtimeAnimatorController == null)
            {
                anim.runtimeAnimatorController = controladorAnimaciones;
            }
            anim.applyRootMotion = false;
        }
    }

    void BuscarHuesoCabeza()
    {
        if (huesoCabeza != null) return;
        Transform raiz = modeloVisual != null ? modeloVisual : transform;
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "head")
            {
                huesoCabeza = t;
                break;
            }
        }
    }

    void DispararAnimacion(int hashTrigger)
    {
        if (anim == null || anim.runtimeAnimatorController == null) return;
        anim.ResetTrigger(ParamAtaqueAcido);
        anim.ResetTrigger(ParamAtaqueDevorar);
        anim.ResetTrigger(ParamAtaqueBrotes);
        anim.SetTrigger(hashTrigger);
    }

    void Update()
    {
        if (derrotado || modeloVisual == null) return;

        if (jugador != null)
        {
            direccionActual = jugador.position.x >= transform.position.x ? 1f : -1f;
        }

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
        if (derrotado || atacando) return;

        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                jugador = p.transform;
                ConfiguracionCapas.IgnorarColisionConJugador(gameObject);
            }
            else
            {
                return;
            }
        }

        float distancia = Mathf.Abs(jugador.position.x - transform.position.x);

        if (distancia > distanciaDeteccion)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        if (!combateIniciado)
        {
            combateIniciado = true;
            if (barraVidaHud != null) barraVidaHud.Mostrar();
        }

        if (distancia > distanciaAtaque)
        {
            float direccion = Mathf.Sign(jugador.position.x - transform.position.x);
            rb.linearVelocity = new Vector3(direccion * velocidadDeslizamiento, rb.linearVelocity.y, 0f);
        }
        else
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            StartCoroutine(SeleccionarAtaque());
        }
    }

    public void RecibirDanio(int cantidad)
    {
        if (derrotado) return;

        vidaActual = Mathf.Max(0f, vidaActual - cantidad);
        if (!combateIniciado)
        {
            combateIniciado = true;
            if (barraVidaHud != null) barraVidaHud.Mostrar();
        }
        if (barraVidaHud != null) barraVidaHud.ActualizarVida(vidaActual, vidaMaxima);
        Debug.Log("Vida de la Planta Carnívora: " + vidaActual + "/" + vidaMaxima);

        ComprobarGeneracion();

        if (vidaActual <= 0f)
        {
            Morir();
            return;
        }

        if (rutinaParpadeo != null) StopCoroutine(rutinaParpadeo);
        rutinaParpadeo = StartCoroutine(ParpadearUnGolpe());
    }

    IEnumerator ParpadearUnGolpe()
    {
        EstablecerVisibilidadModelo(false);
        yield return new WaitForSeconds(0.1f);
        EstablecerVisibilidadModelo(true);
        rutinaParpadeo = null;
    }

    void EstablecerVisibilidadModelo(bool visible)
    {
        if (renderersModelo == null) return;
        foreach (Renderer r in renderersModelo)
        {
            if (r == null) continue;
            if (transform.childCount > 0 && r.gameObject == gameObject) continue;
            r.enabled = visible;
        }
    }

    void Morir()
    {
        derrotado = true;
        StopAllCoroutines();
        Debug.Log("Planta Carnívora derrotada!");

        if (barraVidaHud != null)
        {
            Destroy(barraVidaHud.gameObject);
        }

        if (objetoAlMorir != null)
        {
            objetoAlMorir.SetActive(true);
        }

        Destroy(gameObject);
    }

    void ComprobarGeneracion()
    {
        float porcentajeVida = vidaActual / vidaMaxima;

        if (tandasGeneradas == 0 && porcentajeVida <= 0.75f) GenerarTanda();
        else if (tandasGeneradas == 1 && porcentajeVida <= 0.50f) GenerarTanda();
        else if (tandasGeneradas == 2 && porcentajeVida <= 0.25f) GenerarTanda();
    }

    void GenerarTanda()
    {
        if (prefabEnemigoVolador == null)
        {
            tandasGeneradas++;
            return;
        }

        for (int i = 0; i < enemigosPorTanda; i++)
        {
            if (enemigosGenerados >= maximoEnemigosGenerados) return;

            float offsetX = (i % 2 == 0) ? -4f : 4f;
            Vector3 posicion = new Vector3(
                transform.position.x + offsetX,
                alturaGeneracion,
                transform.position.z
            );

            GameObject volador = Instantiate(prefabEnemigoVolador, posicion, Quaternion.identity);
            MovimientoInsecto ai = volador.GetComponent<MovimientoInsecto>();
            if (ai != null) ai.jugador = jugador;

            enemigosGenerados++;
        }

        tandasGeneradas++;
        Debug.Log("Planta Carnívora ha invocado enemigos voladores.");
    }

    IEnumerator SeleccionarAtaque()
    {
        atacando = true;
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

        yield return new WaitForSeconds(0.5f);

        int ataque = Random.Range(0, 3);

        if (ataque == 0)
        {
            yield return StartCoroutine(AtaqueMordisco());
        }
        else if (ataque == 1)
        {
            yield return StartCoroutine(AtaqueEscupitajo());
        }
        else
        {
            yield return StartCoroutine(AtaqueRaices());
        }

        RestaurarColor();
        yield return new WaitForSeconds(recuperacionEntreAtaques);
        atacando = false;
    }

    // Ataque 1: Ataque con la cabeza (Planta_Ataque2_Devorar)
    IEnumerator AtaqueMordisco()
    {
        if (jugador == null) yield break;

        DispararAnimacion(ParamAtaqueDevorar);
        yield return new WaitForSeconds(preparacionMordisco);

        if (jugador == null) yield break;

        float direccion = Mathf.Sign(jugador.position.x - transform.position.x);
        float tiempo = 0f;

        while (tiempo < duracionMordisco)
        {
            rb.linearVelocity = new Vector3(direccion * velocidadMordisco, rb.linearVelocity.y, 0f);

            bool golpeoCabeza = huesoCabeza != null && ComprobarDanioEsfera(huesoCabeza.position, radioHitboxCabeza, danioMordisco);
            if (!golpeoCabeza)
            {
                ComprobarDanioCaja(
                    col != null ? col.bounds.center : transform.position,
                    (col != null ? col.bounds.extents : Vector3.one) + new Vector3(0.5f, 0.2f, 0.5f),
                    danioMordisco
                );
            }

            tiempo += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

        if (pausaTrasMordisco > 0f)
        {
            yield return new WaitForSeconds(pausaTrasMordisco);
        }
    }

    // Ataque 2: Escupitajo ácido / bilis (Planta_Ataque1_Acido — 3 aperturas de mandíbula sincronizadas)
    IEnumerator AtaqueEscupitajo()
    {
        DispararAnimacion(ParamAtaqueAcido);
        yield return new WaitForSeconds(preparacionEscupitajo);

        for (int i = 0; i < cantidadProyectiles; i++)
        {
            if (jugador == null) yield break;

            LanzarProyectil(i);
            if (i < cantidadProyectiles - 1)
            {
                yield return new WaitForSeconds(intervaloProyectiles);
            }
        }

        if (pausaTrasEscupitajo > 0f)
        {
            yield return new WaitForSeconds(pausaTrasEscupitajo);
        }
    }

    void LanzarProyectil(int indice)
    {
        float direccion = Mathf.Sign(jugador.position.x - transform.position.x);
        Vector3 origen = huesoCabeza != null
            ? new Vector3(huesoCabeza.position.x + direccion * 0.6f, huesoCabeza.position.y, transform.position.z)
            : transform.position + new Vector3(direccion * 1.2f, 2f, 0f);

        GameObject proj;
        if (prefabProyectil != null)
        {
            proj = Instantiate(prefabProyectil, origen, Quaternion.identity);
        }
        else
        {
            proj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            proj.name = "ProyectilAcido";
            proj.transform.position = origen;
            proj.transform.localScale = Vector3.one * 0.6f;

            Collider c = proj.GetComponent<Collider>();
            if (c != null) c.isTrigger = true;

            Renderer r = proj.GetComponent<Renderer>();
            if (r != null) r.material.color = new Color(0.4f, 1f, 0.2f);
        }

        Rigidbody projRb = proj.GetComponent<Rigidbody>();
        if (projRb == null) projRb = proj.AddComponent<Rigidbody>();
        projRb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

        ProyectilPlanta script = proj.GetComponent<ProyectilPlanta>();
        if (script == null) script = proj.AddComponent<ProyectilPlanta>();
        script.danio = danioProyectil;

        // Variar ligeramente la velocidad horizontal en cada disparo de la ráfaga
        float factorDistancia = 0.85f + indice * 0.25f;
        projRb.linearVelocity = new Vector3(
            direccion * velocidadProyectilX * factorDistancia,
            velocidadProyectilY,
            0f
        );
    }

    // Ataque 3: Barrido amplio con las hojas/raíces a ras de suelo (Planta_Ataque3_Brotes)
    IEnumerator AtaqueRaices()
    {
        DispararAnimacion(ParamAtaqueBrotes);
        yield return new WaitForSeconds(preparacionRaices);

        Debug.Log("Planta Carnívora ejecuta Azote de Hojas/Raíces!");

        float tiempo = 0f;
        while (tiempo < duracionBarridoRaices)
        {
            Vector3 centro = new Vector3(transform.position.x, alturaRaices * 0.5f, transform.position.z);
            Vector3 mitad = new Vector3(alcanceRaices, alturaRaices * 0.5f, 1.5f);
            ComprobarDanioCaja(centro, mitad, danioRaices);

            tiempo += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        if (pausaTrasRaices > 0f)
        {
            yield return new WaitForSeconds(pausaTrasRaices);
        }
    }

    bool ComprobarDanioEsfera(Vector3 centro, float radio, int danio)
    {
        Collider[] hits = Physics.OverlapSphere(centro, radio);
        foreach (Collider h in hits)
        {
            if (h.CompareTag("Player"))
            {
                ColisionJugador cj = h.GetComponentInParent<ColisionJugador>();
                if (cj != null)
                {
                    cj.RecibirDanio(danio, centro, 11f, 6f, 0.32f);
                    return true;
                }
            }
        }
        return false;
    }

    void ComprobarDanioCaja(Vector3 centro, Vector3 mitad, int danio)
    {
        Collider[] hits = Physics.OverlapBox(centro, mitad, Quaternion.identity);
        foreach (Collider h in hits)
        {
            if (h.CompareTag("Player"))
            {
                ColisionJugador cj = h.GetComponentInParent<ColisionJugador>();
                if (cj != null) cj.RecibirDanio(danio, transform.position, 11f, 6f, 0.32f);
            }
        }
    }

    void CambiarColor(Color c)
    {
        if (rend != null) rend.material.color = c;
    }

    void RestaurarColor()
    {
        if (rend != null) rend.material.color = colorBase;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 centro = new Vector3(transform.position.x, alturaRaices * 0.5f, transform.position.z);
        Gizmos.DrawWireCube(centro, new Vector3(alcanceRaices * 2f, alturaRaices, 3f));
    }
}
