using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Controlador principal del Menú de "Oru, el último huevo".
/// Construye la estética temática, el fondo animado con partículas, los submenús
/// (Iniciar juego, Historia, Ajustes e Instrucciones) y el sistema de sonidos de interfaz.
/// </summary>
public class MenuPrincipalController : MonoBehaviour
{
    private const string TITULO_JUEGO = "Oru, el último huevo";

    private const string TEXTO_HISTORIA =
        "Hace mucho, los dinosaurios vivían bajo el cuidado de la Gran Madre, un ser colosal enterrado bajo el mundo. " +
        "Su latido hacía crecer la hierba, correr los ríos y mantener unidas las montañas. Ya nadie la recuerda. " +
        "Los dinosaurios que quedan creen que el mundo siempre estuvo ahí, y por eso no entienden por qué todo se apaga.\n\n" +
        "Eres Oru, un dinosaurio pequeño y ágil, de cola larga y ojos grandes. Despiertas solo, sin recordar de dónde vienes, " +
        "con un único objeto contigo: un fragmento de cáscara que late muy suavemente.";

    private const string TEXTO_INSTRUCCIONES =
        "<color=#FFBD4A><b>MOVIMIENTO</b></color>\n" +
        "  • <b>A / D</b> o <b>Flechas Izquierda / Derecha</b>: Desplázate por el escenario.\n\n" +
        "<color=#FFBD4A><b>SALTO Y DOBLE SALTO</b></color>\n" +
        "  • <b>Espacio</b>: Salta obstáculos. Pulsa de nuevo en el aire para hacer un doble salto.\n\n" +
        "<color=#FFBD4A><b>COMBATE CON ESPADA</b></color>\n" +
        "  • <b>Retroceso (Backspace)</b>: Ataque rápido con la espada (en el suelo).\n" +
        "  • <b>3x Enter (rápido)</b>: Ataque cargado 360° de gran daño en el suelo (con tiempo de recarga).\n\n" +
        "<color=#FFBD4A><b>SUPERVIVENCIA Y MEJORAS</b></color>\n" +
        "  • <b>Vida</b>: Tienes 5 marcas de salud. Derrota enemigos para obtener orbes rojos de curación.\n" +
        "  • <b>Huevos de dinosaurio</b>: Rompe las cajas iluminadas para recoger huevos y aumentar tu daño.\n" +
        "  • <b>Meta</b>: Llega hasta la bandera de cada nivel y derrota a los jefes que custodian el camino.";

    [Header("Navegación")]
    public string escenaPrimerNivel = "Nivel1";

    [Header("Fondo del Menú")]
    [Tooltip("Opcional: si arrastras aquí un vídeo (.mp4 / .webm) convertido desde tu GIF, se reproducirá en bucle.")]
    public VideoClip videoFondo;
    [Tooltip("Nombre del recurso de imagen dentro de Resources si no se asigna vídeo.")]
    public string nombreRecursoFondo = "FondoMenuOru";

    [Header("Sonidos de Interfaz")]
    public AudioClip sonidoHover;
    public AudioClip sonidoClick;
    public AudioClip sonidoVolver;
    public AudioClip sonidoIniciar;
    [Range(0f, 1f)] public float volumenHover = 0.55f;
    [Range(0f, 1f)] public float volumenClick = 0.78f;

    // Referencias internas de UI
    private Canvas canvasPrincipal;
    private Font fuenteUI;
    private AudioSource fuenteAudio;
    private RectTransform fondoAnimadoRt;
    private RenderTexture renderTexVideo;

    private GameObject panelMenuPrincipal;
    private GameObject panelModoJuego;
    private GameObject panelHistoria;
    private GameObject panelAjustes;
    private GameObject panelInstrucciones;
    private GameObject panelActivo;

    private Text textoPorcentajeVolumen;
    private Text textoPorcentajeBrillo;

    private Sprite spriteBotonMarco;
    private Sprite spritePanelMarco;
    private Sprite spriteParticula;
    private Sprite spriteDegradadoDerecho;
    private Sprite spriteBarraSlider;
    private Sprite spriteHandleSlider;

    private AudioClip clipClickNeutro;
    private AudioClip clipVolverNeutro;

    private bool cargandoNivel = false;

    private class ParticulaLuciernaga
    {
        public RectTransform rt;
        public Image img;
        public Vector2 velocidad;
        public float fase;
        public float freqPulso;
        public float alphaMax;
        public float amplitudX;
    }

    private readonly List<ParticulaLuciernaga> particulas = new List<ParticulaLuciernaga>();

    // Paleta inspirada en el arte de Oru (bosque sombrío + cáscara marfil + ámbar brillante)
    private static readonly Color ColorMarfil = new Color(0.95f, 0.91f, 0.84f, 1f);
    private static readonly Color ColorMarfilSuave = new Color(0.84f, 0.80f, 0.73f, 0.92f);
    private static readonly Color ColorAmbar = new Color(0.98f, 0.72f, 0.25f, 1f);
    private static readonly Color ColorPanelFondo = new Color(0.06f, 0.09f, 0.10f, 0.92f);

