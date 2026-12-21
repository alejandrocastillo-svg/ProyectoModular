using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Gestor global persistente de audio para Insedious.
/// Se inicializa automáticamente al arrancar el juego sin necesidad de modificar escenas (.unity).
/// Gestiona: intro de cueva (solo al iniciar Nivel3), botones de menú, huevos, avance por bandera,
/// pasos/daño/muerte de bosses (Golem y Planta), daño a enemigos básicos, muerte de voladores y estalactitas.
/// </summary>
public class GestorAudioJuego : MonoBehaviour
{
    public static GestorAudioJuego Instancia { get; private set; }
    public static bool EstaCerrandoAplicacion { get; private set; }

    private const string RUTA_CATALOGO_RESOURCES = "CatalogoAudioInsedious";

    private CatalogoAudio catalogo;
    private AudioSource fuenteMusica;
    private AudioSource fuenteAmbiente;
    private AudioSource fuenteUI;
    private AudioSource fuenteSFXCombate;
    private AudioSource fuenteSFXEnemigos;
    private AudioSource fuentePasosGolem;
    private AudioSource fuenteDeteccionGolem;
    private AudioSource fuenteEstalactitas;

    private Coroutine rutinaMusica;
    private Coroutine rutinaAmbiente;
    private bool musicaEnTransicion = false;
    private GestorHuevosMejora gestorHuevosVinculado;
    private int ultimoConteoHuevos = 0;
    private float ultimoSonidoDanioGolem = -10f;
    private float ultimoSonidoDanioPlanta = -10f;
    private float ultimoSonidoDanioEnemigo = -10f;
    private readonly HashSet<Button> botonesVinculados = new HashSet<Button>();

    public CatalogoAudio Catalogo => catalogo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void InicializarAutomaticamente()
    {
        EstaCerrandoAplicacion = false;
        AsegurarInstancia();
    }

    public static GestorAudioJuego AsegurarInstancia()
    {
        if (Instancia != null) return Instancia;

        GestorAudioJuego existente = FindAnyObjectByType<GestorAudioJuego>();
        if (existente != null)
        {
            Instancia = existente;
            return Instancia;
        }

        GameObject go = new GameObject("GestorAudioJuego");
        Instancia = go.AddComponent<GestorAudioJuego>();
        return Instancia;
    }

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        EstaCerrandoAplicacion = false;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        catalogo = Resources.Load<CatalogoAudio>(RUTA_CATALOGO_RESOURCES);
        if (catalogo == null)
        {
            Debug.LogWarning("[GestorAudioJuego] No se encontró Assets/Sounds/Resources/CatalogoAudioInsedious.asset.");
        }

