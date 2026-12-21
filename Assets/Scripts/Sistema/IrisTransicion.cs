using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class IrisTransicion : MonoBehaviour
{
    [SerializeField] private float duracion = 0.8f;
    [SerializeField] private float radioAbierto = 1.2f;
    [SerializeField] private bool abrirAlIniciar = true;

    private Material material;
    private bool cerrando = false;
    private static readonly int RadioID = Shader.PropertyToID("_Radio");

    void Awake()
    {
        Image imagen = GetComponent<Image>();
        if (imagen != null)
        {
            imagen.raycastTarget = false;
            if (imagen.material != null)
            {
                material = new Material(imagen.material);
                imagen.material = material;
                material.SetFloat(RadioID, abrirAlIniciar ? 0f : radioAbierto);
            }
        }
    }

    void Start()
    {
        if (abrirAlIniciar && material != null)
        {
            StartCoroutine(Animar(0f, radioAbierto));
        }
    }

    public void CambiarEscena(string nombreEscena)
    {
        if (cerrando) return;
        cerrando = true;

        if (material == null)
        {
            SceneManager.LoadScene(nombreEscena);
            return;
        }

        StartCoroutine(CerrarYCargar(nombreEscena));
    }

    private IEnumerator CerrarYCargar(string nombreEscena)
    {
        yield return Animar(radioAbierto, 0f);
        SceneManager.LoadScene(nombreEscena);
    }

    private IEnumerator Animar(float desde, float hasta)
    {
        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / duracion);
            material.SetFloat(RadioID, Mathf.Lerp(desde, hasta, k));
            yield return null;
        }
        material.SetFloat(RadioID, hasta);
    }
}