    void Awake()
    {
        GestorAjustes.AsegurarInstancia();

        fuenteAudio = GetComponent<AudioSource>();
        if (fuenteAudio == null)
        {
            fuenteAudio = gameObject.AddComponent<AudioSource>();
        }
        fuenteAudio.playOnAwake = false;
        fuenteAudio.loop = false;
        fuenteAudio.spatialBlend = 0f;

        fuenteUI = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        GenerarSpritesProcedurales();
        GenerarClipsClickNeutros();
    }

    void Start()
    {
        // Asegura que al volver al menú principal el progreso de huevos quede en 0
        if (GestorHuevosMejora.Instancia != null)
        {
            GestorHuevosMejora.Instancia.ReiniciarProgreso();
        }

        ConstruirMenuCompleto();
        MostrarPanel(panelMenuPrincipal);
    }

    void OnDestroy()
    {
        if (renderTexVideo != null)
        {
            renderTexVideo.Release();
            Destroy(renderTexVideo);
        }
    }

    void Update()
    {
        AnimarFondoYParticulas();

        // Permite volver al menú principal pulsando Escape desde cualquier submenú
        if (!cargandoNivel && panelActivo != null && panelActivo != panelMenuPrincipal)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ReproducirSonidoVolver();
                MostrarPanel(panelMenuPrincipal);
            }
        }
    }

    // =========================================================================
    // CONSTRUCCIÓN DE LA INTERFAZ
    // =========================================================================

    void ConstruirMenuCompleto()
    {
        // Buscar SOLO un Canvas que pertenezca a esta escena (evita coger CanvasBrilloGlobal de GestorAjustes u otros DontDestroyOnLoad sin GraphicRaycaster)
        canvasPrincipal = null;
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (c != null && c.gameObject.scene == gameObject.scene)
            {
                canvasPrincipal = c;
                if (c.name == "Canvas") break;
            }
        }

        if (canvasPrincipal == null)
        {
            GameObject cObj = new GameObject("Canvas");
            canvasPrincipal = cObj.AddComponent<Canvas>();
            canvasPrincipal.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler sc = cObj.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f);
            sc.matchWidthOrHeight = 0.5f;
            cObj.AddComponent<GraphicRaycaster>();
        }
        else
        {
            if (canvasPrincipal.GetComponent<GraphicRaycaster>() == null)
            {
                canvasPrincipal.gameObject.AddComponent<GraphicRaycaster>();
            }

            // Limpiamos los hijos antiguos (excepto IrisTransicion si existiera) para evitar solapamientos
            List<Transform> hijos = new List<Transform>();
            for (int i = 0; i < canvasPrincipal.transform.childCount; i++)
            {
                Transform hijo = canvasPrincipal.transform.GetChild(i);
                if (hijo.GetComponent<IrisTransicion>() == null)
                {
                    hijos.Add(hijo);
                }
            }
            foreach (Transform h in hijos)
            {
                Destroy(h.gameObject);
            }
        }

        ConstruirFondo(canvasPrincipal.transform);
        ConstruirParticulasLuciernagas(canvasPrincipal.transform);
        ConstruirVignetteDerecha(canvasPrincipal.transform);
        ConstruirColumnaPrincipal(canvasPrincipal.transform);
        ConstruirPanelModoJuego(canvasPrincipal.transform);
        ConstruirPanelHistoria(canvasPrincipal.transform);
        ConstruirPanelAjustes(canvasPrincipal.transform);
        ConstruirPanelInstrucciones(canvasPrincipal.transform);

        // Si hubiera un IrisTransicion en el Canvas, lo dejamos siempre por encima pero sin bloquear clics
        IrisTransicion iris = canvasPrincipal.GetComponentInChildren<IrisTransicion>(true);
        if (iris != null)
        {
            iris.transform.SetAsLastSibling();
            Image imgIris = iris.GetComponent<Image>();
            if (imgIris != null) imgIris.raycastTarget = false;
        }
    }

    void ConstruirFondo(Transform padre)
    {
        GameObject contenedor = CrearRect("FondoContenedor", padre, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image baseOscura = contenedor.AddComponent<Image>();
        baseOscura.color = new Color(0.04f, 0.06f, 0.07f, 1f);
        baseOscura.raycastTarget = false;

        GameObject capaMedia = CrearRect("FondoArte", contenedor.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        fondoAnimadoRt = capaMedia.GetComponent<RectTransform>();
        RawImage raw = capaMedia.AddComponent<RawImage>();
        raw.raycastTarget = false;
        raw.color = Color.white;

        AspectRatioFitter fitter = capaMedia.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fitter.aspectRatio = 16f / 9f;

        if (videoFondo != null)
        {
            int w = videoFondo.width > 0 ? (int)videoFondo.width : 1280;
            int h = videoFondo.height > 0 ? (int)videoFondo.height : 720;
            renderTexVideo = new RenderTexture(w, h, 0);
            raw.texture = renderTexVideo;
            fitter.aspectRatio = (float)w / Mathf.Max(1, h);

            VideoPlayer vp = capaMedia.AddComponent<VideoPlayer>();
            vp.clip = videoFondo;
            vp.isLooping = true;
            vp.audioOutputMode = VideoAudioOutputMode.None;
            vp.renderMode = VideoRenderMode.RenderTexture;
            vp.targetTexture = renderTexVideo;
            vp.Play();
        }
        else
        {
            Texture2D tex = Resources.Load<Texture2D>(nombreRecursoFondo);
            if (tex != null)
            {
                raw.texture = tex;
                fitter.aspectRatio = (float)tex.width / Mathf.Max(1, tex.height);
            }
            else
            {
                raw.color = new Color(0.06f, 0.10f, 0.11f, 1f);
            }
        }
    }

    void ConstruirParticulasLuciernagas(Transform padre)
    {
        GameObject capa = CrearRect("LuciernagasAmbiente", padre, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        particulas.Clear();

        for (int i = 0; i < 20; i++)
        {
            GameObject pObj = new GameObject("Luciernaga_" + i);
            pObj.transform.SetParent(capa.transform, false);
            RectTransform rt = pObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);

            float tam = Random.Range(7f, 18f);
            rt.sizeDelta = new Vector2(tam, tam);
            rt.anchoredPosition = new Vector2(Random.Range(-960f, 960f), Random.Range(-540f, 540f));

            Image img = pObj.AddComponent<Image>();
            img.sprite = spriteParticula;
            img.raycastTarget = false;
            img.color = new Color(1f, 0.88f, 0.56f, 0f);

            particulas.Add(new ParticulaLuciernaga
            {
                rt = rt,
                img = img,
                velocidad = new Vector2(Random.Range(-8f, 8f), Random.Range(10f, 26f)),
                fase = Random.Range(0f, Mathf.PI * 2f),
                freqPulso = Random.Range(0.9f, 2.2f),
                alphaMax = Random.Range(0.28f, 0.72f),
                amplitudX = Random.Range(8f, 24f)
            });
        }
    }

    void ConstruirVignetteDerecha(Transform padre)
    {
        GameObject vig = CrearRect("DegradadoLegibilidad", padre, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image img = vig.AddComponent<Image>();
        img.sprite = spriteDegradadoDerecho;
        img.color = Color.white;
        img.raycastTarget = false;
    }

    void ConstruirColumnaPrincipal(Transform padre)
    {
        // Columna alineada a la derecha para dejar a Oru completamente visible a la izquierda
        panelMenuPrincipal = CrearRect(
            "PanelMenuPrincipal",
            padre,
            new Vector2(1f, 0.5f),
            new Vector2(1f, 0.5f),
            new Vector2(-410f, 0f),
            new Vector2(640f, 860f)
        );

        // Título principal
        GameObject tituloObj = CrearRect(
            "TituloJuego",
            panelMenuPrincipal.transform,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -110f),
            new Vector2(620f, 150f)
        );

        Text txtTitulo = tituloObj.AddComponent<Text>();
        txtTitulo.text = TITULO_JUEGO;
        txtTitulo.font = fuenteUI;
        txtTitulo.fontSize = 54;
        txtTitulo.fontStyle = FontStyle.Bold;
        txtTitulo.alignment = TextAnchor.MiddleCenter;
        txtTitulo.horizontalOverflow = HorizontalWrapMode.Wrap;
        txtTitulo.verticalOverflow = VerticalWrapMode.Overflow;
        txtTitulo.color = ColorMarfil;
        txtTitulo.raycastTarget = false;

        Outline bordeTitulo = tituloObj.AddComponent<Outline>();
        bordeTitulo.effectColor = new Color(0.03f, 0.05f, 0.06f, 0.92f);
        bordeTitulo.effectDistance = new Vector2(2f, -2f);

        Shadow sombraTitulo = tituloObj.AddComponent<Shadow>();
        sombraTitulo.effectColor = new Color(0f, 0f, 0f, 0.75f);
        sombraTitulo.effectDistance = new Vector2(0f, -6f);

        // Línea decorativa ámbar bajo el título
        CrearLineaDecorativa(panelMenuPrincipal.transform, new Vector2(0f, -200f), 380f);

        // Contenedor de botones del menú principal
        GameObject contBotones = CrearRect(
            "ContenedorBotones",
            panelMenuPrincipal.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -75f),
            new Vector2(460f, 470f)
        );

        VerticalLayoutGroup vlg = contBotones.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 22f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        CrearBotonTematico("BotonIniciarJuego", "INICIAR JUEGO", null, contBotones.transform, 440f, 82f, true, () =>
        {
            MostrarPanel(panelModoJuego);
        }, ReproducirSonidoClick);

        CrearBotonTematico("BotonHistoria", "HISTORIA", null, contBotones.transform, 440f, 74f, false, () =>
        {
            MostrarPanel(panelHistoria);
        }, ReproducirSonidoClick);

        CrearBotonTematico("BotonAjustes", "AJUSTES", null, contBotones.transform, 440f, 74f, false, () =>
        {
            MostrarPanel(panelAjustes);
        }, ReproducirSonidoClick);

        CrearBotonTematico("BotonInstrucciones", "INSTRUCCIONES", null, contBotones.transform, 440f, 74f, false, () =>
        {
            MostrarPanel(panelInstrucciones);
        }, ReproducirSonidoClick);
    }

    void ConstruirPanelModoJuego(Transform padre)
    {
        panelModoJuego = CrearMarcoSubmenu("PanelModoJuego", "INICIAR JUEGO", padre, 620f, 520f, out Transform cuerpo);

        VerticalLayoutGroup vlg = cuerpo.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 24f;
        vlg.padding = new RectOffset(20, 20, 24, 10);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;

        CrearBotonTematico("BotonJugarSolo", "JUGAR SOLO", "Aventura para un jugador", cuerpo, 460f, 92f, true, () =>
        {
            IniciarJuegoSolo();
        }, ReproducirSonidoIniciar);

        CrearBotonTematico("BotonJugarEquipo", "JUGAR EN EQUIPO", "Modo cooperativo (próximamente)", cuerpo, 460f, 92f, false, () =>
        {
            // Reservado para el modo cooperativo futuro
            Debug.Log("[MenuPrincipal] Jugar en equipo estará disponible próximamente.");
        }, ReproducirSonidoClick);

        CrearBotonVolver(panelModoJuego.transform);
    }

    void ConstruirPanelHistoria(Transform padre)
    {
        panelHistoria = CrearMarcoSubmenu("PanelHistoria", "HISTORIA", padre, 920f, 640f, out Transform cuerpo);

        GameObject textoObj = CrearRect(
            "TextoHistoria",
            cuerpo,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero
        );
        RectTransform rt = textoObj.GetComponent<RectTransform>();
        rt.offsetMin = new Vector2(36f, 20f);
        rt.offsetMax = new Vector2(-36f, -12f);

        Text txt = textoObj.AddComponent<Text>();
        txt.text = TEXTO_HISTORIA;
        txt.font = fuenteUI;
        txt.fontSize = 27;
        txt.fontStyle = FontStyle.Normal;
        txt.alignment = TextAnchor.MiddleLeft;
        txt.lineSpacing = 1.38f;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.color = ColorMarfil;
        txt.raycastTarget = false;

        Shadow s = textoObj.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.55f);
        s.effectDistance = new Vector2(1f, -2f);

        CrearBotonVolver(panelHistoria.transform);
    }

    void ConstruirPanelAjustes(Transform padre)
    {
        panelAjustes = CrearMarcoSubmenu("PanelAjustes", "AJUSTES", padre, 740f, 470f, out Transform cuerpo);

        VerticalLayoutGroup vlg = cuerpo.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 36f;
        vlg.padding = new RectOffset(44, 44, 34, 20);
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;

        GestorAjustes ajustes = GestorAjustes.AsegurarInstancia();

        CrearFilaSlider(
            "FilaVolumen",
            "VOLUMEN",
            ajustes.Volumen,
            cuerpo,
            out textoPorcentajeVolumen,
            val =>
            {
                GestorAjustes.AsegurarInstancia().EstablecerVolumen(val);
                if (textoPorcentajeVolumen != null)
                {
                    textoPorcentajeVolumen.text = Mathf.RoundToInt(val * 100f) + "%";
                }
            }
        );

        CrearFilaSlider(
            "FilaBrillo",
            "BRILLO",
            ajustes.Brillo,
            cuerpo,
            out textoPorcentajeBrillo,
            val =>
            {
                GestorAjustes.AsegurarInstancia().EstablecerBrillo(val);
                if (textoPorcentajeBrillo != null)
                {
                    textoPorcentajeBrillo.text = Mathf.RoundToInt(val * 100f) + "%";
                }
            }
        );

        CrearBotonVolver(panelAjustes.transform);
    }

    void ConstruirPanelInstrucciones(Transform padre)
    {
        panelInstrucciones = CrearMarcoSubmenu("PanelInstrucciones", "INSTRUCCIONES", padre, 940f, 710f, out Transform cuerpo);

        GameObject textoObj = CrearRect(
            "TextoInstrucciones",
            cuerpo,
            Vector2.zero,
            Vector2.one,
            Vector2.zero,
            Vector2.zero
        );
        RectTransform rt = textoObj.GetComponent<RectTransform>();
        rt.offsetMin = new Vector2(36f, 16f);
        rt.offsetMax = new Vector2(-36f, -8f);

        Text txt = textoObj.AddComponent<Text>();
        txt.text = TEXTO_INSTRUCCIONES;
        txt.font = fuenteUI;
        txt.fontSize = 23;
        txt.fontStyle = FontStyle.Normal;
        txt.supportRichText = true;
        txt.alignment = TextAnchor.MiddleLeft;
        txt.lineSpacing = 1.24f;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.color = ColorMarfil;
        txt.raycastTarget = false;

        Shadow s = textoObj.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.55f);
        s.effectDistance = new Vector2(1f, -2f);

        CrearBotonVolver(panelInstrucciones.transform);
    }

    // =========================================================================
    // COMPONENTES REUTILIZABLES DE UI
    // =========================================================================

    GameObject CrearMarcoSubmenu(string nombre, string titulo, Transform padre, float ancho, float alto, out Transform cuerpo)
    {
        // Capa modal oscura translúcida detrás de la tarjeta
        GameObject overlay = CrearRect(nombre, padre, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image fondoOscuro = overlay.AddComponent<Image>();
        fondoOscuro.color = new Color(0.02f, 0.04f, 0.04f, 0.68f);

        // Tarjeta centrada con marco temático
        GameObject tarjeta = CrearRect(
            "Tarjeta_" + nombre,
            overlay.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(ancho, alto)
        );

        Image imgTarjeta = tarjeta.AddComponent<Image>();
        imgTarjeta.sprite = spritePanelMarco;
        imgTarjeta.type = Image.Type.Sliced;
        imgTarjeta.color = ColorPanelFondo;

        // Cabecera
        GameObject tituloObj = CrearRect(
            "Titulo_" + nombre,
            tarjeta.transform,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0f, -52f),
            new Vector2(ancho - 80f, 64f)
        );

        Text txtTitulo = tituloObj.AddComponent<Text>();
        txtTitulo.text = titulo;
        txtTitulo.font = fuenteUI;
        txtTitulo.fontSize = 38;
        txtTitulo.fontStyle = FontStyle.Bold;
        txtTitulo.alignment = TextAnchor.MiddleCenter;
        txtTitulo.color = ColorAmbar;
        txtTitulo.raycastTarget = false;

        Shadow s = tituloObj.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.7f);
        s.effectDistance = new Vector2(0f, -3f);

        CrearLineaDecorativa(tarjeta.transform, new Vector2(0f, -96f), ancho * 0.55f);

        // Cuerpo de contenido (deja espacio arriba para el título y abajo para el botón Volver)
        GameObject cuerpoObj = CrearRect("Cuerpo_" + nombre, tarjeta.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform cuerpoRt = cuerpoObj.GetComponent<RectTransform>();
        cuerpoRt.offsetMin = new Vector2(18f, 118f);
        cuerpoRt.offsetMax = new Vector2(-18f, -112f);
        cuerpo = cuerpoObj.transform;

        overlay.SetActive(false);
        return overlay;
    }

    void CrearBotonVolver(Transform panelOverlay)
    {
        Transform tarjeta = panelOverlay.GetChild(0);
        GameObject btn = CrearBotonTematico(
            "BotonVolver",
            "VOLVER",
            null,
            tarjeta,
            260f,
            64f,
            false,
            () => MostrarPanel(panelMenuPrincipal),
            ReproducirSonidoVolver
        );

        RectTransform rt = btn.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 32f);
    }

    GameObject CrearBotonTematico(
        string nombre,
        string etiqueta,
        string subtitulo,
        Transform padre,
        float ancho,
        float alto,
        bool esPrincipal,
        UnityEngine.Events.UnityAction accionClick,
        System.Action sonidoClickCallback)
    {
        GameObject btnObj = CrearRect(
            nombre,
            padre,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            new Vector2(ancho, alto)
        );

        Image fondo = btnObj.AddComponent<Image>();
        fondo.sprite = spriteBotonMarco;
        fondo.type = Image.Type.Sliced;

        Button btn = btnObj.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        if (accionClick != null)
        {
            btn.onClick.AddListener(accionClick);
        }

        // Barra vertical de acento luminoso a la izquierda (estilo espada/ojos de Oru)
        GameObject acentoObj = CrearRect(
            "BarraAcento",
            btnObj.transform,
            new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f),
            new Vector2(14f, 0f),
            new Vector2(6f, alto - 24f)
        );
        Image imgAcento = acentoObj.AddComponent<Image>();
        imgAcento.raycastTarget = false;

        // Etiqueta principal
        GameObject txtObj = CrearRect(
            "Etiqueta",
            btnObj.transform,
            Vector2.zero,
            Vector2.one,
            new Vector2(6f, string.IsNullOrEmpty(subtitulo) ? 0f : 11f),
            Vector2.zero
        );
        Text txt = txtObj.AddComponent<Text>();
        txt.text = etiqueta;
        txt.font = fuenteUI;
        txt.fontSize = esPrincipal ? 28 : 24;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = ColorMarfil;
        txt.raycastTarget = false;

        Shadow s = txtObj.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.65f);
        s.effectDistance = new Vector2(0f, -2f);

        // Subtítulo opcional (usado en Jugar solo / Jugar en equipo)
        if (!string.IsNullOrEmpty(subtitulo))
        {
            GameObject subObj = CrearRect(
                "Subtitulo",
                btnObj.transform,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(6f, 20f),
                new Vector2(0f, 26f)
            );
            Text txtSub = subObj.AddComponent<Text>();
            txtSub.text = subtitulo;
            txtSub.font = fuenteUI;
            txtSub.fontSize = 15;
            txtSub.fontStyle = FontStyle.Italic;
            txtSub.alignment = TextAnchor.MiddleCenter;
            txtSub.color = ColorMarfilSuave;
            txtSub.raycastTarget = false;
        }

        BotonMenuEfectos efectos = btnObj.AddComponent<BotonMenuEfectos>();
        efectos.Configurar(fondo, imgAcento, txt, ReproducirSonidoHover, sonidoClickCallback, esPrincipal);

        return btnObj;
    }

    void CrearFilaSlider(
        string nombre,
        string etiqueta,
        float valorInicial,
        Transform padre,
        out Text textoPorcentaje,
        UnityEngine.Events.UnityAction<float> alCambiar)
    {
        GameObject fila = new GameObject(nombre);
        fila.transform.SetParent(padre, false);
        RectTransform filaRt = fila.AddComponent<RectTransform>();
        filaRt.sizeDelta = new Vector2(0f, 84f);

        LayoutElement le = fila.AddComponent<LayoutElement>();
        le.preferredHeight = 84f;

        // Etiqueta izquierda
        GameObject lblObj = CrearRect("Etiqueta", fila.transform, new Vector2(0f, 1f), new Vector2(0.7f, 1f), new Vector2(0f, -16f), new Vector2(0f, 32f));
        RectTransform lblRt = lblObj.GetComponent<RectTransform>();
        lblRt.pivot = new Vector2(0f, 0.5f);
        lblRt.offsetMin = new Vector2(0f, lblRt.offsetMin.y);
        lblRt.offsetMax = new Vector2(0f, lblRt.offsetMax.y);

        Text lbl = lblObj.AddComponent<Text>();
        lbl.text = etiqueta;
        lbl.font = fuenteUI;
        lbl.fontSize = 24;
        lbl.fontStyle = FontStyle.Bold;
        lbl.alignment = TextAnchor.MiddleLeft;
        lbl.color = ColorMarfil;
        lbl.raycastTarget = false;

        // Porcentaje derecha
        GameObject pctObj = CrearRect("Porcentaje", fila.transform, new Vector2(0.7f, 1f), new Vector2(1f, 1f), new Vector2(0f, -16f), new Vector2(0f, 32f));
        RectTransform pctRt = pctObj.GetComponent<RectTransform>();
        pctRt.pivot = new Vector2(1f, 0.5f);
        pctRt.offsetMin = new Vector2(0f, pctRt.offsetMin.y);
        pctRt.offsetMax = new Vector2(0f, pctRt.offsetMax.y);

        textoPorcentaje = pctObj.AddComponent<Text>();
        textoPorcentaje.text = Mathf.RoundToInt(valorInicial * 100f) + "%";
        textoPorcentaje.font = fuenteUI;
        textoPorcentaje.fontSize = 24;
        textoPorcentaje.fontStyle = FontStyle.Bold;
        textoPorcentaje.alignment = TextAnchor.MiddleRight;
        textoPorcentaje.color = ColorAmbar;
        textoPorcentaje.raycastTarget = false;

        // Slider
        GameObject sliderObj = CrearRect("Slider_" + nombre, fila.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 20f), new Vector2(0f, 32f));
        RectTransform sliderRt = sliderObj.GetComponent<RectTransform>();
        sliderRt.offsetMin = new Vector2(0f, 4f);
        sliderRt.offsetMax = new Vector2(0f, 36f);

        Slider slider = sliderObj.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;

        // Fondo de la barra
        GameObject bgObj = CrearRect("Background", sliderObj.transform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 12f));
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.offsetMin = new Vector2(0f, -6f);
        bgRt.offsetMax = new Vector2(0f, 6f);
        Image bgImg = bgObj.AddComponent<Image>();
        bgImg.sprite = spriteBarraSlider;
        bgImg.type = Image.Type.Sliced;
        bgImg.color = new Color(0.16f, 0.21f, 0.22f, 1f);

        // Fill Area
        GameObject fillArea = CrearRect("Fill Area", sliderObj.transform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 12f));
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.offsetMin = new Vector2(0f, -6f);
        faRt.offsetMax = new Vector2(0f, 6f);

        GameObject fillObj = CrearRect("Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image fillImg = fillObj.AddComponent<Image>();
        fillImg.sprite = spriteBarraSlider;
        fillImg.type = Image.Type.Sliced;
        fillImg.color = ColorAmbar;

        // Handle Area
        GameObject handleArea = CrearRect("Handle Slide Area", sliderObj.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        haRt.offsetMin = new Vector2(12f, 0f);
        haRt.offsetMax = new Vector2(-12f, 0f);

        GameObject handleObj = CrearRect("Handle", handleArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
        Image handleImg = handleObj.AddComponent<Image>();
        handleImg.sprite = spriteHandleSlider;
        handleImg.color = ColorMarfil;

        slider.fillRect = fillObj.GetComponent<RectTransform>();
        slider.handleRect = handleObj.GetComponent<RectTransform>();
        slider.targetGraphic = handleImg;
        slider.SetValueWithoutNotify(valorInicial);

        if (alCambiar != null)
        {
            slider.onValueChanged.AddListener(alCambiar);
        }
    }

    void CrearLineaDecorativa(Transform padre, Vector2 posicion, float ancho)
    {
        GameObject linea = CrearRect(
            "LineaDecorativa",
            padre,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            posicion,
            new Vector2(ancho, 3f)
        );
        Image img = linea.AddComponent<Image>();
        img.color = new Color(ColorAmbar.r, ColorAmbar.g, ColorAmbar.b, 0.72f);
        img.raycastTarget = false;
    }

    static GameObject CrearRect(string nombre, Transform padre, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        return go;
    }

    // =========================================================================
    // NAVEGACIÓN Y ACCIONES
    // =========================================================================

    void MostrarPanel(GameObject objetivo)
    {
        panelActivo = objetivo;
        if (panelMenuPrincipal != null) panelMenuPrincipal.SetActive(objetivo == panelMenuPrincipal);
        if (panelModoJuego != null) panelModoJuego.SetActive(objetivo == panelModoJuego);
        if (panelHistoria != null) panelHistoria.SetActive(objetivo == panelHistoria);
        if (panelAjustes != null) panelAjustes.SetActive(objetivo == panelAjustes);
        if (panelInstrucciones != null) panelInstrucciones.SetActive(objetivo == panelInstrucciones);
    }

    public void AbrirPanelIniciarJuego()
    {
        MostrarPanel(panelModoJuego);
    }

    public void IniciarJuego()
    {
        IniciarJuegoSolo();
    }

    public void IniciarJuegoSolo()
    {
        if (cargandoNivel) return;
        cargandoNivel = true;

        if (GestorHuevosMejora.Instancia != null)
        {
            GestorHuevosMejora.Instancia.ReiniciarProgreso();
        }

        IrisTransicion iris = FindFirstObjectByType<IrisTransicion>();
        if (iris != null)
        {
            iris.CambiarEscena(escenaPrimerNivel);
        }
        else
        {
            StartCoroutine(CargarNivelConRetardoSonido());
        }
    }

    IEnumerator CargarNivelConRetardoSonido()
    {
        // Pequeña pausa para que se escuche el sonido de inicio antes de cambiar de escena
        yield return new WaitForSecondsRealtime(0.22f);
        SceneManager.LoadScene(escenaPrimerNivel);
    }

    public void SalirJuego()
    {
        Debug.Log("Saliendo del juego...");
        Application.Quit();
    }

    // =========================================================================
    // AUDIO DE INTERFAZ
    // =========================================================================

    void ReproducirSonidoHover()
    {
        if (fuenteAudio == null || sonidoHover == null) return;
        fuenteAudio.pitch = Random.Range(0.97f, 1.03f);
        fuenteAudio.PlayOneShot(sonidoHover, volumenHover);
    }

    void ReproducirSonidoClick()
    {
        if (fuenteAudio == null) return;
        AudioClip clip = sonidoClick != null ? sonidoClick : clipClickNeutro;
        if (clip == null) return;
        fuenteAudio.pitch = 1f;
        fuenteAudio.PlayOneShot(clip, volumenClick);
    }

    void ReproducirSonidoVolver()
    {
        if (fuenteAudio == null) return;
        AudioClip clip = sonidoVolver != null ? sonidoVolver : clipVolverNeutro;
        if (clip == null) return;
        fuenteAudio.pitch = 1f;
        fuenteAudio.PlayOneShot(clip, volumenClick * 0.9f);
    }

    void ReproducirSonidoIniciar()
    {
        if (fuenteAudio == null) return;
        AudioClip clip = sonidoIniciar != null ? sonidoIniciar : clipClickNeutro;
        if (clip == null) return;
        fuenteAudio.pitch = 1.06f;
        fuenteAudio.PlayOneShot(clip, volumenClick);
    }

    void GenerarClipsClickNeutros()
    {
        clipClickNeutro = CrearClipClickSuave("ClickNeutroUI", 0.055f, 340f, 170f, 0.55f);
        clipVolverNeutro = CrearClipClickSuave("VolverNeutroUI", 0.055f, 250f, 130f, 0.48f);
    }

    AudioClip CrearClipClickSuave(string nombre, float duracion, float freqInicio, float freqFin, float amplitud)
    {
        const int sampleRate = 44100;
        int totalSamples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duracion));
        float[] datos = new float[totalSamples];
        float fase = 0f;

        for (int i = 0; i < totalSamples; i++)
        {
            float t = i / (float)totalSamples;
            // Envolvente corta con ataque muy suave (evita chasquidos) y decaimiento exponencial limpio
            float ataque = Mathf.Clamp01(t / 0.06f);
            float decaimiento = Mathf.Exp(-t * 7.5f);
            float env = ataque * decaimiento;

            float freq = Mathf.Lerp(freqInicio, freqFin, t);
            fase += 2f * Mathf.PI * freq / sampleRate;

            // Tono fundamental cálido + armónico muy tenue para un clic táctil neutro
            float onda = Mathf.Sin(fase) * 0.82f + Mathf.Sin(fase * 2.15f) * 0.18f;
            datos[i] = onda * env * amplitud;
        }

        AudioClip clip = AudioClip.Create(nombre, totalSamples, 1, sampleRate, false);
        clip.SetData(datos, 0);
        return clip;
    }

    // =========================================================================
    // ANIMACIÓN AMBIENTAL (FONDO + LUCIÉRNAGAS)
    // =========================================================================

    void AnimarFondoYParticulas()
    {
        float t = Time.unscaledTime;

        if (fondoAnimadoRt != null)
        {
            // Respiración muy sutil para dar vida al fondo
            float escala = 1.03f + Mathf.Sin(t * 0.35f) * 0.018f;
            fondoAnimadoRt.localScale = new Vector3(escala, escala, 1f);
            fondoAnimadoRt.anchoredPosition = new Vector2(
                Mathf.Sin(t * 0.22f) * 10f,
                Mathf.Cos(t * 0.18f) * 6f
            );
        }

        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < particulas.Count; i++)
        {
            ParticulaLuciernaga p = particulas[i];
            if (p.rt == null || p.img == null) continue;

            Vector2 pos = p.rt.anchoredPosition;
            pos.y += p.velocidad.y * dt;
            pos.x += (p.velocidad.x + Mathf.Sin(t * 0.8f + p.fase) * p.amplitudX) * dt;

            if (pos.y > 580f)
            {
                pos.y = -580f;
                pos.x = Random.Range(-960f, 960f);
            }
            if (pos.x < -1000f) pos.x = 1000f;
            if (pos.x > 1000f) pos.x = -1000f;

            p.rt.anchoredPosition = pos;

            float pulso = 0.5f + 0.5f * Mathf.Sin(t * p.freqPulso + p.fase);
            Color c = p.img.color;
            c.a = pulso * p.alphaMax;
            p.img.color = c;
        }
    }

    // =========================================================================
    // GENERACIÓN DE SPRITES PROCEDURALES (9-SLICE Y EFECTOS)
    // =========================================================================

    void GenerarSpritesProcedurales()
    {
        spriteBotonMarco = CrearSpriteMarcoRedondeado(64, 10, 2, new Color(1f, 1f, 1f, 1f), new Color(0.95f, 0.80f, 0.52f, 0.58f));
        spritePanelMarco = CrearSpriteMarcoRedondeado(64, 14, 2, new Color(1f, 1f, 1f, 1f), new Color(0.96f, 0.74f, 0.32f, 0.65f));
        spriteBarraSlider = CrearSpriteMarcoRedondeado(32, 6, 0, Color.white, Color.white);
        spriteHandleSlider = CrearSpriteCirculoSuave(48, 0.86f, 0.98f);
        spriteParticula = CrearSpriteCirculoSuave(32, 0.0f, 1.0f);
        spriteDegradadoDerecho = CrearSpriteDegradadoDerecho();
    }

    Sprite CrearSpriteMarcoRedondeado(int size, int radio, int grosorBorde, Color colorRelleno, Color colorBorde)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        float r = radio;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (size - 1 - r)));
                float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (size - 1 - r)));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);

                if (dist > r + 0.5f)
                {
                    tex.SetPixel(x, y, Color.clear);
                }
                else
                {
                    float aa = Mathf.Clamp01(r + 0.5f - dist);
                    bool esBorde = grosorBorde > 0 && (
                        dist >= r - grosorBorde ||
                        x < grosorBorde || x >= size - grosorBorde ||
                        y < grosorBorde || y >= size - grosorBorde
                    );

                    Color col = esBorde ? colorBorde : colorRelleno;
                    col.a *= aa;
                    tex.SetPixel(x, y, col);
                }
            }
        }

        tex.Apply();
        Vector4 border = new Vector4(radio + 2, radio + 2, radio + 2, radio + 2);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    Sprite CrearSpriteCirculoSuave(int size, float radioInterior, float radioExterior)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x / (float)(size - 1)) * 2f - 1f;
                float v = (y / (float)(size - 1)) * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v);
                float a = 1f - Mathf.SmoothStep(radioInterior, radioExterior, d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    Sprite CrearSpriteDegradadoDerecho()
    {
        const int width = 256;
        const int height = 4;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int x = 0; x < width; x++)
        {
            float t = x / (float)(width - 1);
            // Izquierda transparente (para ver a Oru), derecha oscura suave (para legibilidad de los botones)
            float factor = Mathf.SmoothStep(0.36f, 0.92f, t);
            Color col = new Color(0.03f, 0.05f, 0.06f, factor * 0.84f);
            for (int y = 0; y < height; y++)
            {
                tex.SetPixel(x, y, col);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
    }
}
