using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Singleton persistente que gestiona el volumen global y el brillo de pantalla
/// en todas las escenas del juego sin necesidad de modificar los niveles.
/// </summary>
public class GestorAjustes : MonoBehaviour
{
    public const string KEY_VOLUMEN = "Oru_Ajuste_Volumen";
    public const string KEY_BRILLO = "Oru_Ajuste_Brillo";

    public static GestorAjustes Instancia { get; private set; }

    public float Volumen { get; private set; } = 1f;
    public float Brillo { get; private set; } = 0.5f;

    private Image overlayBrillo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InicializarAlArrancar()
    {
        AsegurarInstancia();
    }

    public static GestorAjustes AsegurarInstancia()
    {
        if (Instancia != null) return Instancia;

        GestorAjustes existente = FindFirstObjectByType<GestorAjustes>();
        if (existente != null)
        {
            Instancia = existente;
            return Instancia;
        }

        GameObject go = new GameObject("GestorAjustes");
        Instancia = go.AddComponent<GestorAjustes>();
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
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        ConstruirOverlayBrillo();
        CargarPreferencias();
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            Instancia = null;
        }
    }

    void ConstruirOverlayBrillo()
    {
        GameObject canvasObj = new GameObject("CanvasBrilloGlobal");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        GameObject panelObj = new GameObject("OverlayBrillo");
        panelObj.transform.SetParent(canvasObj.transform, false);

        RectTransform rt = panelObj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        overlayBrillo = panelObj.AddComponent<Image>();
        overlayBrillo.color = new Color(0f, 0f, 0f, 0f);
        overlayBrillo.raycastTarget = false;
    }

    void CargarPreferencias()
    {
        Volumen = Mathf.Clamp01(PlayerPrefs.GetFloat(KEY_VOLUMEN, 1f));
        Brillo = Mathf.Clamp01(PlayerPrefs.GetFloat(KEY_BRILLO, 0.5f));
        AplicarVolumen();
        AplicarBrillo();
    }

    public void EstablecerVolumen(float nuevoVolumen)
    {
        Volumen = Mathf.Clamp01(nuevoVolumen);
        AplicarVolumen();
        PlayerPrefs.SetFloat(KEY_VOLUMEN, Volumen);
        PlayerPrefs.Save();
    }

    public void EstablecerBrillo(float nuevoBrillo)
    {
        Brillo = Mathf.Clamp01(nuevoBrillo);
        AplicarBrillo();
        PlayerPrefs.SetFloat(KEY_BRILLO, Brillo);
        PlayerPrefs.Save();
    }

    void AplicarVolumen()
    {
        AudioListener.volume = Volumen;
    }

    void AplicarBrillo()
    {
        if (overlayBrillo == null) return;

        // 0.5 = brillo neutro; < 0.5 oscurece (máx 0.72 alpha negro); > 0.5 aclara suavemente (máx 0.28 alpha cálido)
        if (Brillo < 0.5f)
        {
            float factor = (0.5f - Brillo) / 0.5f;
            overlayBrillo.color = new Color(0f, 0f, 0f, factor * 0.72f);
        }
        else if (Brillo > 0.5f)
        {
            float factor = (Brillo - 0.5f) / 0.5f;
            overlayBrillo.color = new Color(1f, 0.98f, 0.94f, factor * 0.28f);
        }
        else
        {
            overlayBrillo.color = new Color(0f, 0f, 0f, 0f);
        }
    }
}
