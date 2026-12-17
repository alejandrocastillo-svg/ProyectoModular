using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BossGolemAI : MonoBehaviour, IDaniable
{
    [Header("Jugador")]
    public Transform jugador;

    [Header("Movimiento")]
    public float velocidad = 3.5f;
    public float velocidadPatrulla = 2.2f;
    public float distanciaDeteccion = 35f;
    public float distanciaAtaque = 5f;
    [Tooltip("Distancia de seguridad para detectar bordes/agujeros y no caer nunca.")]
    public float distanciaDeteccionBorde = 2.4f;

    [Header("Rotación visual")]
    [Tooltip("Transform del modelo 3D hijo. Si se deja vacío, se busca automáticamente el primer hijo.")]
    public Transform modeloVisual;
    public float anguloDerecha = 90f;
    public float anguloIzquierda = -90f;
    public float velocidadRotacion = 10f;

    [Header("Animación")]
    [Tooltip("AnimatorController del Golem. Se asigna automáticamente al Animator del modelo visual.")]
    public RuntimeAnimatorController controladorAnimaciones;

    [Header("Doble machetazo")]
    public float velocidadMachetazo = 9f;
    public float duracionMachetazo = 0.35f;
    public float pausaEntreMachetazos = 0.3f;
    public int danioMachetazo = 1;

    [Header("Salto aplastante")]
    public float fuerzaSalto = 7.5f;
    public float velocidadSaltoHorizontal = 7f;
    public float retrasoDespegueSalto = 0.65f;
    public float pausaTrasAterrizaje = 0.85f;
    public float maxTiempoSalto = 3f;
    public float radioImpactoSalto = 3.5f;
    public int danioSalto = 2;

    [Header("Carga giratoria")]
    public float velocidadCarga = 14f;
    public float duracionCarga = 0.65f;
    public float tiempoPreparacionCarga = 0.9f;
    public int danioCarga = 2;

    [Header("Recuperación")]
    public float recuperacionNormal = 1.4f;
    public float recuperacionCarga = 2.6f;

    [Header("Vida del Boss")]
    public float vidaMaxima = 30f;
    public GameObject objetoAlMorir;

    [Header("Generación de enemigos")]
    public GameObject prefabEnemigo;
    public int enemigosPorTanda = 2;
    public int maximoEnemigosGenerados = 8;
    public float distanciaGeneracionMin = 7f;
    public float distanciaGeneracionMax = 14f;

    [Header("Empuje al jugador")]
    public float empujeMachetazoX = 11f;
    public float empujeMachetazoY = 4.5f;
    public float empujeSaltoX = 13f;
    public float empujeSaltoY = 7f;
    public float empujeCargaX = 16f;
    public float empujeCargaY = 6f;

    private float vidaActual;
    private int enemigosGenerados = 0;
    private int tandasGeneradas = 0;
    private Rigidbody rb;
    private Collider col;
    private bool atacando = false;
    private bool enSuelo = true;
    private bool derrotado = false;
    private float direccionActual = -1f;
    private float direccionPatrulla = -1f;
    private Renderer[] renderersModelo;
    private Coroutine rutinaParpadeo;
    private Animator anim;
    private static readonly int ParamCaminando = Animator.StringToHash("Caminando");
    private static readonly int ParamAtaqueSalto = Animator.StringToHash("AtaqueSalto");
    private static readonly int ParamMutantPunch = Animator.StringToHash("MutantPunch");

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;

        if (modeloVisual == null && transform.childCount > 0)
        {
            modeloVisual = transform.GetChild(0);
        }

        InicializarAnimator();

        renderersModelo = GetComponentsInChildren<Renderer>(true);

        // Asignar capa Boss e ignorar colisión física con el Jugador para que pueda atravesarlo.
        gameObject.layer = ConfiguracionCapas.LAYER_BOSS;
        ConfiguracionCapas.IgnorarColisionConJugador(gameObject);

        vidaActual = vidaMaxima;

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
            if (anim == null)
            {
                anim = modeloVisual.GetComponentInChildren<Animator>(true);
            }
            if (anim == null)
            {
                anim = modeloVisual.gameObject.AddComponent<Animator>();
            }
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

    void Update()
    {
        if (derrotado) return;

        if (anim != null && anim.runtimeAnimatorController != null)
        {
            bool caminando = !atacando && enSuelo && Mathf.Abs(rb.linearVelocity.x) > 0.1f;
            anim.SetBool(ParamCaminando, caminando);
        }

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
        float dirJugador = Mathf.Sign(jugador.position.x - transform.position.x);

        // Si el jugador está fuera de su zona o al otro lado de un agujero, el Boss patrulla su arena sin caer
        if (distancia > distanciaDeteccion || HayAgujeroHastaJugador(jugador.position.x - transform.position.x))
        {
            PatrullarArena();
            return;
        }

        if (distancia > distanciaAtaque)
        {
            PerseguirJugador(dirJugador);
        }
        else
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            StartCoroutine(SeleccionarAtaque());
        }
    }

    void PatrullarArena()
    {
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

    void PerseguirJugador(float direccion)
    {
        if (!HaySueloEnDireccion(direccion, distanciaDeteccionBorde))
        {
            PatrullarArena();
            return;
        }

        direccionActual = direccion;
        rb.linearVelocity = new Vector3(direccion * velocidad, rb.linearVelocity.y, 0f);
    }

    bool HayAgujeroHastaJugador(float diferenciaX)
    {
        float dist = Mathf.Min(Mathf.Abs(diferenciaX), distanciaDeteccion);
        float dir = Mathf.Sign(diferenciaX);
        int pasos = Mathf.Clamp(Mathf.CeilToInt(dist / 2.0f), 1, 16);
        for (int i = 1; i <= pasos; i++)
        {
            float d = (dist * i) / pasos;
            if (!HaySueloEnDireccion(dir, d)) return true;
        }
        return false;
    }

    bool HaySueloEnDireccion(float dirX, float alcanceX)
    {
        Vector3 origen = new Vector3(transform.position.x + dirX * alcanceX, transform.position.y + 1.5f, transform.position.z);
        RaycastHit[] hits = Physics.RaycastAll(origen, Vector3.down, 4.5f);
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
        Vector3 origen = new Vector3(transform.position.x, transform.position.y + 1.5f, transform.position.z);
        RaycastHit[] hits = Physics.RaycastAll(origen, Vector3.right * dirX, 2.5f);
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider != null && hit.collider.gameObject.name.StartsWith("Limite"))
            {
                return true;
            }
        }
        return false;
    }

    public void RecibirDanio(int cantidad)
    {
        RecibirDanio((float)cantidad);
    }

    public void RecibirDanio(float cantidad)
    {
        if (derrotado) return;

        vidaActual = Mathf.Max(0f, vidaActual - cantidad);
        Debug.Log("Vida del Boss Golem: " + vidaActual + "/" + vidaMaxima);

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
        Debug.Log("Boss Golem derrotado!");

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
        else if (tandasGeneradas == 3 && porcentajeVida <= 0.10f) GenerarTanda();
    }

    void GenerarTanda()
    {
        if (prefabEnemigo == null)
        {
            Debug.LogWarning("BossGolemAI: No se ha asignado prefabEnemigo.");
            tandasGeneradas++;
            return;
        }

        for (int i = 0; i < enemigosPorTanda; i++)
        {
            if (enemigosGenerados >= maximoEnemigosGenerados) return;

            float direccion = (i % 2 == 0) ? -1f : 1f;
            float distanciaAleatoria = Random.Range(distanciaGeneracionMin, distanciaGeneracionMax);
            Vector3 posicion = new Vector3(
                transform.position.x + direccion * distanciaAleatoria,
                Mathf.Max(transform.position.y, 2f),
                transform.position.z
            );

            GameObject nuevoEnemigo = Instantiate(prefabEnemigo, posicion, Quaternion.identity);
            EnemyCrawler crawler = nuevoEnemigo.GetComponent<EnemyCrawler>();
            if (crawler != null) crawler.jugador = jugador;

            Rigidbody enemigoRb = nuevoEnemigo.GetComponent<Rigidbody>();
            if (enemigoRb != null)
            {
                enemigoRb.linearVelocity = new Vector3(direccion * 4f, 4f, 0f);
            }

            enemigosGenerados++;
        }

        tandasGeneradas++;
        Debug.Log("Boss Golem ha generado una tanda de enemigos.");
    }

    IEnumerator SeleccionarAtaque()
    {
        atacando = true;
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

        yield return new WaitForSeconds(0.6f);

        int ataque = Random.Range(0, 3);

        if (ataque == 0)
        {
            yield return StartCoroutine(DobleMachetazo());
            yield return new WaitForSeconds(recuperacionNormal);
        }
        else if (ataque == 1)
        {
            yield return StartCoroutine(AtaqueSalto());
            yield return new WaitForSeconds(recuperacionNormal);
        }
        else
        {
            yield return StartCoroutine(CargaGiratoria());
            yield return new WaitForSeconds(recuperacionCarga);
        }

        atacando = false;
    }

    IEnumerator DobleMachetazo()
    {
        for (int i = 0; i < 2; i++)
        {
            if (jugador == null) yield break;

            float direccion = Mathf.Sign(jugador.position.x - transform.position.x);
            direccionActual = direccion;

            if (anim != null && anim.runtimeAnimatorController != null)
            {
                anim.SetBool(ParamCaminando, false);
                anim.ResetTrigger(ParamMutantPunch);
                anim.SetTrigger(ParamMutantPunch);
            }

            float tiempo = 0f;

            while (tiempo < duracionMachetazo)
            {
                float vx = HaySueloEnDireccion(direccion, distanciaDeteccionBorde) ? direccion * velocidadMachetazo : 0f;
                rb.linearVelocity = new Vector3(vx, rb.linearVelocity.y, 0f);
                ComprobarDanioCuerpo(danioMachetazo, 0.4f, empujeMachetazoX, empujeMachetazoY);

                tiempo += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }

            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

            if (i == 0)
            {
                yield return new WaitForSeconds(pausaEntreMachetazos);
            }
        }
    }

    IEnumerator AtaqueSalto()
    {
        if (jugador == null) yield break;

        float direccionInicial = Mathf.Sign(jugador.position.x - transform.position.x);
        if (direccionInicial != 0f) direccionActual = direccionInicial;

        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

        if (anim != null && anim.runtimeAnimatorController != null)
        {
            anim.SetBool(ParamCaminando, false);
            anim.ResetTrigger(ParamAtaqueSalto);
            anim.SetTrigger(ParamAtaqueSalto);
        }

        // Fase 1: preparación/agachado de la animación antes de despegar
        if (retrasoDespegueSalto > 0f)
        {
            yield return new WaitForSeconds(retrasoDespegueSalto);
        }

        if (jugador == null) yield break;

        // Fase 2: calcular parábola controlada para caer encima del jugador sin salir de pantalla
        float distanciaX = jugador.position.x - transform.position.x;
        float direccion = Mathf.Sign(distanciaX);
        if (direccion == 0f) direccion = direccionActual;
        direccionActual = direccion;

        float gravedad = Mathf.Abs(Physics.gravity.y);
        float tiempoVueloEstimado = (2f * fuerzaSalto) / Mathf.Max(gravedad, 0.1f);
        float vxDeseada = Mathf.Clamp(
            distanciaX / Mathf.Max(tiempoVueloEstimado, 0.25f),
            -velocidadSaltoHorizontal,
            velocidadSaltoHorizontal
        );
        float alcanceAterrizaje = Mathf.Abs(vxDeseada) * tiempoVueloEstimado;

        // Solo salta en horizontal si hay suelo sólido en el punto de aterrizaje (nunca hacia un agujero)
        float vxSalto = HaySueloEnDireccion(direccion, Mathf.Max(distanciaDeteccionBorde, alcanceAterrizaje))
            ? vxDeseada
            : 0f;

        rb.linearVelocity = new Vector3(vxSalto, fuerzaSalto, 0f);
        enSuelo = false;

        yield return new WaitForSeconds(0.15f);

        float tiempoAire = 0f;
        while (!enSuelo && tiempoAire < maxTiempoSalto)
        {
            if (Mathf.Abs(rb.linearVelocity.x) > 0.1f && !HaySueloEnDireccion(Mathf.Sign(rb.linearVelocity.x), distanciaDeteccionBorde))
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            }
            tiempoAire += Time.deltaTime;
            yield return null;
        }

        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

        // Fase 3: daño únicamente en el momento exacto de caer/impactar sobre el jugador
        ComprobarImpactoSalto();

        if (pausaTrasAterrizaje > 0f)
        {
            yield return new WaitForSeconds(pausaTrasAterrizaje);
        }
    }

    void ComprobarImpactoSalto()
    {
        bool jugadorGolpeado = false;

        if (col != null)
        {
            Vector3 centro = col.bounds.center;
            Vector3 mitad = col.bounds.extents + new Vector3(0.5f, 0.2f, 0.5f);
            Collider[] hitsCuerpo = Physics.OverlapBox(centro, mitad, Quaternion.identity);
            foreach (Collider h in hitsCuerpo)
            {
                if (h.CompareTag("Player"))
                {
                    ColisionJugador cj = h.GetComponentInParent<ColisionJugador>();
                    if (cj != null)
                    {
                        cj.RecibirDanio(danioSalto, transform.position, empujeSaltoX, empujeSaltoY, 0.35f);
                        jugadorGolpeado = true;
                        break;
                    }
                }
            }
        }

        if (!jugadorGolpeado)
        {
            ComprobarDanioEnRadio(transform.position, radioImpactoSalto, danioSalto, empujeSaltoX, empujeSaltoY);
        }
    }

    IEnumerator CargaGiratoria()
    {
        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        yield return new WaitForSeconds(tiempoPreparacionCarga);

        if (jugador == null) yield break;

        float direccion = Mathf.Sign(jugador.position.x - transform.position.x);
        direccionActual = direccion;
        float tiempo = 0f;

        while (tiempo < duracionCarga)
        {
            if (!HaySueloEnDireccion(direccion, distanciaDeteccionBorde))
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                break;
            }
            rb.linearVelocity = new Vector3(direccion * velocidadCarga, rb.linearVelocity.y, 0f);
            ComprobarDanioCuerpo(danioCarga, 0.5f, empujeCargaX, empujeCargaY);

            tiempo += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
    }

    void ComprobarDanioCuerpo(int danio, float margenExtra, float empujeX, float empujeY)
    {
        if (col == null) return;
        Vector3 centro = col.bounds.center;
        Vector3 mitad = col.bounds.extents + new Vector3(margenExtra, 0.2f, 0.5f);
        Collider[] hits = Physics.OverlapBox(centro, mitad, Quaternion.identity);

        foreach (Collider h in hits)
        {
            if (h.CompareTag("Player"))
            {
                ColisionJugador cj = h.GetComponentInParent<ColisionJugador>();
                if (cj != null) cj.RecibirDanio(danio, transform.position, empujeX, empujeY, 0.35f);
            }
        }
    }

    void ComprobarDanioEnRadio(Vector3 centro, float radio, int danio, float empujeX, float empujeY)
    {
        Collider[] hits = Physics.OverlapSphere(centro, radio);
        foreach (Collider h in hits)
        {
            if (h.CompareTag("Player"))
            {
                ColisionJugador cj = h.GetComponentInParent<ColisionJugador>();
                if (cj != null) cj.RecibirDanio(danio, transform.position, empujeX, empujeY, 0.35f);
            }
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Suelo") || collision.gameObject.name == "Suelo")
            enSuelo = true;
    }

    void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("Suelo") || collision.gameObject.name == "Suelo")
            enSuelo = true;
    }

    void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("Suelo") || collision.gameObject.name == "Suelo")
            enSuelo = false;
    }
}