        CrearFuentesAudio();
        SceneManager.sceneLoaded += AlCargarEscena;
    }

    void Start()
    {
        ConfigurarEscenaActual(SceneManager.GetActiveScene().name);
    }

    void Update()
    {
        if (gestorHuevosVinculado == null)
        {
            VincularGestorHuevos();
        }

        // Ducking suave de la música de fondo mientras suena el audio de detección del Golem (10s)
        if (!musicaEnTransicion && fuenteMusica != null && fuenteMusica.isPlaying && catalogo != null)
        {
            bool golemSonando = fuenteDeteccionGolem != null && fuenteDeteccionGolem.isPlaying;
            float volObjetivo = golemSonando ? catalogo.volumenMusicaFondo * 0.2f : catalogo.volumenMusicaFondo;
            fuenteMusica.volume = Mathf.MoveTowards(fuenteMusica.volume, volObjetivo, Time.unscaledDeltaTime * 0.6f);
        }
    }

    void OnApplicationQuit()
    {
        EstaCerrandoAplicacion = true;
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            DesvincularGestorHuevos();
            Instancia = null;
        }
    }

    void CrearFuentesAudio()
    {
        fuenteMusica = CrearFuente2D("FuenteMusicaFondo", loop: true, ignorePause: false);
        fuenteAmbiente = CrearFuente2D("FuenteAmbiente", loop: false, ignorePause: false);
        fuenteUI = CrearFuente2D("FuenteUI", loop: false, ignorePause: true);
        fuenteSFXCombate = CrearFuente2D("FuenteSFXCombate", loop: false, ignorePause: false);
        fuenteSFXEnemigos = CrearFuente2D("FuenteSFXEnemigos", loop: false, ignorePause: false);
        fuentePasosGolem = CrearFuente2D("FuentePasosGolem", loop: false, ignorePause: false);
        fuenteDeteccionGolem = CrearFuente2D("FuenteDeteccionGolem", loop: false, ignorePause: false);
        fuenteEstalactitas = CrearFuente2D("FuenteEstalactitas", loop: false, ignorePause: false);
    }

    AudioSource CrearFuente2D(string nombre, bool loop, bool ignorePause)
    {
        GameObject hijo = new GameObject(nombre);
        hijo.transform.SetParent(transform, false);
        AudioSource src = hijo.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        src.ignoreListenerPause = ignorePause;
        return src;
    }

    void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        ConfigurarEscenaActual(escena.name);
    }

    void ConfigurarEscenaActual(string nombreEscena)
    {
        botonesVinculados.Clear();
        DetenerDeteccionGolem();
        ActualizarMusicaSegunEscena(nombreEscena);
        ActualizarAmbienteSegunEscena(nombreEscena);
        VincularBotonesUI();
        VincularGestorHuevos();
        StartCoroutine(VincularReferenciasTrasUnFrame());
    }

    void ActualizarMusicaSegunEscena(string nombreEscena)
    {
        if (catalogo == null || fuenteMusica == null) return;

        AudioClip clipObjetivo = ObtenerMusicaParaEscena(nombreEscena);

        // Si ya está sonando el mismo tema (ej. al reiniciar el mismo nivel tras morir), mantenerlo sin cortes
        if (clipObjetivo != null && fuenteMusica.clip == clipObjetivo && fuenteMusica.isPlaying)
        {
            return;
        }

        if (rutinaMusica != null)
        {
            StopCoroutine(rutinaMusica);
            rutinaMusica = null;
        }

        rutinaMusica = StartCoroutine(TransicionarMusicaRoutine(clipObjetivo));
    }

    AudioClip ObtenerMusicaParaEscena(string nombreEscena)
    {
        if (string.Equals(nombreEscena, "MenuPrincipal", StringComparison.OrdinalIgnoreCase))
            return catalogo.musicaMenuPrincipal;
        if (string.Equals(nombreEscena, "Nivel1", StringComparison.OrdinalIgnoreCase))
            return catalogo.musicaNivel1;
        if (string.Equals(nombreEscena, "Nivel2", StringComparison.OrdinalIgnoreCase))
            return catalogo.musicaNivel2;
        if (string.Equals(nombreEscena, "Nivel3", StringComparison.OrdinalIgnoreCase))
            return catalogo.musicaNivel3;
        return null;
    }

    IEnumerator TransicionarMusicaRoutine(AudioClip nuevoClip)
    {
        musicaEnTransicion = true;

        if (fuenteMusica.isPlaying && fuenteMusica.volume > 0.005f)
        {
            float volIni = fuenteMusica.volume;
            float t = 0f;
            const float durOut = 0.45f;
            while (t < durOut)
            {
                t += Time.unscaledDeltaTime;
                fuenteMusica.volume = Mathf.Lerp(volIni, 0f, Mathf.Clamp01(t / durOut));
                yield return null;
            }
            fuenteMusica.Stop();
        }

        if (nuevoClip != null)
        {
            fuenteMusica.clip = nuevoClip;
            fuenteMusica.loop = true;
            fuenteMusica.volume = 0f;
            fuenteMusica.Play();

            float volDest = Mathf.Clamp01(catalogo.volumenMusicaFondo);
            float t = 0f;
            const float durIn = 0.9f;
            while (t < durIn)
            {
                t += Time.unscaledDeltaTime;
                fuenteMusica.volume = Mathf.Lerp(0f, volDest, Mathf.Clamp01(t / durIn));
                yield return null;
            }
            fuenteMusica.volume = volDest;
        }

        musicaEnTransicion = false;
        rutinaMusica = null;
    }

    IEnumerator VincularReferenciasTrasUnFrame()
    {
        yield return null;
        VincularGestorHuevos();
        VincularMonitoresEnEscena();
    }

    void ActualizarAmbienteSegunEscena(string nombreEscena)
    {
        if (catalogo == null || fuenteAmbiente == null) return;

        bool esCueva = string.Equals(nombreEscena, "Nivel3", StringComparison.OrdinalIgnoreCase);

        if (rutinaAmbiente != null)
        {
            StopCoroutine(rutinaAmbiente);
            rutinaAmbiente = null;
        }

        if (esCueva && catalogo.ambienteCuevaLatido != null)
        {
            // Solo suena una vez al empezar Nivel3 con fade-in y fade-out suave (sin loop molesto)
            rutinaAmbiente = StartCoroutine(ReproducirIntroCuevaUnaVez());
        }
        else if (fuenteAmbiente.isPlaying)
        {
            rutinaAmbiente = StartCoroutine(FadeYDetenerAmbiente(0.5f));
        }
    }

    IEnumerator ReproducirIntroCuevaUnaVez()
    {
        fuenteAmbiente.Stop();
        fuenteAmbiente.loop = false;
        fuenteAmbiente.clip = catalogo.ambienteCuevaLatido;
        fuenteAmbiente.volume = 0f;
        fuenteAmbiente.Play();

        float volObjetivo = Mathf.Clamp01(catalogo.volumenAmbienteCueva);
        float durTotal = Mathf.Clamp(catalogo.duracionIntroCueva > 0f ? catalogo.duracionIntroCueva : 4.5f, 1.5f, catalogo.ambienteCuevaLatido.length);
        const float fadeIn = 0.65f;
        const float fadeOut = 1.6f;
        float sostenido = Mathf.Max(0.2f, durTotal - fadeIn - fadeOut);

        float t = 0f;
        while (t < fadeIn)
        {
            t += Time.unscaledDeltaTime;
            fuenteAmbiente.volume = Mathf.Lerp(0f, volObjetivo, Mathf.Clamp01(t / fadeIn));
            yield return null;
        }

        fuenteAmbiente.volume = volObjetivo;
        yield return new WaitForSecondsRealtime(sostenido);

        yield return FadeYDetenerAmbiente(fadeOut);
        rutinaAmbiente = null;
    }

    IEnumerator FadeYDetenerAmbiente(float duracion)
    {
        float volInicial = fuenteAmbiente.volume;
        float t = 0f;
        float dur = Mathf.Max(0.05f, duracion);

        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            fuenteAmbiente.volume = Mathf.Lerp(volInicial, 0f, Mathf.Clamp01(t / dur));
            yield return null;
        }

        fuenteAmbiente.volume = 0f;
        fuenteAmbiente.Stop();
    }

    void VincularBotonesUI()
    {
        Button[] botones = FindObjectsByType<Button>(FindObjectsInactive.Include);
        foreach (Button btn in botones)
        {
            if (btn == null) continue;
            if (botonesVinculados.Add(btn))
            {
                btn.onClick.AddListener(ReproducirSonidoBotonMenu);
            }
        }
    }

    void VincularGestorHuevos()
    {
        GestorHuevosMejora gestor = GestorHuevosMejora.Instancia ?? FindAnyObjectByType<GestorHuevosMejora>();
        if (gestor == gestorHuevosVinculado) return;

        DesvincularGestorHuevos();

        if (gestor != null)
        {
            gestorHuevosVinculado = gestor;
            ultimoConteoHuevos = gestor.HuevosRecogidos;
            gestorHuevosVinculado.OnHuevosCambiados += AlCambiarHuevos;
        }
    }

    void DesvincularGestorHuevos()
    {
        if (gestorHuevosVinculado != null)
        {
            gestorHuevosVinculado.OnHuevosCambiados -= AlCambiarHuevos;
            gestorHuevosVinculado = null;
        }
    }

    void AlCambiarHuevos(int actual, int maximo)
    {
        if (actual > ultimoConteoHuevos && actual > 0)
        {
            ReproducirDesbloqueoHuevo();
        }
        ultimoConteoHuevos = actual;
    }

    void VincularMonitoresEnEscena()
    {
        BossGolemAI[] golems = FindObjectsByType<BossGolemAI>(FindObjectsInactive.Exclude);
        foreach (BossGolemAI g in golems)
        {
            if (g != null && g.GetComponent<MonitorAudioGolem>() == null)
            {
                g.gameObject.AddComponent<MonitorAudioGolem>();
            }
        }

        BossPlantaAI[] plantas = FindObjectsByType<BossPlantaAI>(FindObjectsInactive.Exclude);
        foreach (BossPlantaAI p in plantas)
        {
            if (p != null && p.GetComponent<MonitorAudioPlanta>() == null)
            {
                p.gameObject.AddComponent<MonitorAudioPlanta>();
            }
        }

        MovimientoInsecto[] voladores = FindObjectsByType<MovimientoInsecto>(FindObjectsInactive.Exclude);
        foreach (MovimientoInsecto v in voladores)
        {
            if (v != null && v.GetComponent<MonitorAudioVolador>() == null)
            {
                v.gameObject.AddComponent<MonitorAudioVolador>();
            }
        }

        Estalactita[] estalactitas = FindObjectsByType<Estalactita>(FindObjectsInactive.Exclude);
        foreach (Estalactita e in estalactitas)
        {
            if (e != null && e.GetComponent<MonitorAudioEstalactita>() == null)
            {
                e.gameObject.AddComponent<MonitorAudioEstalactita>();
            }
        }

        CambioNivel[] banderas = FindObjectsByType<CambioNivel>(FindObjectsInactive.Exclude);
        foreach (CambioNivel b in banderas)
        {
            if (b != null && b.GetComponent<MonitorAudioBandera>() == null)
            {
                b.gameObject.AddComponent<MonitorAudioBandera>();
            }
        }
    }

    /// <summary>
    /// Llamado desde AtaqueJugador al impactar contra un enemigo o boss con la espada.
    /// Dispara sonidos de daño/muerte de Golem, Planta, Hormigas y Murciélagos sin modificar scripts fuera de Jugador/.
    /// </summary>
    public void NotificarImpactoEnemigo(GameObject objetivoGolpeado)
    {
        if (objetivoGolpeado == null || catalogo == null) return;

        BossGolemAI golem = objetivoGolpeado.GetComponentInParent<BossGolemAI>();
        if (golem != null)
        {
            MonitorAudioGolem mon = golem.GetComponent<MonitorAudioGolem>();
            if (mon == null) mon = golem.gameObject.AddComponent<MonitorAudioGolem>();
            mon.RegistrarGolpeReciente();
            StartCoroutine(ComprobarDanioGolemSiguienteFrame(golem));
            return;
        }

        BossPlantaAI planta = objetivoGolpeado.GetComponentInParent<BossPlantaAI>();
        if (planta != null)
        {
            MonitorAudioPlanta mon = planta.GetComponent<MonitorAudioPlanta>();
            if (mon == null) mon = planta.gameObject.AddComponent<MonitorAudioPlanta>();
            mon.RegistrarGolpeReciente();
            StartCoroutine(ComprobarDanioPlantaSiguienteFrame(planta));
            return;
        }

        MovimientoInsecto volador = objetivoGolpeado.GetComponentInParent<MovimientoInsecto>();
        if (volador != null)
        {
            MonitorAudioVolador mon = volador.GetComponent<MonitorAudioVolador>();
            if (mon == null) mon = volador.gameObject.AddComponent<MonitorAudioVolador>();
            mon.RegistrarGolpeReciente();
            StartCoroutine(ComprobarDanioVoladorSiguienteFrame(volador));
            return;
        }

        VidaEnemigo enemigoBasico = objetivoGolpeado.GetComponentInParent<VidaEnemigo>();
        if (enemigoBasico != null)
        {
            ReproducirDanioEnemigoBasico();
        }
    }

    IEnumerator ComprobarDanioGolemSiguienteFrame(BossGolemAI golem)
    {
        yield return null;
        if (golem != null && !EstaCerrandoAplicacion)
        {
            ReproducirDanioGolem();
        }
    }

    IEnumerator ComprobarDanioPlantaSiguienteFrame(BossPlantaAI planta)
    {
        yield return null;
        if (planta != null && !EstaCerrandoAplicacion)
        {
            ReproducirDanioPlanta();
        }
    }

    IEnumerator ComprobarDanioVoladorSiguienteFrame(MovimientoInsecto volador)
    {
        yield return null;
        if (volador != null && !EstaCerrandoAplicacion)
        {
            ReproducirDanioEnemigoBasico();
        }
    }

    public void ReproducirSonidoBotonMenu()
    {
        if (catalogo == null || catalogo.sonidoBotonMenu == null || fuenteUI == null) return;
        fuenteUI.PlayOneShot(catalogo.sonidoBotonMenu, catalogo.volumenMenus);
    }

    public void ReproducirDesbloqueoHuevo()
    {
        if (catalogo == null || catalogo.sonidoDesbloqueoHuevo == null || fuenteUI == null) return;
        fuenteUI.PlayOneShot(catalogo.sonidoDesbloqueoHuevo, catalogo.volumenHuevo);
    }

    public void ReproducirAvanceNivel()
    {
        if (catalogo == null || catalogo.sonidoAvanceNivel == null || fuenteUI == null) return;
        fuenteUI.PlayOneShot(catalogo.sonidoAvanceNivel, catalogo.volumenAvanceNivel);
    }

    public void ReproducirDanioEnemigoBasico()
    {
        if (catalogo == null || catalogo.enemigoDanio == null || fuenteSFXEnemigos == null) return;
        if (Time.time - ultimoSonidoDanioEnemigo < 0.06f) return;
        ultimoSonidoDanioEnemigo = Time.time;
        fuenteSFXEnemigos.pitch = UnityEngine.Random.Range(0.92f, 1.12f);
        fuenteSFXEnemigos.PlayOneShot(catalogo.enemigoDanio, catalogo.volumenEnemigoDanio);
    }

    public void ReproducirPasoGolem(float factorDistancia)
    {
        if (catalogo == null || catalogo.golemPaso == null || fuentePasosGolem == null) return;
        fuentePasosGolem.pitch = UnityEngine.Random.Range(0.90f, 1.04f);
        fuentePasosGolem.PlayOneShot(catalogo.golemPaso, catalogo.volumenGolemPaso * Mathf.Clamp01(factorDistancia));
    }

    public void ReproducirDanioGolem()
    {
        if (catalogo == null || catalogo.golemDanio == null || fuenteSFXCombate == null) return;
        if (Time.time - ultimoSonidoDanioGolem < 0.14f) return;
        ultimoSonidoDanioGolem = Time.time;
        fuenteSFXCombate.PlayOneShot(catalogo.golemDanio, catalogo.volumenGolemDanio);
    }

    public void ReproducirMuerteGolem()
    {
        DetenerDeteccionGolem();
        if (catalogo == null || catalogo.golemMuerte == null || fuenteSFXCombate == null) return;
        fuenteSFXCombate.PlayOneShot(catalogo.golemMuerte, catalogo.volumenGolemMuerte);
    }

    public void ReproducirDeteccionGolem()
    {
        if (catalogo == null || catalogo.golemDeteccion == null || fuenteDeteccionGolem == null) return;
        fuenteDeteccionGolem.Stop();
        fuenteDeteccionGolem.clip = catalogo.golemDeteccion;
        fuenteDeteccionGolem.volume = catalogo.volumenGolemDeteccion;
        fuenteDeteccionGolem.Play();
    }

    public void DetenerDeteccionGolem()
    {
        if (fuenteDeteccionGolem != null && fuenteDeteccionGolem.isPlaying)
        {
            fuenteDeteccionGolem.Stop();
        }
    }

    public void ReproducirDanioPlanta()
    {
        if (catalogo == null || catalogo.plantaDanio == null || fuenteSFXCombate == null) return;
        if (Time.time - ultimoSonidoDanioPlanta < 0.14f) return;
        ultimoSonidoDanioPlanta = Time.time;
        fuenteSFXCombate.PlayOneShot(catalogo.plantaDanio, catalogo.volumenPlantaDanio);
    }

    public void ReproducirMuertePlanta()
    {
        if (catalogo == null || catalogo.plantaMuerte == null || fuenteSFXCombate == null) return;
        fuenteSFXCombate.PlayOneShot(catalogo.plantaMuerte, catalogo.volumenPlantaMuerte);
    }

    public void ReproducirMuerteVolador()
    {
        if (catalogo == null || catalogo.muerteVolador == null || fuenteSFXCombate == null) return;
        fuenteSFXCombate.PlayOneShot(catalogo.muerteVolador, catalogo.volumenMuerteVolador);
    }

    public void ReproducirCaidaEstalactita(float factorDistancia)
    {
        if (catalogo == null || catalogo.estalactitaCaida == null || fuenteEstalactitas == null) return;
        fuenteEstalactitas.pitch = UnityEngine.Random.Range(0.88f, 1.12f);
        fuenteEstalactitas.PlayOneShot(catalogo.estalactitaCaida, catalogo.volumenEstalactita * Mathf.Clamp01(factorDistancia));
    }
}

