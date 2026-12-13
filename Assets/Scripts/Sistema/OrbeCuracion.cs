using UnityEngine;

public class OrbeCuracion : MonoBehaviour
{
    public int cantidadCuracion = 1;
    public float amplitudFlotacion = 0.2f;
    public float velocidadFlotacion = 3f;

    private Vector3 posicionBase;

    void Start()
    {
        posicionBase = transform.position;
    }

    void Update()
    {
        float offsetY = Mathf.Sin(Time.time * velocidadFlotacion) * amplitudFlotacion;
        transform.position = posicionBase + new Vector3(0f, offsetY, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        ColisionJugador jugador = other.GetComponentInParent<ColisionJugador>();
        if (jugador != null)
        {
            jugador.Curar(cantidadCuracion);
        }

        Destroy(gameObject);
    }

    public static void CrearEn(Vector3 posicion)
    {
        GameObject orbe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orbe.name = "OrbeCuracion";
        orbe.transform.position = new Vector3(posicion.x, Mathf.Max(posicion.y, 1.1f), 0.5f);
        orbe.transform.localScale = Vector3.one * 0.55f;

        SphereCollider col = orbe.GetComponent<SphereCollider>();
        if (col != null)
        {
            col.isTrigger = true;
            col.radius = 0.9f;
        }

        Renderer rend = orbe.GetComponent<Renderer>();
        if (rend != null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.color = new Color(0.95f, 0.12f, 0.16f, 1f);
            rend.material = mat;
        }

        orbe.AddComponent<OrbeCuracion>();
    }
}
