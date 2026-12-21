using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Aporta estética interactiva y feedback sonoro (hover y clic) a los botones del Menú Principal.
/// </summary>
public class BotonMenuEfectos : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    ISelectHandler,
    IDeselectHandler
{
    [Header("Animación")]
    public float escalaHover = 1.045f;
    public float escalaPresionado = 0.97f;
    public float velocidadAnimacion = 14f;

    [Header("Referencias visuales")]
    public Image imagenFondo;
    public Image barraAcento;
    public Text textoEtiqueta;

    [Header("Paleta normal / hover")]
    public Color colorFondoNormal = new Color(0.08f, 0.12f, 0.13f, 0.86f);
    public Color colorFondoHover = new Color(0.15f, 0.20f, 0.19f, 0.96f);
    public Color colorFondoPresionado = new Color(0.22f, 0.17f, 0.10f, 0.98f);

    public Color colorAcentoNormal = new Color(0.76f, 0.67f, 0.54f, 0.45f);
    public Color colorAcentoHover = new Color(1.00f, 0.74f, 0.28f, 1.00f);

    public Color colorTextoNormal = new Color(0.93f, 0.90f, 0.84f, 1f);
    public Color colorTextoHover = new Color(1.00f, 0.86f, 0.56f, 1f);

    private Action onHoverSfx;
    private Action onClickSfx;
    private Button boton;
    private bool estaHover = false;
    private bool estaPresionado = false;
    private float factorHover = 0f;

    public void Configurar(
        Image fondo,
        Image acento,
        Text etiqueta,
        Action callbackHover,
        Action callbackClick,
        bool esBotonPrincipal = false)
    {
        imagenFondo = fondo;
        barraAcento = acento;
        textoEtiqueta = etiqueta;
        onHoverSfx = callbackHover;
        onClickSfx = callbackClick;

        if (esBotonPrincipal)
        {
            colorFondoNormal = new Color(0.14f, 0.13f, 0.09f, 0.92f);
            colorFondoHover = new Color(0.26f, 0.19f, 0.09f, 0.98f);
            colorAcentoNormal = new Color(0.96f, 0.68f, 0.24f, 0.85f);
            colorAcentoHover = new Color(1.00f, 0.84f, 0.42f, 1.00f);
            colorTextoNormal = new Color(0.99f, 0.94f, 0.82f, 1f);
            colorTextoHover = new Color(1.00f, 0.95f, 0.76f, 1f);
        }

        boton = GetComponent<Button>();
        if (boton != null)
        {
            boton.onClick.RemoveListener(ReproducirClick);
            boton.onClick.AddListener(ReproducirClick);
        }

        AplicarEstadoInmediato();
    }

    void OnDisable()
    {
        estaHover = false;
        estaPresionado = false;
        factorHover = 0f;
        transform.localScale = Vector3.one;
        AplicarEstadoInmediato();
    }

    void Update()
    {
        float objetivoHover = estaHover ? 1f : 0f;
        factorHover = Mathf.MoveTowards(factorHover, objetivoHover, Time.unscaledDeltaTime * velocidadAnimacion);

        float escalaObjetivo = estaPresionado ? escalaPresionado : Mathf.Lerp(1f, escalaHover, factorHover);
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * escalaObjetivo, Time.unscaledDeltaTime * velocidadAnimacion);

        if (imagenFondo != null)
        {
            Color col = estaPresionado
                ? colorFondoPresionado
                : Color.Lerp(colorFondoNormal, colorFondoHover, factorHover);
            imagenFondo.color = col;
        }

        if (barraAcento != null)
        {
            barraAcento.color = Color.Lerp(colorAcentoNormal, colorAcentoHover, factorHover);
        }

        if (textoEtiqueta != null)
        {
            textoEtiqueta.color = Color.Lerp(colorTextoNormal, colorTextoHover, factorHover);
        }
    }

    void AplicarEstadoInmediato()
    {
        if (imagenFondo != null) imagenFondo.color = colorFondoNormal;
        if (barraAcento != null) barraAcento.color = colorAcentoNormal;
        if (textoEtiqueta != null) textoEtiqueta.color = colorTextoNormal;
    }

    void ReproducirClick()
    {
        onClickSfx?.Invoke();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (boton != null && !boton.interactable) return;
        if (!estaHover)
        {
            estaHover = true;
            onHoverSfx?.Invoke();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        estaHover = false;
        estaPresionado = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (boton != null && !boton.interactable) return;
        estaPresionado = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        estaPresionado = false;
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (boton != null && !boton.interactable) return;
        if (!estaHover)
        {
            estaHover = true;
            onHoverSfx?.Invoke();
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        estaHover = false;
        estaPresionado = false;
    }
}