/// <summary>
/// Monitor ligero añadido en tiempo de ejecución a BossGolemAI para sus pasos pesados y muerte.
/// </summary>
public class MonitorAudioGolem : MonoBehaviour
{
    private const float INTERVALO_PASO = 0.62f;
    private const float DISTANCIA_MAXIMA_AUDIBLE = 28f;

    private BossGolemAI golemAI;
    private Rigidbody rb;
    private Animator anim;
    private bool tieneParamCaminando = false;
    private Transform jugador;
    private float proximoPaso = 0f;
    private float ultimoGolpeRecibido = -10f;
    private bool deteccionReproducida = false;

    void Start()
    {
        golemAI = GetComponent<BossGolemAI>();
        rb = GetComponent<Rigidbody>();
        anim = GetComponentInChildren<Animator>(true);
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            foreach (AnimatorControllerParameter p in anim.parameters)
            {
                if (p.name == "Caminando" && p.type == AnimatorControllerParameterType.Bool)
                {
                    tieneParamCaminando = true;
                    break;
                }
            }
        }

        GameObject pObj = GameObject.FindGameObjectWithTag("Player");
        if (pObj != null) jugador = pObj.transform;
    }

    public void RegistrarGolpeReciente()
    {
        ultimoGolpeRecibido = Time.time;
    }

    void Update()
    {
        if (rb == null || GestorAudioJuego.Instancia == null) return;

        if (jugador == null)
        {
            GameObject pObj = GameObject.FindGameObjectWithTag("Player");
            if (pObj != null) jugador = pObj.transform;
        }

        // Disparar el audio de detección UNA ÚNICA VEZ al detectar al jugador y acercarse a él
        if (!deteccionReproducida && jugador != null && golemAI != null)
        {
            float diffX = jugador.position.x - transform.position.x;
            float distanciaActual = Mathf.Abs(diffX);
            float dirJugador = Mathf.Sign(diffX);
            float umbralAcercamiento = Mathf.Max(golemAI.velocidadPatrulla + 0.4f, golemAI.velocidad * 0.85f);

            bool detectadoYAcercandose =
                distanciaActual <= golemAI.distanciaDeteccion &&
                (
                    (dirJugador != 0f && rb.linearVelocity.x * dirJugador >= umbralAcercamiento) ||
                    distanciaActual <= golemAI.distanciaAtaque + 0.5f
                );

            if (detectadoYAcercandose)
            {
                deteccionReproducida = true;
                GestorAudioJuego.Instancia.ReproducirDeteccionGolem();
            }
        }

        bool caminando = tieneParamCaminando
            ? anim.GetBool("Caminando")
            : (Mathf.Abs(rb.linearVelocity.x) > 0.6f && Mathf.Abs(rb.linearVelocity.y) < 0.25f);

        if (!caminando)
        {
            proximoPaso = Mathf.Min(proximoPaso, Time.time + 0.12f);
            return;
        }

        if (Time.time < proximoPaso) return;

        float distancia = jugador != null ? Mathf.Abs(jugador.position.x - transform.position.x) : 0f;
        if (distancia <= DISTANCIA_MAXIMA_AUDIBLE)
        {
            float atenuacion = Mathf.Lerp(1f, 0.15f, Mathf.Clamp01(distancia / DISTANCIA_MAXIMA_AUDIBLE));
            GestorAudioJuego.Instancia.ReproducirPasoGolem(atenuacion);
        }

        proximoPaso = Time.time + INTERVALO_PASO;
    }

    void OnDestroy()
    {
        if (GestorAudioJuego.EstaCerrandoAplicacion || !gameObject.scene.isLoaded) return;
        if (Time.time - ultimoGolpeRecibido <= 0.35f)
        {
            GestorAudioJuego.Instancia?.ReproducirMuerteGolem();
        }
    }
}

