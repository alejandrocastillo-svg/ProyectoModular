using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ProyectilPlanta : MonoBehaviour
{
    public int danio = 1;
    public float tiempoVida = 4f;

    void Start()
    {
        gameObject.layer = ConfiguracionCapas.LAYER_PROYECTIL;
        Destroy(gameObject, tiempoVida);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            ColisionJugador cj = other.GetComponentInParent<ColisionJugador>();
            if (cj != null) cj.RecibirDanio(danio);
            Destroy(gameObject);
            return;
        }

        if (other.CompareTag("Suelo") || other.gameObject.name == "Suelo")
        {
            Destroy(gameObject);
        }
    }
}
