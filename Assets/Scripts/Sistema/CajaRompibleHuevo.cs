using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Caja rompible con la espada del jugador (implementa IDaniable).
/// Al destruirse, genera fragmentos y dropea un HuevoDinosaurio con luces suaves azules.
/// </summary>
public class CajaRompibleHuevo : MonoBehaviour, IDaniable
{
    [Header("Resistencia")]
    public int vidaMaxima = 2;
    public float intensidadSacudida = 0.14f;
    public float duracionSacudida = 0.16f;

    [Header("Identificador anti-farmeo (opcional)")]
    [Tooltip("Si se deja vacío, se genera automáticamente por escena, nombre y posición X.")]
    public string idUnicoManual;

    [Header("Estética")]
    public Color colorCaja = new Color(0.54f, 0.39f, 0.24f, 1f);
    public Color colorBrilloPista = new Color(0.28f, 0.68f, 1f, 1f);

    private int vidaActual;
    private bool rota = false;
    private Vector3 posicionInicial;
    private string idUnico;
    private Renderer[] renderers;
    private Coroutine rutinaGolpe;
    private Light luzPista;

    void Awake()
    {
        vidaActual = Mathf.Max(1, vidaMaxima);
        posicionInicial = new Vector3(transform.position.x, transform.position.y, 0.5f);
        transform.position = posicionInicial;

        idUnico = !string.IsNullOrEmpty(idUnicoManual)
            ? idUnicoManual
            : $"{SceneManager.GetActiveScene().name}_{gameObject.name}_{Mathf.RoundToInt(posicionInicial.x * 10f)}";
    }

    void Start()
    {
        // Garantiza que el HUD de huevos y el gestor persistente estén activos en la escena
        GestorHuevosMejora gestor = GestorHuevosMejora.AsegurarInstancia();
        if (gestor.EstaIdRecogido(idUnico))
        {
            // Evita que una caja cuyo huevo ya se recogió reaparezca al morir en Nivel2/Nivel3
            Destroy(gameObject);
            return;
        }

        renderers = GetComponentsInChildren<Renderer>(true);
        AplicarEsteticaCaja();
        CrearLuzPistaSuave();
    }

    void Update()
    {
        if (luzPista != null && !rota)
        {
            float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.2f);
            luzPista.intensity = Mathf.Lerp(0.45f, 0.95f, pulso);
        }
    }

    void AplicarEsteticaCaja()
    {
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            Material mat = r.material;
            if (mat == null) continue;

            if (r.gameObject == gameObject)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", new Vector2(1f, 1f));
                if (mat.HasProperty("_MainTex")) mat.SetTextureScale("_MainTex", new Vector2(1f, 1f));
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colorCaja);
                mat.color = colorCaja;
            }
        }
    }

    void CrearLuzPistaSuave()
    {
        GameObject luzObj = new GameObject("LuzPistaHuevo");
        luzObj.transform.SetParent(transform, false);
        luzObj.transform.localPosition = new Vector3(0f, 0.15f, -0.55f);
        luzPista = luzObj.AddComponent<Light>();
        luzPista.type = LightType.Point;
        luzPista.color = colorBrilloPista;
        luzPista.intensity = 0.7f;
        luzPista.range = 2.6f;
        luzPista.shadows = LightShadows.None;
    }

    public void RecibirDanio(int cantidad)
    {
        if (rota || cantidad <= 0) return;

        vidaActual -= cantidad;
        Debug.Log($"[CajaRompibleHuevo] {gameObject.name} golpeada (-{cantidad}). Resistencia: {vidaActual}");

        if (vidaActual <= 0)
        {
            RomperCaja();
            return;
        }

        if (rutinaGolpe != null) StopCoroutine(rutinaGolpe);
        rutinaGolpe = StartCoroutine(FeedbackGolpe());
    }

    IEnumerator FeedbackGolpe()
    {
        EstablecerEmision(colorBrilloPista * 0.9f);
        float t = 0f;
        while (t < duracionSacudida)
        {
            t += Time.deltaTime;
            float offsetX = Mathf.Sin(t * 70f) * intensidadSacudida * (1f - t / duracionSacudida);
            transform.position = new Vector3(posicionInicial.x + offsetX, posicionInicial.y, 0.5f);
            yield return null;
        }
        transform.position = posicionInicial;
        EstablecerEmision(Color.black);
        rutinaGolpe = null;
    }

    void EstablecerEmision(Color col)
    {
        if (renderers == null) return;
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            Material mat = r.material;
            if (mat != null && mat.HasProperty("_EmissionColor"))
            {
                if (col.maxColorComponent > 0.01f) mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", col);
            }
        }
    }

    void RomperCaja()
    {
        rota = true;
        Vector3 centro = new Vector3(transform.position.x, transform.position.y, 0.5f);

        GenerarFragmentos(centro);
        HuevoDinosaurio.CrearEn(centro + Vector3.up * 0.15f, idUnico);

        Destroy(gameObject);
    }

    void GenerarFragmentos(Vector3 centro)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        for (int i = 0; i < 8; i++)
        {
            GameObject trozo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            trozo.name = "FragmentoCaja";
            Destroy(trozo.GetComponent<Collider>());
            trozo.transform.position = centro + new Vector3(
                Random.Range(-0.35f, 0.35f),
                Random.Range(-0.25f, 0.35f),
                Random.Range(-0.15f, 0.15f)
            );
            trozo.transform.localScale = Vector3.one * Random.Range(0.18f, 0.30f);

            Renderer r = trozo.GetComponent<Renderer>();
            if (r != null)
            {
                Material m = new Material(shader);
                Color col = (i % 3 == 0) ? new Color(0.36f, 0.56f, 0.24f, 1f) : colorCaja;
                m.color = col;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                r.material = m;
            }

            Vector3 vel = new Vector3(
                Random.Range(-3.2f, 3.2f),
                Random.Range(2.4f, 5.0f),
                Random.Range(-0.6f, 0.6f)
            );
            trozo.AddComponent<ParticulaEfimera>().Inicializar(vel, Random.Range(0.45f, 0.72f), 9.8f);
        }
    }
}
