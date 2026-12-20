using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Gestiona los huevos de dinosaurio recogidos, el aumento de +1 de daño por huevo
/// (persistente entre escenas) y el HUD de contornos/huevos en la esquina superior derecha
/// (extremo opuesto a BarraVidaHUD).
/// </summary>
public class GestorHuevosMejora : MonoBehaviour
{
    public const int MAX_HUEVOS_DEFECTO = 3;

    public static GestorHuevosMejora Instancia { get; private set; }

    [Header("Configuración de progresión")]
    public int maxHuevos = MAX_HUEVOS_DEFECTO;
    [Tooltip("Escenas donde se reinicia el contador de huevos (p. ej. al volver al menú o reintentar Nivel 1).")]
    public string[] escenasReinicio = new[] { "MenuPrincipal", "Nivel1" };

    [Header("Estilo visual del HUD (esquina superior derecha)")]
    public Color colorFondoMarco = new Color(0.06f, 0.07f, 0.1f, 0.8f);
    public Color colorContornoVacio = new Color(0.72f, 0.88f, 1f, 0.72f);
    public Color colorHuevoActivo = Color.white;

    public int HuevosRecogidos { get; private set; }
    public int BonusDanio => HuevosRecogidos;

    public event Action<int, int> OnHuevosCambiados;

    private Canvas canvasHud;
    private Text textoTitulo;
    private readonly List<Image> iconosHuevos = new List<Image>();
    private Sprite spriteContorno;
    private Sprite spriteRelleno;

    private AtaqueJugador ataqueVinculado;
    private int danioBaseRapido = 1;
    private int danioBaseCarga = 3;
    private readonly HashSet<string> idsRecogidos = new HashSet<string>();

    public static GestorHuevosMejora AsegurarInstancia()
    {
        if (Instancia != null) return Instancia;

        GestorHuevosMejora existente = FindFirstObjectByType<GestorHuevosMejora>();
        if (existente != null)
        {
            Instancia = existente;
            return Instancia;
        }

        GameObject go = new GameObject("GestorHuevosMejora");
        Instancia = go.AddComponent<GestorHuevosMejora>();
        return Instancia;
    }

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            // Ya existe un gestor persistente de una escena anterior; evitar duplicados
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        if (maxHuevos <= 0) maxHuevos = MAX_HUEVOS_DEFECTO;

        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        GenerarSpritesHuevo();
        ConstruirInterfazHUD();

