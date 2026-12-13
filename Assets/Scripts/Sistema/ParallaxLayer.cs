using UnityEngine;

/// <summary>
/// Capa de parallax en bucle horizontal sin costura.
/// El hijo "content" contiene un periodo completo de sprite centrado en X = 0.
/// Desplazamiento aparente = movimiento de cámara × factor (0 = fijo al fondo, 1 = plano de juego).
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(50)]
public class ParallaxLayer : MonoBehaviour
{
    [Tooltip("0 = se queda fijo con la cámara, 1 = se mueve con el plano de juego, >1 = delante del jugador")]
    [Range(0f, 2f)] public float factor = 0.45f;

    [Tooltip("Ancho de un periodo en unidades de mundo (32 × escala del sprite)")]
    public float periodUnits = 32f;

    [Tooltip("Hijo con un periodo del sprite. Se clona a izquierda y derecha al empezar.")]
    public Transform content;

    [Tooltip("Vacío = Camera.main")]
    public Camera targetCamera;

    [Tooltip("Aplica también el parallax en vertical")]
    public bool vertical = true;

    private Transform loop;
    private Vector3 startPos;
    private Vector3 camStart;
    private bool ready;

    void Start()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera == null || content == null)
        {
            Debug.LogWarning($"[ParallaxLayer] {name}: falta cámara o content; la capa queda fija.", this);
            return;
        }

        startPos = transform.position;
        camStart = targetCamera.transform.position;

        // Bucle: content + una copia a izquierda y otra a derecha
        loop = new GameObject("Bucle").transform;
        loop.SetParent(transform, false);
        content.SetParent(loop, true);

        for (int k = -1; k <= 1; k += 2)
        {
            Transform copy = Instantiate(content, loop);
            copy.name = content.name + (k < 0 ? "_izq" : "_der");
            copy.localPosition = content.localPosition + new Vector3(k * periodUnits, 0f, 0f);
        }

        ready = true;
    }

    void LateUpdate()
    {
        if (!ready || targetCamera == null) return;

        Vector3 cam = targetCamera.transform.position;
        Vector3 d = cam - camStart;
        float x = startPos.x + d.x * (1f - factor);
        float y = vertical ? startPos.y + d.y * (1f - factor) : startPos.y;
        transform.position = new Vector3(x, y, startPos.z);

        // Recoloca el bucle en el periodo más cercano a la cámara
        float rel = cam.x - x;
        float k = Mathf.Floor((rel + periodUnits * 0.5f) / periodUnits);
        loop.localPosition = new Vector3(k * periodUnits, 0f, 0f);
    }
}
