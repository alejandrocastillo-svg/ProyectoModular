using UnityEngine;
using UnityEngine.SceneManagement;

public class CambioNivel : MonoBehaviour
{
    public string nombreEscena = "Nivel2";
    public IrisTransicion iris;

    void Start()
    {
        if (iris == null)
        {
            iris = FindFirstObjectByType<IrisTransicion>();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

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
