using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Barra de vida continua (sin franjas) para los bosses.
/// Aparece automáticamente cuando el jugador entra en combate con el Boss
/// y se destruye al derrotarlo.
/// </summary>
public class BarraVidaBossHUD : MonoBehaviour
{
    private Canvas canvas;
    private RectTransform rellenoRt;
    private Image imagenRelleno;
    private Text textoNombre;

    private float porcentajeObjetivo = 1f;
    private float porcentajeActual = 1f;

    public static BarraVidaBossHUD Crear(string nombreBoss, Color colorBarra)
    {
        GameObject obj = new GameObject("HUD_VidaBoss_" + nombreBoss);
        BarraVidaBossHUD hud = obj.AddComponent<BarraVidaBossHUD>();
        hud.ConstruirInterfaz(nombreBoss, colorBarra);
        hud.Ocultar();
        return hud;
    }

    void ConstruirInterfaz(string nombreBoss, Color colorBarra)
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 52;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        // Marco superior central (entre BarraVidaHUD a la izquierda y GestorHuevosMejora a la derecha)
        GameObject marco = new GameObject("MarcoBarraBoss");
        marco.transform.SetParent(transform, false);
        RectTransform marcoRt = marco.AddComponent<RectTransform>();
        marcoRt.anchorMin = new Vector2(0.5f, 1f);
        marcoRt.anchorMax = new Vector2(0.5f, 1f);
        marcoRt.pivot = new Vector2(0.5f, 1f);
        marcoRt.anchoredPosition = new Vector2(0f, -32f);
        marcoRt.sizeDelta = new Vector2(560f, 58f);

        Image imgMarco = marco.AddComponent<Image>();
        imgMarco.color = new Color(0.06f, 0.07f, 0.1f, 0.84f);
        imgMarco.raycastTarget = false;

        // Nombre del Boss
        GameObject tituloObj = new GameObject("NombreBoss");
        tituloObj.transform.SetParent(marco.transform, false);
        RectTransform tituloRt = tituloObj.AddComponent<RectTransform>();
        tituloRt.anchorMin = new Vector2(0f, 1f);
        tituloRt.anchorMax = new Vector2(1f, 1f);
        tituloRt.pivot = new Vector2(0.5f, 1f);
        tituloRt.anchoredPosition = new Vector2(0f, -4f);
        tituloRt.sizeDelta = new Vector2(-24f, 22f);

        textoNombre = tituloObj.AddComponent<Text>();
        textoNombre.text = nombreBoss.ToUpperInvariant();
        textoNombre.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textoNombre.fontSize = 15;
        textoNombre.fontStyle = FontStyle.Bold;
        textoNombre.alignment = TextAnchor.MiddleCenter;
        textoNombre.color = new Color(0.95f, 0.95f, 0.97f, 0.96f);
        textoNombre.raycastTarget = false;

        // Fondo oscuro interior de la barra
        GameObject fondoBarra = new GameObject("FondoBarra");
        fondoBarra.transform.SetParent(marco.transform, false);
        RectTransform fondoRt = fondoBarra.AddComponent<RectTransform>();
        fondoRt.anchorMin = new Vector2(0f, 0f);
        fondoRt.anchorMax = new Vector2(1f, 0f);
        fondoRt.pivot = new Vector2(0.5f, 0f);
        fondoRt.anchoredPosition = new Vector2(0f, 10f);
        fondoRt.sizeDelta = new Vector2(-28f, 20f);

        Image imgFondo = fondoBarra.AddComponent<Image>();
        imgFondo.color = new Color(0.16f, 0.16f, 0.2f, 0.92f);
        imgFondo.raycastTarget = false;

        // Relleno continuo sin franjas (escala suavemente según vidaActual / vidaMaxima)
        GameObject relleno = new GameObject("RellenoVida");
        relleno.transform.SetParent(fondoBarra.transform, false);
        rellenoRt = relleno.AddComponent<RectTransform>();
        rellenoRt.anchorMin = Vector2.zero;
        rellenoRt.anchorMax = Vector2.one;
        rellenoRt.offsetMin = Vector2.zero;
        rellenoRt.offsetMax = Vector2.zero;

        imagenRelleno = relleno.AddComponent<Image>();
        imagenRelleno.color = colorBarra;
        imagenRelleno.raycastTarget = false;
    }

    public void Mostrar()
    {
        if (canvas != null) canvas.enabled = true;
    }

    public void Ocultar()
    {
        if (canvas != null) canvas.enabled = false;
    }

    public void ActualizarVida(float vidaActual, float vidaMaxima)
    {
        porcentajeObjetivo = vidaMaxima > 0f ? Mathf.Clamp01(vidaActual / vidaMaxima) : 0f;
    }

    void Update()
    {
        if (rellenoRt == null) return;

        porcentajeActual = Mathf.MoveTowards(porcentajeActual, porcentajeObjetivo, Time.deltaTime * 2.2f);
        rellenoRt.anchorMax = new Vector2(porcentajeActual, 1f);
    }
}
