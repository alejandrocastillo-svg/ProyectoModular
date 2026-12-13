using System.Collections;
using UnityEngine;

public class Estalactita : MonoBehaviour
{
    [Header("Comportamiento")]
    public float velocidadCaida = 6.5f;
    public float esperaInicialMin = 1.5f;
    public float esperaInicialMax = 5.5f;
    public float duracionTemblor = 0.5f;
    public float tiempoReaparicionMin = 3.5f;
    public float tiempoReaparicionMax = 6.5f;
    public float distanciaActivacion = 22f;
    public int danio = 1;

    private Vector3 posicionTecho;
    private Renderer rend;
    private Collider col;
    private Transform jugador;
    private bool cayendo = false;
    private bool golpeoJugador = false;

    void Start()
    {
        posicionTecho = transform.position;
        rend = GetComponent<Renderer>();
        col = GetComponent<Collider>();

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) jugador = p.transform;

        StartCoroutine(CicloEstalactita());
    }

    IEnumerator CicloEstalactita()
    {
        while (true)
        {
            // Colgada en el techo esperando un tiempo aleatorio
            EstablecerActiva(true);
            transform.position = posicionTecho;
            cayendo = false;
            golpeoJugador = false;

            yield return new WaitForSeconds(Random.Range(esperaInicialMin, esperaInicialMax));

            // Esperar hasta que el jugador esté relativamente cerca para que sea relevante
            while (jugador != null && Mathf.Abs(jugador.position.x - posicionTecho.x) > distanciaActivacion)
            {
                yield return new WaitForSeconds(0.4f);
            }

            // Aviso visual: ligero temblor antes de desprenderse
            float t = 0f;
            while (t < duracionTemblor)
            {
                transform.position = posicionTecho + new Vector3(Mathf.Sin(t * 55f) * 0.08f, 0f, 0f);
                t += Time.deltaTime;
                yield return null;
            }
            transform.position = posicionTecho;

            // Caída lenta hacia el suelo
            cayendo = true;
            while (cayendo && transform.position.y > 0.25f)
            {
                transform.position += Vector3.down * velocidadCaida * Time.deltaTime;
                yield return null;
            }

            // Ocultarse brevemente al romperse contra el suelo y reaparecer en el techo
            cayendo = false;
            EstablecerActiva(false);
            yield return new WaitForSeconds(Random.Range(tiempoReaparicionMin, tiempoReaparicionMax));
        }
    }

    void EstablecerActiva(bool activa)
    {
        if (rend != null) rend.enabled = activa;
        if (col != null) col.enabled = activa;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!cayendo || golpeoJugador) return;

        if (other.CompareTag("Player"))
        {
            golpeoJugador = true;
            ColisionJugador cj = other.GetComponentInParent<ColisionJugador>();
            if (cj != null)
            {
                cj.RecibirDanio(danio, transform.position, 4f, 2f, 0.2f);
            }
            cayendo = false;
        }
    }

    public static Mesh CrearMallaPuntiaguda(float radio = 0.45f, float altura = 2.4f, int lados = 6)
    {
        Mesh mesh = new Mesh { name = "MallaEstalactita" };
        Vector3[] verts = new Vector3[lados + 2];

        // Centro de la base superior (en y = altura)
        verts[0] = new Vector3(0f, altura, 0f);
        // Anillo superior
        for (int i = 0; i < lados; i++)
        {
            float ang = i * Mathf.PI * 2f / lados;
            verts[i + 1] = new Vector3(Mathf.Cos(ang) * radio, altura, Mathf.Sin(ang) * radio);
        }
        // Punta inferior (en y = 0)
        verts[lados + 1] = Vector3.zero;

        int[] tris = new int[lados * 6];
        int ti = 0;
        for (int i = 0; i < lados; i++)
        {
            int actual = i + 1;
            int siguiente = (i + 1) % lados + 1;

            // Tapa superior
            tris[ti++] = 0;
            tris[ti++] = siguiente;
            tris[ti++] = actual;

            // Caras laterales hacia la punta inferior
            tris[ti++] = actual;
            tris[ti++] = siguiente;
            tris[ti++] = lados + 1;
        }

        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
