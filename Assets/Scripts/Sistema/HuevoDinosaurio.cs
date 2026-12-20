using System.Collections;
using UnityEngine;

/// <summary>
/// Huevo de dinosaurio pequeño dropeado al romper una caja especial.
/// Emite luces azules muy suaves y otorga +1 de daño al jugador al recogerlo.
/// </summary>
public class HuevoDinosaurio : MonoBehaviour
{
    public float amplitudFlotacion = 0.14f;
    public float velocidadFlotacion = 2.6f;
    public float velocidadRotacion = 45f;
    public float retardoRecogida = 0.25f;
    public string idUnico;

    private Vector3 posicionBase;
    private float tiempoSpawn;
    private Light luzAzul;
    private Transform haloTransform;
    private bool recogido = false;

    void Start()
    {
        posicionBase = new Vector3(transform.position.x, transform.position.y, 0.5f);
        transform.position = posicionBase;
        tiempoSpawn = Time.time;
    }

    void Update()
    {
        float edad = Time.time - tiempoSpawn;

        // Pequeño salto inicial al salir de la caja rota
        float saltoInicial = 0f;
        if (edad < 0.35f)
        {
            float p = edad / 0.35f;
            saltoInicial = Mathf.Sin(p * Mathf.PI) * 0.45f;
        }

        float offsetY = Mathf.Sin(Time.time * velocidadFlotacion) * amplitudFlotacion + saltoInicial;
        transform.position = new Vector3(posicionBase.x, posicionBase.y + offsetY, 0.5f);
        transform.Rotate(0f, velocidadRotacion * Time.deltaTime, 0f, Space.World);

        // Pulso muy suave en la luz azul y el aura
        float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.8f);
        if (luzAzul != null)
        {
            luzAzul.intensity = Mathf.Lerp(1.35f, 2.25f, pulso);
        }
        if (haloTransform != null)
        {
            float s = Mathf.Lerp(1.22f, 1.38f, pulso);
            haloTransform.localScale = Vector3.one * s;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (recogido) return;
        if (Time.time - tiempoSpawn < retardoRecogida) return;
        if (!other.CompareTag("Player")) return;

        recogido = true;
        GestorHuevosMejora.AsegurarInstancia().RecogerHuevo(idUnico);
        CrearDestelloRecogida(transform.position);
        Destroy(gameObject);
    }

    public static HuevoDinosaurio CrearEn(Vector3 posicionOrigen, string idUnicoHuevo = null)
    {
        GameObject huevoObj = new GameObject("HuevoDinosaurio");
        float yObjetivo = Mathf.Max(posicionOrigen.y, 0.75f);
        huevoObj.transform.position = new Vector3(posicionOrigen.x, yObjetivo, 0.5f);
        huevoObj.transform.localScale = Vector3.one;

        // Malla ovoide de huevo pequeño
        MeshFilter mf = huevoObj.AddComponent<MeshFilter>();
        mf.sharedMesh = CrearMallaHuevo(0.24f, 0.34f, 18, 14);

        MeshRenderer mr = huevoObj.AddComponent<MeshRenderer>();
        Shader shaderLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material matHuevo = new Material(shaderLit);
        matHuevo.mainTexture = CrearTexturaHuevoDinosaurio();
        if (matHuevo.HasProperty("_BaseMap")) matHuevo.SetTexture("_BaseMap", matHuevo.mainTexture);
        if (matHuevo.HasProperty("_BaseColor")) matHuevo.SetColor("_BaseColor", Color.white);
        if (matHuevo.HasProperty("_Smoothness")) matHuevo.SetFloat("_Smoothness", 0.62f);
        if (matHuevo.HasProperty("_EmissionColor"))
        {
            matHuevo.EnableKeyword("_EMISSION");
            matHuevo.SetColor("_EmissionColor", new Color(0.18f, 0.45f, 0.85f) * 0.65f);
        }
        mr.material = matHuevo;

        // Collider trigger para recogerlo al tocarlo
        SphereCollider col = huevoObj.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.85f;

        // Luz puntual azul muy suave
        GameObject luzObj = new GameObject("LuzSuaveAzul");
        luzObj.transform.SetParent(huevoObj.transform, false);
        luzObj.transform.localPosition = new Vector3(0f, 0.08f, -0.25f);
        Light luz = luzObj.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(0.38f, 0.76f, 1f, 1f);
        luz.intensity = 1.8f;
        luz.range = 4.2f;
        luz.shadows = LightShadows.None;

        // Aura translúcida azul muy suave alrededor del huevo
        GameObject haloObj = new GameObject("HaloAzulSuave");
        haloObj.transform.SetParent(huevoObj.transform, false);
        haloObj.transform.localPosition = Vector3.zero;
        haloObj.transform.localScale = Vector3.one * 1.28f;
        MeshFilter haloMf = haloObj.AddComponent<MeshFilter>();
        haloMf.sharedMesh = mf.sharedMesh;
        MeshRenderer haloMr = haloObj.AddComponent<MeshRenderer>();
        Shader shaderUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
        Material matHalo = new Material(shaderUnlit);
        ConfigurarMaterialTransparente(matHalo, new Color(0.42f, 0.80f, 1f, 0.22f));
        haloMr.material = matHalo;
        haloMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        haloMr.receiveShadows = false;

        HuevoDinosaurio comp = huevoObj.AddComponent<HuevoDinosaurio>();
        comp.idUnico = idUnicoHuevo;
        comp.luzAzul = luz;
        comp.haloTransform = haloObj.transform;
        return comp;
    }

