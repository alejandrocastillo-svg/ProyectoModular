using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Gestor global persistente de audio para Insedious.
/// Se inicializa automáticamente al arrancar el juego sin necesidad de modificar escenas (.unity).
/// Gestiona: ambiente de Nivel3, botones de menú, recogida de huevos, pasos/daño/muerte del Golem
/// y muerte de enemigos voladores (incluidos los invocados dinámicamente por BossPlanta).
/// </summary>
public class GestorAudioJuego : MonoBehaviour
{
    public static GestorAudioJuego Instancia { get; private set; }
    public static bool EstaCerrandoAplicacion { get; private set; }

    private const string RUTA_CATALOGO_RESOURCES = "CatalogoAudioInsedious";

    private CatalogoAudio catalogo;
    private AudioSource fuenteAmbiente;
    private AudioSource fuenteUI;
    private AudioSource fuenteSFXCombate;
    private AudioSource fuentePasosGolem;

    private Coroutine rutinaFadeAmbiente;
    private GestorHuevosMejora gestorHuevosVinculado;
    private int ultimoConteoHuevos = 0;
    private float ultimoSonidoDanioGolem = -10f;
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
        fuenteAmbiente = CrearFuente2D("FuenteAmbiente", loop: true, ignorePause: false);
        fuenteUI = CrearFuente2D("FuenteUI", loop: false, ignorePause: true);
        fuenteSFXCombate = CrearFuente2D("FuenteSFXCombate", loop: false, ignorePause: false);
        fuentePasosGolem = CrearFuente2D("FuentePasosGolem", loop: false, ignorePause: false);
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
        ActualizarAmbienteSegunEscena(nombreEscena);
        VincularBotonesUI();
        StartCoroutine(VincularReferenciasTrasUnFrame());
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

        if (esCueva && catalogo.ambienteCuevaLatido != null)
        {
            if (fuenteAmbiente.clip != catalogo.ambienteCuevaLatido || !fuenteAmbiente.isPlaying)
            {
                fuenteAmbiente.clip = catalogo.ambienteCuevaLatido;
                fuenteAmbiente.volume = 0f;
                fuenteAmbiente.Play();
            }
            IniciarFadeAmbiente(catalogo.volumenAmbienteCueva, 1.25f, detenerAlFinal: false);
        }
        else if (fuenteAmbiente.isPlaying)
        {
            IniciarFadeAmbiente(0f, 0.7f, detenerAlFinal: true);
        }
    }

    void IniciarFadeAmbiente(float volumenObjetivo, float duracion, bool detenerAlFinal)
    {
        if (rutinaFadeAmbiente != null) StopCoroutine(rutinaFadeAmbiente);
        rutinaFadeAmbiente = StartCoroutine(FadeAmbienteRoutine(volumenObjetivo, duracion, detenerAlFinal));
    }

    IEnumerator FadeAmbienteRoutine(float volumenObjetivo, float duracion, bool detenerAlFinal)
    {
        float volInicial = fuenteAmbiente.volume;
        float t = 0f;
        float dur = Mathf.Max(0.05f, duracion);

        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            fuenteAmbiente.volume = Mathf.Lerp(volInicial, volumenObjetivo, Mathf.Clamp01(t / dur));
            yield return null;
        }

        fuenteAmbiente.volume = volumenObjetivo;
        if (detenerAlFinal && volumenObjetivo <= 0.001f)
        {
            fuenteAmbiente.Stop();
        }
        rutinaFadeAmbiente = null;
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

        MovimientoInsecto[] voladores = FindObjectsByType<MovimientoInsecto>(FindObjectsInactive.Exclude);
        foreach (MovimientoInsecto v in voladores)
        {
            if (v != null && v.GetComponent<MonitorAudioVolador>() == null)
            {
                v.gameObject.AddComponent<MonitorAudioVolador>();
            }
        }
    }

    /// <summary>
    /// Llamado desde AtaqueJugador al impactar contra un enemigo o boss con la espada.
    /// Permite disparar Golem_Damaged, Rock_Golem_Death y flyer monster death sin modificar scripts fuera de Jugador/.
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

        MovimientoInsecto volador = objetivoGolpeado.GetComponentInParent<MovimientoInsecto>();
        if (volador != null)
        {
            MonitorAudioVolador mon = volador.GetComponent<MonitorAudioVolador>();
            if (mon == null) mon = volador.gameObject.AddComponent<MonitorAudioVolador>();
            mon.RegistrarGolpeReciente();
        }
    }

    IEnumerator ComprobarDanioGolemSiguienteFrame(BossGolemAI golem)
    {
        yield return null;
        // Si el Golem sigue vivo tras el golpe, reproducir daño; si murió, MonitorAudioGolem ya reprodujo su muerte.
        if (golem != null && !EstaCerrandoAplicacion)
        {
            ReproducirDanioGolem();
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
        if (catalogo == null || catalogo.golemMuerte == null || fuenteSFXCombate == null) return;
        fuenteSFXCombate.PlayOneShot(catalogo.golemMuerte, catalogo.volumenGolemMuerte);
    }

    public void ReproducirMuerteVolador()
    {
        if (catalogo == null || catalogo.muerteVolador == null || fuenteSFXCombate == null) return;
        fuenteSFXCombate.PlayOneShot(catalogo.muerteVolador, catalogo.volumenMuerteVolador);
    }
}

/// <summary>
/// Monitor ligero añadido en tiempo de ejecución a BossGolemAI para sus pasos pesados y muerte.
/// </summary>
public class MonitorAudioGolem : MonoBehaviour
{
    private const float INTERVALO_PASO = 0.62f;
    private const float DISTANCIA_MAXIMA_AUDIBLE = 28f;

    private Rigidbody rb;
    private Animator anim;
    private bool tieneParamCaminando = false;
    private Transform jugador;
    private float proximoPaso = 0f;
    private float ultimoGolpeRecibido = -10f;

    void Start()
    {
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

        bool caminando = tieneParamCaminando
            ? anim.GetBool("Caminando")
            : (Mathf.Abs(rb.linearVelocity.x) > 0.6f && Mathf.Abs(rb.linearVelocity.y) < 0.25f);

        if (!caminando)
        {
            proximoPaso = Mathf.Min(proximoPaso, Time.time + 0.12f);
            return;
        }

        if (Time.time < proximoPaso) return;

        if (jugador == null)
        {
            GameObject pObj = GameObject.FindGameObjectWithTag("Player");
            if (pObj != null) jugador = pObj.transform;
        }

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
