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

    [Header("Huesos de brazos/puños (se buscan automáticamente)")]
    public Transform manoIzquierda;
    public Transform manoDerecha;
    public Transform antebrazoIzquierdo;
    public Transform antebrazoDerecho;

    [Header("Doble machetazo")]
    public float velocidadMachetazo = 9f;
    public float duracionMachetazo = 0.35f;
    public float pausaEntreMachetazos = 0.3f;
    public int danioMachetazo = 1;

    [Header("Salto aplastante (daño con puños/brazos)")]
    public float fuerzaSalto = 7.5f;
    public float velocidadSaltoHorizontal = 7f;
    public float retrasoDespegueSalto = 0.65f;
    public float pausaTrasAterrizaje = 0.55f;
    public float maxTiempoSalto = 3f;
    [Tooltip("Distancia que se acorta el salto para que al caer sean los puños (y no los pies) los que golpeen al jugador.")]
    public float offsetAterrizajePunos = 1.5f;
    public float radioHitboxPuno = 0.85f;
    public float radioHitboxAntebrazo = 0.65f;
    public float duracionVentanaImpactoPunos = 0.28f;
    public float radioImpactoSalto = 3.5f;
    public int danioSalto = 2;

    [Header("Carga giratoria (Sword And Shield Attack)")]
    public float velocidadCarga = 14f;
    public float duracionCarga = 0.55f;
    public float tiempoPreparacionCarga = 0.38f;
    public float pausaTrasCarga = 0.35f;
    public int danioCarga = 2;

    [Header("Ritmo y Recuperación")]
    [Tooltip("Breve pausa antes de iniciar el ataque seleccionado.")]
    public float pausaPreAtaque = 0.2f;
    [Tooltip("Breve recuperación tras ataque normal antes de volver a caminar.")]
    public float recuperacionNormal = 0.45f;
    [Tooltip("Breve recuperación tras ataque fuerte antes de volver a caminar.")]
    public float recuperacionCarga = 0.65f;
    [Tooltip("Tiempo durante el cual el Golem camina hacia el jugador sin lanzar otro ataque (deja margen de reacción).")]
    public float cooldownEntreAtaques = 1.55f;
    [Tooltip("Tiempo de margen tras la carga fuerte mientras el Golem camina hacia el jugador.")]
    public float cooldownTrasCarga = 2.0f;
    [Tooltip("Velocidad al caminar hacia el jugador durante el cooldown entre ataques.")]
    public float velocidadAcercamientoCooldown = 2.5f;
    [Tooltip("Distancia mínima al jugador mientras camina en cooldown para no vibrar encima suyo.")]
    public float distanciaMinimaPresion = 2.8f;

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
    private BarraVidaBossHUD barraVidaHud;
    private bool combateIniciado = false;
    private float siguienteAtaquePermitido = 0f;
    private Animator anim;
    private static readonly int ParamCaminando = Animator.StringToHash("Caminando");
    private static readonly int ParamAtaqueSalto = Animator.StringToHash("AtaqueSalto");
    private static readonly int ParamMutantPunch = Animator.StringToHash("MutantPunch");
    private static readonly int ParamAtaqueCarga = Animator.StringToHash("AtaqueCarga");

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
        BuscarHuesosBrazos();

        renderersModelo = GetComponentsInChildren<Renderer>(true);

        // Asignar capa Boss e ignorar colisión física con el Jugador para que pueda atravesarlo.
        gameObject.layer = ConfiguracionCapas.LAYER_BOSS;
        ConfiguracionCapas.IgnorarColisionConJugador(gameObject);

        vidaActual = vidaMaxima;
        // Barra de vida continua marrón/naranja oscuro (oculta hasta iniciar combate)
        barraVidaHud = BarraVidaBossHUD.Crear("Boss Golem", new Color(0.72f, 0.34f, 0.08f, 1f));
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

    void BuscarHuesosBrazos()
    {
        Transform raiz = modeloVisual != null ? modeloVisual : transform;
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (manoIzquierda == null && t.name == "hand.L") manoIzquierda = t;
            else if (manoDerecha == null && t.name == "hand.R") manoDerecha = t;
            else if (antebrazoIzquierdo == null && t.name == "forearm.L") antebrazoIzquierdo = t;
            else if (antebrazoDerecho == null && t.name == "forearm.R") antebrazoDerecho = t;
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

        if (!combateIniciado)
        {
            combateIniciado = true;
            if (barraVidaHud != null) barraVidaHud.Mostrar();
        }

        if (Time.time < siguienteAtaquePermitido)
        {
            // Durante el cooldown entre ataques, camina hacia el jugador en lugar de quedarse quieto en Idle
            if (distancia > distanciaMinimaPresion && HaySueloBajoBase(transform.position.x + dirJugador * 0.6f, 0.55f))
            {
                direccionActual = dirJugador;
                rb.linearVelocity = new Vector3(dirJugador * velocidadAcercamientoCooldown, rb.linearVelocity.y, 0f);
            }
            else
            {
                if (dirJugador != 0f) direccionActual = dirJugador;
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            }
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
        if (!HaySueloBajoBase(transform.position.x + direccionPatrulla * 0.6f, 0.55f) || HayParedEnDireccion(direccionPatrulla))
        {
            direccionPatrulla = -direccionPatrulla;
        }

        if (!HaySueloBajoBase(transform.position.x + direccionPatrulla * 0.6f, 0.55f))
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        direccionActual = direccionPatrulla;
        rb.linearVelocity = new Vector3(direccionPatrulla * velocidadPatrulla, rb.linearVelocity.y, 0f);
    }

    void PerseguirJugador(float direccion)
    {
        if (!HaySueloBajoBase(transform.position.x + direccion * 0.6f, 0.55f))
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
        int pasos = Mathf.Clamp(Mathf.CeilToInt(dist / 0.85f), 1, 40);
        for (int i = 1; i <= pasos; i++)
        {
            float d = (dist * i) / pasos;
            if (!HaySueloEnDireccion(dir, d)) return true;
        }
        return false;
    }

    bool HaySueloEnDireccion(float dirX, float alcanceX)
    {
        return HaySueloEnPosicionX(transform.position.x + dirX * alcanceX);
    }

    bool HaySueloEnPosicionX(float posX)
    {
        float yOrigen = Mathf.Max(transform.position.y + 1.5f, 2f);
        Vector3 origen = new Vector3(posX, yOrigen, transform.position.z);
        RaycastHit[] hits = Physics.RaycastAll(origen, Vector3.down, yOrigen + 4.5f);
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider != null && (hit.collider.CompareTag("Suelo") || hit.collider.gameObject.name.StartsWith("Suelo")))
            {
                return true;
            }
        }
        return false;
    }

    bool HaySueloBajoBase(float posX, float margenExtra = 0.5f)
    {
        float medioAncho = (col != null ? col.bounds.extents.x : 1.6f) + margenExtra;
        return HaySueloEnPosicionX(posX - medioAncho)
            && HaySueloEnPosicionX(posX)
            && HaySueloEnPosicionX(posX + medioAncho);
    }

    bool HaySueloContinuo(float dirX, float distanciaTotal)
    {
        if (dirX == 0f) return HaySueloBajoBase(transform.position.x, 0.4f);
        float paso = 0.75f;
        int pasos = Mathf.Max(1, Mathf.CeilToInt(distanciaTotal / paso));
        for (int i = 1; i <= pasos; i++)
        {
            float d = (distanciaTotal * i) / pasos;
            if (!HaySueloBajoBase(transform.position.x + dirX * d, 0.45f))
            {
                return false;
            }
        }
        return true;
    }

    void CorregirSiSobresaleDeBorde()
    {
        float medioAncho = (col != null ? col.bounds.extents.x : 1.6f) + 0.35f;
        bool sueloIzq = HaySueloEnPosicionX(transform.position.x - medioAncho);
        bool sueloDer = HaySueloEnPosicionX(transform.position.x + medioAncho);

        if (!sueloIzq && sueloDer)
        {
            // Sobresale por el borde izquierdo -> empujar suavemente hacia la derecha (suelo firme)
            rb.linearVelocity = new Vector3(Mathf.Max(rb.linearVelocity.x, 2.5f), rb.linearVelocity.y, 0f);
        }
        else if (sueloIzq && !sueloDer)
        {
            // Sobresale por el borde derecho -> empujar suavemente hacia la izquierda (suelo firme)
            rb.linearVelocity = new Vector3(Mathf.Min(rb.linearVelocity.x, -2.5f), rb.linearVelocity.y, 0f);
        }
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
        if (!combateIniciado)
        {
            combateIniciado = true;
            if (barraVidaHud != null) barraVidaHud.Mostrar();
        }
        if (barraVidaHud != null) barraVidaHud.ActualizarVida(vidaActual, vidaMaxima);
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

        if (jugador != null)
        {
            float dirInicial = Mathf.Sign(jugador.position.x - transform.position.x);
            if (dirInicial != 0f) direccionActual = dirInicial;
        }

        if (pausaPreAtaque > 0f)
        {
            yield return new WaitForSeconds(pausaPreAtaque);
        }

        int ataque = Random.Range(0, 3);

        if (ataque == 0)
        {
            yield return StartCoroutine(DobleMachetazo());
            if (recuperacionNormal > 0f) yield return new WaitForSeconds(recuperacionNormal);
            siguienteAtaquePermitido = Time.time + cooldownEntreAtaques;
        }
        else if (ataque == 1)
        {
            yield return StartCoroutine(AtaqueSalto());
            if (recuperacionNormal > 0f) yield return new WaitForSeconds(recuperacionNormal);
            siguienteAtaquePermitido = Time.time + cooldownEntreAtaques;
        }
        else
        {
            yield return StartCoroutine(CargaGiratoria());
            if (recuperacionCarga > 0f) yield return new WaitForSeconds(recuperacionCarga);
            siguienteAtaquePermitido = Time.time + cooldownTrasCarga;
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
                float vx = HaySueloBajoBase(transform.position.x + direccion * 0.6f, 0.5f) ? direccion * velocidadMachetazo : 0f;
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

        // Fase 2: calcular parábola controlada para que al aterrizar los PUÑOS caigan sobre el jugador (no los pies)
        float distanciaX = jugador.position.x - transform.position.x;
        float direccion = Mathf.Sign(distanciaX);
        if (direccion == 0f) direccion = direccionActual;
        direccionActual = direccion;

        float distanciaObjetivoX = distanciaX;
        if (Mathf.Abs(distanciaX) > offsetAterrizajePunos)
        {
            distanciaObjetivoX = distanciaX - direccion * offsetAterrizajePunos;
        }
        else
        {
            distanciaObjetivoX = 0f;
        }

        float gravedad = Mathf.Abs(Physics.gravity.y);
        float tiempoVueloEstimado = (2f * fuerzaSalto) / Mathf.Max(gravedad, 0.1f);
        float vxDeseada = Mathf.Clamp(
            distanciaObjetivoX / Mathf.Max(tiempoVueloEstimado, 0.25f),
            -velocidadSaltoHorizontal,
            velocidadSaltoHorizontal
        );
        float alcanceAterrizaje = Mathf.Abs(vxDeseada) * tiempoVueloEstimado;

        // Comprobar suelo CONTINUO en toda la trayectoria y bajo toda la base del Golem (nunca saltar hacia un agujero ni quedar colgando en el borde)
        bool trayectoriaSegura = alcanceAterrizaje > 0.05f && HaySueloContinuo(direccion, alcanceAterrizaje + 0.6f);
        float vxSalto = trayectoriaSegura ? vxDeseada : 0f;

        // Si ya está rozando un borde antes de despegar, alejarlo ligeramente hacia suelo firme
        if (!HaySueloBajoBase(transform.position.x, 0.45f))
        {
            float medioAncho = (col != null ? col.bounds.extents.x : 1.6f) + 0.45f;
            bool sueloIzq = HaySueloEnPosicionX(transform.position.x - medioAncho);
            bool sueloDer = HaySueloEnPosicionX(transform.position.x + medioAncho);
            if (!sueloIzq && sueloDer) vxSalto = 2.2f;
            else if (sueloIzq && !sueloDer) vxSalto = -2.2f;
        }

        rb.linearVelocity = new Vector3(vxSalto, fuerzaSalto, 0f);
        enSuelo = false;

        yield return new WaitForSeconds(0.15f);

        bool jugadorGolpeado = false;
        float tiempoAire = 0f;
        while (!enSuelo && tiempoAire < maxTiempoSalto)
        {
            if (Mathf.Abs(rb.linearVelocity.x) > 0.1f)
            {
                float dirMov = Mathf.Sign(rb.linearVelocity.x);
                if (!HaySueloBajoBase(transform.position.x + dirMov * 0.55f, 0.55f))
                {
                    rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                }
            }

            CorregirSiSobresaleDeBorde();

            // Cuando empieza a caer y baja los brazos hacia el suelo, activar la hitbox SOLO en los puños/brazos
            if (!jugadorGolpeado && rb.linearVelocity.y < -0.5f)
            {
                jugadorGolpeado = ComprobarImpactoPunosSalto();
            }

            tiempoAire += Time.deltaTime;
            yield return null;
        }

        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        CorregirSiSobresaleDeBorde();

        // Fase 3: ventana activa de impacto con los puños/antebrazos al golpear el suelo
        float tiempoImpacto = 0f;
        while (tiempoImpacto < duracionVentanaImpactoPunos)
        {
            if (!jugadorGolpeado)
            {
                jugadorGolpeado = ComprobarImpactoPunosSalto();
            }
            tiempoImpacto += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        float pausaRestante = Mathf.Max(0f, pausaTrasAterrizaje - duracionVentanaImpactoPunos);
        if (pausaRestante > 0f)
        {
            yield return new WaitForSeconds(pausaRestante);
        }
    }

    bool ComprobarImpactoPunosSalto()
    {
        bool tieneHuesos = manoIzquierda != null || manoDerecha != null || antebrazoIzquierdo != null || antebrazoDerecho != null;

        if (tieneHuesos)
        {
            if (ComprobarEsferaPuno(manoIzquierda, radioHitboxPuno, danioSalto, empujeSaltoX, empujeSaltoY)) return true;
            if (ComprobarEsferaPuno(manoDerecha, radioHitboxPuno, danioSalto, empujeSaltoX, empujeSaltoY)) return true;
            if (ComprobarEsferaPuno(antebrazoIzquierdo, radioHitboxAntebrazo, danioSalto, empujeSaltoX, empujeSaltoY)) return true;
            if (ComprobarEsferaPuno(antebrazoDerecho, radioHitboxAntebrazo, danioSalto, empujeSaltoX, empujeSaltoY)) return true;
            return false;
        }

        // Fallback defensivo solo si el modelo no tuviera los huesos esperados: zona frontal frente al Golem (nunca los pies)
        Vector3 zonaFrontalPunos = transform.position + new Vector3(direccionActual * offsetAterrizajePunos, 0.8f, 0f);
        return ComprobarEsferaPosicion(zonaFrontalPunos, radioHitboxPuno * 1.4f, danioSalto, empujeSaltoX, empujeSaltoY);
    }

    bool ComprobarEsferaPuno(Transform hueso, float radio, int danio, float empujeX, float empujeY)
    {
        if (hueso == null) return false;
        return ComprobarEsferaPosicion(hueso.position, radio, danio, empujeX, empujeY);
    }

    bool ComprobarEsferaPosicion(Vector3 centro, float radio, int danio, float empujeX, float empujeY)
    {
        Collider[] hits = Physics.OverlapSphere(centro, radio);
        foreach (Collider h in hits)
        {
            if (h.CompareTag("Player"))
            {
                ColisionJugador cj = h.GetComponentInParent<ColisionJugador>();
                if (cj != null)
                {
                    cj.RecibirDanio(danio, centro, empujeX, empujeY, 0.35f);
                    return true;
                }
            }
        }
        return false;
    }

    IEnumerator CargaGiratoria()
    {
        if (jugador == null) yield break;

        float direccion = Mathf.Sign(jugador.position.x - transform.position.x);
        if (direccion == 0f) direccion = direccionActual;
        direccionActual = direccion;

        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

        // Disparar la nueva animación Sword And Shield Attack al comenzar la preparación
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            anim.SetBool(ParamCaminando, false);
            anim.ResetTrigger(ParamAtaqueCarga);
            anim.SetTrigger(ParamAtaqueCarga);
        }

        // Fase de anticipación sincronizada con el levantamiento del brazo de la animación
        if (tiempoPreparacionCarga > 0f)
        {
            yield return new WaitForSeconds(tiempoPreparacionCarga);
        }

        if (jugador == null) yield break;

        direccion = Mathf.Sign(jugador.position.x - transform.position.x);
        if (direccion == 0f) direccion = direccionActual;
        direccionActual = direccion;

        // Fase activa de golpe/embestida sincronizada con el tajo frontal de la animación
        float tiempo = 0f;
        while (tiempo < duracionCarga)
        {
            if (!HaySueloBajoBase(transform.position.x + direccion * 0.65f, 0.55f))
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                break;
            }
            rb.linearVelocity = new Vector3(direccion * velocidadCarga, rb.linearVelocity.y, 0f);

            bool golpeoConBrazos = ComprobarEsferaPuno(manoDerecha, radioHitboxPuno, danioCarga, empujeCargaX, empujeCargaY)
                || ComprobarEsferaPuno(manoIzquierda, radioHitboxPuno, danioCarga, empujeCargaX, empujeCargaY);
            if (!golpeoConBrazos)
            {
                ComprobarDanioCuerpo(danioCarga, 0.5f, empujeCargaX, empujeCargaY);
            }

            tiempo += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);

        // Fase de finalización de la animación antes de recuperar movimiento
        if (pausaTrasCarga > 0f)
        {
            yield return new WaitForSeconds(pausaTrasCarga);
        }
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

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.35f, 0.1f, 0.85f);
        if (manoIzquierda != null) Gizmos.DrawWireSphere(manoIzquierda.position, radioHitboxPuno);
        if (manoDerecha != null) Gizmos.DrawWireSphere(manoDerecha.position, radioHitboxPuno);

        Gizmos.color = new Color(1f, 0.7f, 0.15f, 0.65f);
        if (antebrazoIzquierdo != null) Gizmos.DrawWireSphere(antebrazoIzquierdo.position, radioHitboxAntebrazo);
        if (antebrazoDerecho != null) Gizmos.DrawWireSphere(antebrazoDerecho.position, radioHitboxAntebrazo);
    }
}