        SceneManager.sceneLoaded += AlCargarEscena;
    }

    void Start()
    {
        ActualizarVisibilidadSegunEscena(SceneManager.GetActiveScene().name);
        VincularYAplicarBonusJugador();
        ActualizarHUD();
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            Instancia = null;
        }
    }

    void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (DebeReiniciarEnEscena(escena.name))
        {
            HuevosRecogidos = 0;
            idsRecogidos.Clear();
        }

        ataqueVinculado = null;
        ActualizarVisibilidadSegunEscena(escena.name);
        StartCoroutine(AplicarTrasUnFrame());
    }

    IEnumerator AplicarTrasUnFrame()
    {
        yield return null;
        VincularYAplicarBonusJugador();
        ActualizarHUD();
    }

    bool DebeReiniciarEnEscena(string nombreEscena)
    {
        if (escenasReinicio == null) return false;
        foreach (string s in escenasReinicio)
        {
            if (string.Equals(s, nombreEscena, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    void ActualizarVisibilidadSegunEscena(string nombreEscena)
    {
        if (canvasHud == null) return;
        bool esMenu = string.Equals(nombreEscena, "MenuPrincipal", StringComparison.OrdinalIgnoreCase);
        canvasHud.enabled = !esMenu;
    }

    public void ReiniciarProgreso()
    {
        HuevosRecogidos = 0;
        idsRecogidos.Clear();
        VincularYAplicarBonusJugador();
        ActualizarHUD();
        OnHuevosCambiados?.Invoke(HuevosRecogidos, maxHuevos);
    }

    public bool EstaIdRecogido(string idUnico)
    {
        return !string.IsNullOrEmpty(idUnico) && idsRecogidos.Contains(idUnico);
    }

    public void RecogerHuevo()
    {
        RecogerHuevo(null);
    }

    public bool RecogerHuevo(string idUnico)
    {
        if (!string.IsNullOrEmpty(idUnico) && !idsRecogidos.Add(idUnico))
        {
            return false;
        }

        if (HuevosRecogidos >= maxHuevos) return false;

        int indiceNuevo = HuevosRecogidos;
        HuevosRecogidos++;

        VincularYAplicarBonusJugador();
        ActualizarHUD();
        OnHuevosCambiados?.Invoke(HuevosRecogidos, maxHuevos);

        if (indiceNuevo >= 0 && indiceNuevo < iconosHuevos.Count && iconosHuevos[indiceNuevo] != null)
        {
            StartCoroutine(AnimarPopIcono(iconosHuevos[indiceNuevo].rectTransform));
        }

        Debug.Log($"[GestorHuevosMejora] Huevo recogido ({HuevosRecogidos}/{maxHuevos}). Bonus de daño: +{BonusDanio}");
        return true;
    }

    public void VincularYAplicarBonusJugador()
    {
        AtaqueJugador ataque = FindFirstObjectByType<AtaqueJugador>();
        if (ataque == null) return;

        if (ataqueVinculado != ataque)
        {
            ataqueVinculado = ataque;
            danioBaseRapido = ataque.danioRapido > 0 ? ataque.danioRapido : 1;
            danioBaseCarga = ataque.danioCarga > 0 ? ataque.danioCarga : 3;
        }

        ataqueVinculado.danioRapido = danioBaseRapido + BonusDanio;
        ataqueVinculado.danioCarga = danioBaseCarga + BonusDanio;
    }

    void ConstruirInterfazHUD()
    {
        GameObject hudObj = new GameObject("HUD_HuevosDinosaurio");
        hudObj.transform.SetParent(transform, false);

        canvasHud = hudObj.AddComponent<Canvas>();
        canvasHud.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasHud.sortingOrder = 51;

        CanvasScaler scaler = hudObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        // Panel contenedor superior derecho (ancho adaptable si maxHuevos > 3)
        float anchoPanel = Mathf.Max(236f, 44f + maxHuevos * 52f);
        GameObject panel = new GameObject("MarcoHuevos");
        panel.transform.SetParent(hudObj.transform, false);
        RectTransform panelRt = panel.AddComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(1f, 1f);
        panelRt.anchorMax = new Vector2(1f, 1f);
        panelRt.pivot = new Vector2(1f, 1f);
        panelRt.anchoredPosition = new Vector2(-36f, -32f);
        panelRt.sizeDelta = new Vector2(anchoPanel, 78f);

        Image fondoPanel = panel.AddComponent<Image>();
        fondoPanel.color = colorFondoMarco;
        fondoPanel.raycastTarget = false;

        // Etiqueta superior
        GameObject tituloObj = new GameObject("EtiquetaHuevos");
        tituloObj.transform.SetParent(panel.transform, false);
        RectTransform tituloRt = tituloObj.AddComponent<RectTransform>();
        tituloRt.anchorMin = new Vector2(0f, 1f);
        tituloRt.anchorMax = new Vector2(1f, 1f);
        tituloRt.pivot = new Vector2(0.5f, 1f);
        tituloRt.anchoredPosition = new Vector2(0f, -4f);
        tituloRt.sizeDelta = new Vector2(-24f, 20f);

        textoTitulo = tituloObj.AddComponent<Text>();
        textoTitulo.text = "HUEVOS (+0 ATQ)";
        textoTitulo.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textoTitulo.fontSize = 14;
        textoTitulo.fontStyle = FontStyle.Bold;
        textoTitulo.alignment = TextAnchor.MiddleRight;
        textoTitulo.color = new Color(0.84f, 0.93f, 1f, 0.94f);
        textoTitulo.raycastTarget = false;

        // Contenedor horizontal de los 3 contornos de huevo
        GameObject contObj = new GameObject("ContenedorHuevos");
        contObj.transform.SetParent(panel.transform, false);
        RectTransform contRt = contObj.AddComponent<RectTransform>();
        contRt.anchorMin = new Vector2(0f, 0f);
        contRt.anchorMax = new Vector2(1f, 0f);
        contRt.pivot = new Vector2(0.5f, 0f);
        contRt.anchoredPosition = new Vector2(0f, 8f);
        contRt.sizeDelta = new Vector2(-24f, 44f);

        HorizontalLayoutGroup layout = contObj.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        iconosHuevos.Clear();
        for (int i = 0; i < maxHuevos; i++)
        {
            GameObject slotObj = new GameObject("HuevoSlot_" + (i + 1));
            slotObj.transform.SetParent(contObj.transform, false);
            RectTransform slotRt = slotObj.AddComponent<RectTransform>();
            slotRt.sizeDelta = new Vector2(40f, 44f);

            Image img = slotObj.AddComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.sprite = spriteContorno;
            img.color = colorContornoVacio;
            iconosHuevos.Add(img);
        }
    }

    void ActualizarHUD()
    {
        if (textoTitulo != null)
        {
            textoTitulo.text = BonusDanio > 0
                ? $"HUEVOS (+{BonusDanio} ATQ)"
                : "HUEVOS";
        }

        for (int i = 0; i < iconosHuevos.Count; i++)
        {
            Image img = iconosHuevos[i];
            if (img == null) continue;

            bool recogido = i < HuevosRecogidos;
            img.sprite = recogido ? spriteRelleno : spriteContorno;
            img.color = recogido ? colorHuevoActivo : colorContornoVacio;
        }
    }

    IEnumerator AnimarPopIcono(RectTransform rt)
    {
        if (rt == null) yield break;
        float t = 0f;
        const float duracion = 0.28f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float n = Mathf.Clamp01(t / duracion);
            float escala = 1f + Mathf.Sin(n * Mathf.PI) * 0.38f;
            rt.localScale = Vector3.one * escala;
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    void GenerarSpritesHuevo()
    {
        const int size = 128;
        Texture2D texContorno = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Texture2D texRelleno = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texContorno.filterMode = FilterMode.Bilinear;
        texRelleno.filterMode = FilterMode.Bilinear;

        // Manchas del huevo de dinosaurio (en coordenadas normalizadas dentro del huevo)
        Vector3[] manchas = new[]
        {
            new Vector3(-0.24f,  0.12f, 0.16f),
            new Vector3( 0.22f, -0.18f, 0.18f),
            new Vector3( 0.14f,  0.34f, 0.12f),
            new Vector3(-0.18f, -0.36f, 0.13f),
            new Vector3(-0.02f, -0.05f, 0.11f),
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x / (float)(size - 1)) * 2f - 1f;
                float v = (y / (float)(size - 1)) * 2f - 1f;

                // Ecuación de silueta ovoide (más ancha abajo, más estrecha arriba)
                float factorAncho = Mathf.Lerp(0.76f, 0.56f, (v + 1f) * 0.5f);
                float nx = u / factorAncho;
                float ny = (v + 0.04f) / 0.86f;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);

                // 1) Sprite contorno vacío
                float borde = Mathf.Abs(dist - 0.92f);
                float alphaContorno = Mathf.Clamp01(1f - (borde - 0.045f) / 0.045f);
                float interiorTenue = dist < 0.88f ? 0.10f : 0f;
                Color colContorno = new Color(0.78f, 0.92f, 1f, Mathf.Max(alphaContorno, interiorTenue));
                texContorno.SetPixel(x, y, colContorno);

                // 2) Sprite huevo relleno de dinosaurio con halo azul suave
                if (dist <= 1.08f)
                {
                    if (dist <= 0.95f)
                    {
                        // Sombreado 3D suave
                        float luz = Mathf.Clamp01(0.72f - u * 0.25f + v * 0.22f);
                        Color baseCascaron = new Color(0.92f, 0.95f, 0.98f, 1f) * Mathf.Lerp(0.74f, 1.06f, luz);

                        // Manchas azul-turquesa de dinosaurio
                        float factorMancha = 0f;
                        foreach (Vector3 m in manchas)
                        {
                            float dm = Vector2.Distance(new Vector2(u, v), new Vector2(m.x, m.y));
                            float peso = Mathf.Clamp01(1f - (dm - m.z * 0.7f) / (m.z * 0.45f));
                            factorMancha = Mathf.Max(factorMancha, peso);
                        }

                        Color colMancha = new Color(0.32f, 0.68f, 0.95f, 1f) * Mathf.Lerp(0.78f, 1.05f, luz);
                        Color finalCol = Color.Lerp(baseCascaron, colMancha, factorMancha * 0.85f);

                        // Borde azul luminoso sutil
                        float rim = Mathf.Clamp01((dist - 0.78f) / 0.17f);
                        finalCol = Color.Lerp(finalCol, new Color(0.55f, 0.85f, 1f, 1f), rim * 0.48f);

                        // Brillo especular superior izquierdo
                        float spec = Vector2.Distance(new Vector2(u, v), new Vector2(-0.22f, 0.34f));
                        if (spec < 0.18f)
                        {
                            finalCol = Color.Lerp(finalCol, Color.white, (1f - spec / 0.18f) * 0.55f);
                        }

                        finalCol.a = Mathf.Clamp01((0.96f - dist) / 0.04f);
                        texRelleno.SetPixel(x, y, finalCol);
                    }
                    else
                    {
                        // Aura azul muy suave alrededor del huevo relleno
                        float aura = Mathf.Clamp01(1f - (dist - 0.94f) / 0.14f) * 0.42f;
                        texRelleno.SetPixel(x, y, new Color(0.45f, 0.80f, 1f, aura));
                    }
                }
                else
                {
                    texRelleno.SetPixel(x, y, Color.clear);
                }
            }
        }

        texContorno.Apply();
        texRelleno.Apply();

        spriteContorno = Sprite.Create(texContorno, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        spriteRelleno = Sprite.Create(texRelleno, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
