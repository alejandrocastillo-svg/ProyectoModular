using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform jugador;
    public Vector3 desplazamiento = new Vector3(0f, 2.5f, -10f);

    [Header("Límites opcionales de cámara")]
    public bool usarLimites = false;
    public float limiteMinX = -40f;
    public float limiteMaxX = 40f;

    void Start()
    {
        if (jugador == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }
    }

    void LateUpdate()
    {
        if (jugador == null) return;

        Vector3 destino = jugador.position + desplazamiento;
        if (usarLimites)
        {
            destino.x = Mathf.Clamp(destino.x, limiteMinX, limiteMaxX);
        }

        transform.position = destino;
    }
}
