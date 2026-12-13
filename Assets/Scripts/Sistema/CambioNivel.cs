using UnityEngine;
using UnityEngine.SceneManagement;

public class CambioNivel : MonoBehaviour
{
    public string nombreEscena = "Nivel2";
    public IrisTransicion iris;
    [Tooltip("Si hay un Boss vivo en la escena (Golem o Planta), bloquea el paso hasta derrotarlo.")]
    public bool bloquearMientrasHayaBoss = true;

    private Renderer rend;
    private bool bloqueadaPorBoss = false;

    void Start()
    {
        if (iris == null)
        {
            iris = FindFirstObjectByType<IrisTransicion>();
        }

        rend = GetComponent<Renderer>();
        ActualizarEstadoBoss();
    }

    void Update()
    {
        if (bloquearMientrasHayaBoss)
        {
            ActualizarEstadoBoss();
        }
    }

    void ActualizarEstadoBoss()
    {
        bool hayBossVivo =
            FindFirstObjectByType<BossGolemAI>() != null ||
            FindFirstObjectByType<BossPlantaAI>() != null;

        bloqueadaPorBoss = hayBossVivo;

        if (rend != null)
        {
            rend.material.color = bloqueadaPorBoss
                ? new Color(0.75f, 0.15f, 0.15f, 1f) // Roja mientras el Boss siga vivo
                : new Color(0.2f, 0.9f, 0.35f, 1f);  // Verde cuando ya se puede pasar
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
}