/// <summary>
/// Monitor ligero añadido en tiempo de ejecución a BossPlantaAI para disparar su sonido de muerte.
/// </summary>
public class MonitorAudioPlanta : MonoBehaviour
{
    private float ultimoGolpeRecibido = -10f;

    public void RegistrarGolpeReciente()
    {
        ultimoGolpeRecibido = Time.time;
    }

    void OnDestroy()
    {
        if (GestorAudioJuego.EstaCerrandoAplicacion || !gameObject.scene.isLoaded) return;
        if (Time.time - ultimoGolpeRecibido <= 0.35f)
        {
            GestorAudioJuego.Instancia?.ReproducirMuertePlanta();
        }
    }
}

/// <summary>
/// Monitor ligero añadido en tiempo de ejecución a MovimientoInsecto para disparar su sonido de muerte.
/// </summary>
public class MonitorAudioVolador : MonoBehaviour
{
    private float ultimoGolpeRecibido = -10f;

    public void RegistrarGolpeReciente()
    {
        ultimoGolpeRecibido = Time.time;
    }

    void OnDestroy()
    {
        if (GestorAudioJuego.EstaCerrandoAplicacion || !gameObject.scene.isLoaded) return;
        if (Time.time - ultimoGolpeRecibido <= 0.35f)
        {
            GestorAudioJuego.Instancia?.ReproducirMuerteVolador();
        }
    }
}

