using System.Collections;
using UnityEngine;

public class VidaEnemigo : MonoBehaviour, IDaniable
{
    public int vidaMaxima = 3;
    public float duracionParpadeo = 0.1f;

    private int vidaActual;
    private Renderer[] renderersModelo;
    private Coroutine rutinaParpadeo;

    void Awake()
    {
        vidaActual = vidaMaxima;
    }

    void Start()
    {
        renderersModelo = GetComponentsInChildren<Renderer>(true);
    }

    public void RecibirDanio(int cantidad)
    {
        vidaActual -= cantidad;
        Debug.Log(gameObject.name + " vida: " + vidaActual);

        if (vidaActual <= 0)
        {
            Destroy(gameObject);
            return;
        }

        if (rutinaParpadeo != null) StopCoroutine(rutinaParpadeo);
        rutinaParpadeo = StartCoroutine(ParpadearUnGolpe());
    }

    IEnumerator ParpadearUnGolpe()
    {
        EstablecerVisibilidad(false);
        yield return new WaitForSeconds(duracionParpadeo);
        EstablecerVisibilidad(true);
        rutinaParpadeo = null;
    }

    void EstablecerVisibilidad(bool visible)
    {
        if (renderersModelo == null) return;
        foreach (Renderer r in renderersModelo)
        {
            if (r == null) continue;
            if (transform.childCount > 0 && r.gameObject == gameObject) continue;
            r.enabled = visible;
        }
    }
}
