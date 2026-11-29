using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BarraVidaHUD : MonoBehaviour
{
    [Header("Estilo visual")]
    public Color colorVidaActiva = new Color(0.88f, 0.16f, 0.22f, 1f);
    public Color colorVidaPerdida = new Color(0.18f, 0.18f, 0.22f, 0.85f);
    public Color colorFondoMarco = new Color(0.06f, 0.07f, 0.1f, 0.8f);

    private readonly List<Image> marcas = new List<Image>();
    private ColisionJugador jugadorActual;
    private RectTransform contenedorMarcas;

    void Awake()
    {
        ConstruirInterfaz();
    }

    void OnDestroy()
    {
        if (jugadorActual != null)
        {
            jugadorActual.OnVidaCambiada -= ActualizarBarra;
        }
    }

    public void VincularJugador(ColisionJugador jugador)
    {
        if (jugadorActual != null)
        {
            jugadorActual.OnVidaCambiada -= ActualizarBarra;
        }

        jugadorActual = jugador;
        if (jugadorActual != null)
        {
            jugadorActual.OnVidaCambiada += ActualizarBarra;
            ActualizarBarra(jugadorActual.VidaActual, jugadorActual.vidaMaxima);
        }
    }

    void ConstruirInterfaz()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        // Panel contenedor superior izquierdo
        GameObject panel = new GameObject("MarcoBarraVida");
        panel.transform.SetParent(transform, false);
        RectTransform panelRt = panel.AddComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0f, 1f);
        panelRt.anchorMax = new Vector2(0f, 1f);
        panelRt.pivot = new Vector2(0f, 1f);
        panelRt.anchoredPosition = new Vector2(36f, -32f);
        panelRt.sizeDelta = new Vector2(340f, 64f);

        Image fondoPanel = panel.AddComponent<Image>();
        fondoPanel.color = colorFondoMarco;
        fondoPanel.raycastTarget = false;

        // Etiqueta "VIDA"
        GameObject tituloObj = new GameObject("EtiquetaVida");
        tituloObj.transform.SetParent(panel.transform, false);
        RectTransform tituloRt = tituloObj.AddComponent<RectTransform>();
        tituloRt.anchorMin = new Vector2(0f, 1f);
        tituloRt.anchorMax = new Vector2(1f, 1f);
        tituloRt.pivot = new Vector2(0.5f, 1f);
        tituloRt.anchoredPosition = new Vector2(0f, -4f);
        tituloRt.sizeDelta = new Vector2(0f, 20f);

        Text txt = tituloObj.AddComponent<Text>();
        txt.text = "VIDA";
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = 14;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleLeft;
        txt.color = new Color(0.92f, 0.92f, 0.95f, 0.9f);
        txt.raycastTarget = false;
        tituloRt.offsetMin = new Vector2(14f, tituloRt.offsetMin.y);

        // Contenedor horizontal de las marcas
        GameObject contObj = new GameObject("MarcasVida");
        contObj.transform.SetParent(panel.transform, false);
        contenedorMarcas = contObj.AddComponent<RectTransform>();
        contenedorMarcas.anchorMin = new Vector2(0f, 0f);
        contenedorMarcas.anchorMax = new Vector2(1f, 0f);
        contenedorMarcas.pivot = new Vector2(0.5f, 0f);
        contenedorMarcas.anchoredPosition = new Vector2(0f, 10f);
        contenedorMarcas.sizeDelta = new Vector2(-24f, 26f);

        HorizontalLayoutGroup layout = contObj.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
    }

    void CrearMarcas(int total)
    {
        foreach (Image img in marcas)
        {
            if (img != null) Destroy(img.gameObject);
        }
        marcas.Clear();

        for (int i = 0; i < total; i++)
        {
            GameObject marcaObj = new GameObject("Marca_" + (i + 1));
            marcaObj.transform.SetParent(contenedorMarcas, false);
            Image img = marcaObj.AddComponent<Image>();
            img.color = colorVidaActiva;
            img.raycastTarget = false;
            marcas.Add(img);
        }
    }

    void ActualizarBarra(int vidaActual, int vidaMaxima)
    {
        if (marcas.Count != vidaMaxima)
        {
            CrearMarcas(vidaMaxima);
        }

        for (int i = 0; i < marcas.Count; i++)
        {
            if (marcas[i] != null)
            {
                marcas[i].color = i < vidaActual ? colorVidaActiva : colorVidaPerdida;
            }
        }
    }
}
