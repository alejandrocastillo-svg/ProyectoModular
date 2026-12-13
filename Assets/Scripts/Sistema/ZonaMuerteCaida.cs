using UnityEngine;
using UnityEngine.SceneManagement;

public class ZonaMuerteCaida : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Debug.Log("El jugador cayó en un agujero. Reiniciando nivel...");
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