    static void ConfigurarMaterialTransparente(Material mat, Color color)
    {
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        mat.color = color;
        mat.renderQueue = 3000;
    }

    static Mesh CrearMallaHuevo(float radioX, float radioY, int segLon, int segLat)
    {
        Mesh mesh = new Mesh { name = "MallaHuevoDinosaurio" };
        int vertCount = (segLon + 1) * (segLat + 1);
        Vector3[] verts = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];
        int[] tris = new int[segLon * segLat * 6];

        int idx = 0;
        for (int lat = 0; lat <= segLat; lat++)
        {
            float v = lat / (float)segLat;
            float phi = v * Mathf.PI;
            float sinPhi = Mathf.Sin(phi);
            float cosPhi = Mathf.Cos(phi);

            // Perfil ovoide: más redondeado abajo (cosPhi < 0) y ligeramente afinado arriba (cosPhi > 0)
            float perfilOvoide = Mathf.Lerp(1.08f, 0.78f, (cosPhi + 1f) * 0.5f);

            for (int lon = 0; lon <= segLon; lon++)
            {
                float u = lon / (float)segLon;
                float theta = u * Mathf.PI * 2f;

                float x = Mathf.Cos(theta) * sinPhi * radioX * perfilOvoide;
                float y = cosPhi * radioY;
                float z = Mathf.Sin(theta) * sinPhi * radioX * perfilOvoide;

                verts[idx] = new Vector3(x, y, z);
                uvs[idx] = new Vector2(u, v);
                idx++;
            }
        }

        int t = 0;
        for (int lat = 0; lat < segLat; lat++)
        {
            for (int lon = 0; lon < segLon; lon++)
            {
                int i0 = lat * (segLon + 1) + lon;
                int i1 = i0 + segLon + 1;
                int i2 = i0 + 1;
                int i3 = i1 + 1;

                tris[t++] = i0;
                tris[t++] = i2;
                tris[t++] = i1;

                tris[t++] = i2;
                tris[t++] = i3;
                tris[t++] = i1;
            }
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Texture2D CrearTexturaHuevoDinosaurio()
    {
        const int w = 128;
        const int h = 128;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;

        Color baseCol = new Color(0.93f, 0.96f, 0.99f, 1f);
        Color manchaCol = new Color(0.32f, 0.70f, 0.96f, 1f);

        Vector3[] manchas = new[]
        {
            new Vector3(0.18f, 0.35f, 0.09f),
            new Vector3(0.45f, 0.62f, 0.11f),
            new Vector3(0.72f, 0.30f, 0.10f),
            new Vector3(0.85f, 0.68f, 0.08f),
            new Vector3(0.30f, 0.78f, 0.07f),
            new Vector3(0.60f, 0.48f, 0.08f),
            new Vector3(0.10f, 0.60f, 0.07f),
        };

        for (int y = 0; y < h; y++)
        {
            float v = y / (float)h;
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w;
                float mezcla = 0f;
                foreach (Vector3 m in manchas)
                {
                    float dx = Mathf.Min(Mathf.Abs(u - m.x), 1f - Mathf.Abs(u - m.x));
                    float dy = v - m.y;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float peso = Mathf.Clamp01(1f - (d - m.z * 0.65f) / (m.z * 0.45f));
                    mezcla = Mathf.Max(mezcla, peso);
                }
                tex.SetPixel(x, y, Color.Lerp(baseCol, manchaCol, mezcla * 0.85f));
            }
        }
        tex.Apply();
        return tex;
    }

    static void CrearDestelloRecogida(Vector3 pos)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
        for (int i = 0; i < 6; i++)
        {
            GameObject chispa = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            chispa.name = "ChispaHuevo";
            Destroy(chispa.GetComponent<Collider>());
            chispa.transform.position = new Vector3(pos.x, pos.y, 0.5f);
            chispa.transform.localScale = Vector3.one * 0.14f;

            Renderer r = chispa.GetComponent<Renderer>();
            if (r != null)
            {
                Material m = new Material(shader);
                m.color = new Color(0.55f, 0.88f, 1f, 1f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", m.color);
                r.material = m;
            }

            float ang = (i / 6f) * Mathf.PI * 2f;
            Vector3 vel = new Vector3(Mathf.Cos(ang) * 2.4f, Mathf.Sin(ang) * 2.4f + 1.0f, 0f);
            chispa.AddComponent<ParticulaEfimera>().Inicializar(vel, 0.45f);
        }
    }
}

/// <summary>
/// Pequeño fragmento o chispa temporal sin físicas complejas que se desvanece automáticamente.
/// </summary>
public class ParticulaEfimera : MonoBehaviour
{
    private Vector3 velocidad;
    private float duracion = 0.5f;
    private float gravedad = 4.5f;
    private float tiempo;
    private Vector3 escalaInicial;

    public void Inicializar(Vector3 velInicial, float vida, float grav = 4.5f)
    {
        velocidad = velInicial;
        duracion = Mathf.Max(0.1f, vida);
        gravedad = grav;
        escalaInicial = transform.localScale;
    }

    void Update()
    {
        tiempo += Time.deltaTime;
        if (tiempo >= duracion)
        {
            Destroy(gameObject);
            return;
        }

        velocidad.y -= gravedad * Time.deltaTime;
        transform.position += velocidad * Time.deltaTime;
        transform.Rotate(160f * Time.deltaTime, 220f * Time.deltaTime, 90f * Time.deltaTime);

        float factor = 1f - (tiempo / duracion);
        transform.localScale = escalaInicial * factor;
    }
}
