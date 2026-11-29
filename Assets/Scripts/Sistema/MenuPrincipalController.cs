using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuPrincipalController : MonoBehaviour
{
    public string escenaPrimerNivel = "Nivel1";

    void Start()
    {
        GameObject btnObj = GameObject.Find("BotonIniciarJuego");
        if (btnObj != null)
        {
            Button btn = btnObj.GetComponent<Button>();
            if (btn != null && btn.onClick.GetPersistentEventCount() == 0)
            {
                btn.onClick.AddListener(IniciarJuego);
            }
        }
    }

    public void IniciarJuego()
    {
        IrisTransicion iris = FindFirstObjectByType<IrisTransicion>();
        if (iris != null)
        {
            iris.CambiarEscena(escenaPrimerNivel);
        }
        else
        {
            SceneManager.LoadScene(escenaPrimerNivel);
        }
    }

    public void SalirJuego()
    {
        Debug.Log("Saliendo del juego...");
        Application.Quit();
    }
}
