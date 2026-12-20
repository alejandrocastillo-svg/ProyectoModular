using UnityEngine;

/// <summary>
/// Ajusta automáticamente el tiling de textura de los bloques y obstáculos estilo Mario Bros
/// en el Nivel 1 para que conserven la estética natural de la Pradera sin estiramientos.
/// </summary>
public class EsteticaObstaculoPradera : MonoBehaviour
{
    public float densidadTextura = 0.55f;
    public Color tinteOpcional = Color.white;
    public bool aplicarTinte = false;

    void Start()
    {
        Renderer r = GetComponent<Renderer>();
        if (r == null) return;

        Material mat = r.material;
        if (mat == null) return;

        Vector3 s = transform.lossyScale;
        Vector2 tiling = new Vector2(
            Mathf.Max(0.5f, s.x * densidadTextura),
            Mathf.Max(0.5f, s.y * densidadTextura)
        );

        if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling);
        if (mat.HasProperty("_MainTex")) mat.SetTextureScale("_MainTex", tiling);

        if (aplicarTinte)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tinteOpcional);
            mat.color = tinteOpcional;
        }
    }
}
