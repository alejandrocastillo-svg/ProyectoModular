using UnityEngine;
using UnityEngine.SceneManagement;

public class CambioNivel : MonoBehaviour
{
    public string nombreEscena = "Nivel2";
    public IrisTransicion iris;
    [Tooltip("Si hay un Boss vivo en la escena (Golem o Planta), bloquea el paso hasta derrotarlo.")]
    public bool bloquearMientrasHayaBoss = true;

    [Tooltip("Renderer de la tela de la bandera (cambia de rojo bloqueado a verde desbloqueado).")]
    public Renderer rendererTelaBandera;

    private Transform telaTransform;
    private bool bloqueadaPorBoss = false;

    void Start()
    {
        if (iris == null)
        {
            iris = FindFirstObjectByType<IrisTransicion>();
        }

        if (rendererTelaBandera == null)
        {
            Transform tela = transform.Find("TelaBandera");
            if (tela != null)
            {
                rendererTelaBandera = tela.GetComponent<Renderer>();
                telaTransform = tela;
            }
            else
            {
                rendererTelaBandera = GetComponent<Renderer>();
            }
        }
        else
        {
            telaTransform = rendererTelaBandera.transform;
        }

        ActualizarEstadoBoss();
    }

    void Update()
    {
        if (bloquearMientrasHayaBoss)
        {
            ActualizarEstadoBoss();
        }

        // Suave ondeo de la tela de la bandera
        if (telaTransform != null && telaTransform != transform)
        {
            float angulo = Mathf.Sin(Time.time * 3.2f) * 8f;
            telaTransform.localRotation = Quaternion.Euler(0f, angulo, 0f);
        }
    }

    void ActualizarEstadoBoss()
    {
        bool hayBossVivo =
            FindFirstObjectByType<BossGolemAI>() != null ||
            FindFirstObjectByType<BossPlantaAI>() != null;

        bloqueadaPorBoss = hayBossVivo;

        if (rendererTelaBandera != null)
        {
            rendererTelaBandera.material.color = bloqueadaPorBoss
                ? new Color(0.82f, 0.16f, 0.16f, 1f) // Roja mientras el Boss siga vivo
                : new Color(0.18f, 0.88f, 0.35f, 1f); // Verde cuando el checkpoint está abierto
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (bloquearMientrasHayaBoss)
        {
            ActualizarEstadoBoss();
            if (bloqueadaPorBoss)
            {
                Debug.Log("¡Debes derrotar al Boss antes de poder avanzar!");
                return;
            }
        }

        if (iris == null)
        {
            iris = FindFirstObjectByType<IrisTransicion>();
        }

        if (iris != null)
        {
            iris.CambiarEscena(nombreEscena);
        }
        else
        {
            SceneManager.LoadScene(nombreEscena);
        }
    }

    public static Mesh CrearMallaTelaBandera(float largo = 2.0f, float alto = 1.15f)
    {
        // Estandarte low-poly de doble cara (12 vértices, 8 triángulos) con muesca en cola de golondrina
        Mesh mesh = new Mesh { name = "MallaTelaBandera" };

        Vector3 p0 = new Vector3(0f, 0f, 0f);                  // Base en mástil (abajo)
        Vector3 p1 = new Vector3(0f, alto, 0f);                // Base en mástil (arriba)
        Vector3 p2 = new Vector3(largo, alto * 0.92f, 0.06f);  // Punta superior derecha
        Vector3 p3 = new Vector3(largo * 0.72f, alto * 0.5f, -0.05f); // Muesca central
        Vector3 p4 = new Vector3(largo, alto * 0.08f, 0.06f);  // Punta inferior derecha

        Vector3[] verts =
        {
            // Cara frontal
            p0, p1, p2, p3, p4,
            // Cara trasera (para que se vea desde cualquier ángulo)
            p0, p1, p2, p3, p4
        };

        int[] tris =
        {
            // Frente
            0, 1, 3,
            1, 2, 3,
            0, 3, 4,
            // Dorso
            5, 8, 6,
            6, 8, 7,
            5, 9, 8
        };

        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