/// <summary>
/// Monitor ligero añadido en tiempo de ejecución a cada Estalactita para emitir sonido al caer.
/// </summary>
public class MonitorAudioEstalactita : MonoBehaviour
{
    private const float DISTANCIA_MAXIMA_AUDIBLE = 26f;

    private Renderer rend;
    private Transform jugador;
    private float ultimoY;
    private bool sonidoDisparadoEnEstaCaida = false;

    void Start()
    {
        rend = GetComponent<Renderer>();
        ultimoY = transform.position.y;
        GameObject pObj = GameObject.FindGameObjectWithTag("Player");
        if (pObj != null) jugador = pObj.transform;
    }

    void LateUpdate()
    {
        float yActual = transform.position.y;
        bool visible = rend == null || rend.enabled;

        if (!visible || yActual > ultimoY + 0.5f)
        {
            sonidoDisparadoEnEstaCaida = false;
        }
        else if (!sonidoDisparadoEnEstaCaida && yActual < ultimoY - 0.02f)
        {
            sonidoDisparadoEnEstaCaida = true;

            if (jugador == null)
            {
                GameObject pObj = GameObject.FindGameObjectWithTag("Player");
                if (pObj != null) jugador = pObj.transform;
            }

            float dist = jugador != null ? Mathf.Abs(jugador.position.x - transform.position.x) : 0f;
            if (dist <= DISTANCIA_MAXIMA_AUDIBLE)
            {
                float atenuacion = Mathf.Lerp(1f, 0.2f, Mathf.Clamp01(dist / DISTANCIA_MAXIMA_AUDIBLE));
                GestorAudioJuego.Instancia?.ReproducirCaidaEstalactita(atenuacion);
            }
        }

        ultimoY = yActual;
    }
}

/// <summary>
/// Monitor ligero añadido en tiempo de ejecución a CambioNivel (bandera) para sonar al avanzar de nivel.
/// </summary>
public class MonitorAudioBandera : MonoBehaviour
{
    private CambioNivel cambioNivel;
    private bool disparado = false;

    void Awake()
    {
        cambioNivel = GetComponent<CambioNivel>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (disparado || !other.CompareTag("Player")) return;

        if (cambioNivel != null && cambioNivel.bloquearMientrasHayaBoss)
        {
            bool hayBossVivo =
                FindAnyObjectByType<BossGolemAI>() != null ||
                FindAnyObjectByType<BossPlantaAI>() != null;
            if (hayBossVivo) return;
        }

        disparado = true;
        GestorAudioJuego.Instancia?.ReproducirAvanceNivel();
    }
}
