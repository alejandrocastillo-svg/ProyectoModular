using System.Collections;
using UnityEngine;

public class VidaEnemigo : MonoBehaviour, IDaniable
{
    public int vidaMaxima = 3;
    public float duracionParpadeo = 0.1f;

    [Header("Drop de curación (1 cada 2 enemigos básicos derrotados)")]
    [Tooltip("Deja desmarcado para que tanto hormigas como murciélagos suelten un orbe rojo cada 2 bajas.")]
    public bool desactivarDrop = false;
    public int enemigosPorDrop = 2;

    private static int contadorEnemigosDerrotados = 0;

    private int vidaActual;
    private Renderer[] renderersModelo;
    private Coroutine rutinaParpadeo;

    void Awake()
    {
        vidaActual = vidaMaxima;
        if (enemigosPorDrop <= 0) enemigosPorDrop = 2;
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
            ComprobarDropCuracion();
            Destroy(gameObject);
            return;
        }

        if (rutinaParpadeo != null) StopCoroutine(rutinaParpadeo);
        rutinaParpadeo = StartCoroutine(ParpadearUnGolpe());
    }

    void ComprobarDropCuracion()
    {
        if (desactivarDrop) return;

        int cadaCuantos = enemigosPorDrop > 0 ? enemigosPorDrop : 2;
        contadorEnemigosDerrotados++;
        if (contadorEnemigosDerrotados % cadaCuantos == 0)
        {
            OrbeCuracion.CrearEn(transform.position);
            Debug.Log("Drop de curación soltado tras derrotar " + contadorEnemigosDerrotados + " enemigos básicos.");
        }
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
