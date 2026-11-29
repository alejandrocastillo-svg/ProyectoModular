using UnityEngine;

public static class ConfiguracionCapas
{
    public const int LAYER_JUGADOR = 6;
    public const int LAYER_BOSS = 7;
    public const int LAYER_ENEMIGO = 8;
    public const int LAYER_PROYECTIL = 9;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ConfigurarColisiones()
    {
        // El jugador puede atravesar a los bosses para atacarlos por izquierda o derecha,
        // mientras que sigue colisionando con los enemigos básicos (Default / Enemigo).
        Physics.IgnoreLayerCollision(LAYER_JUGADOR, LAYER_BOSS, true);

        // Los bosses no se bloquean con sus propios súbditos ni proyectiles.
        Physics.IgnoreLayerCollision(LAYER_BOSS, LAYER_ENEMIGO, true);
        Physics.IgnoreLayerCollision(LAYER_PROYECTIL, LAYER_BOSS, true);
        Physics.IgnoreLayerCollision(LAYER_PROYECTIL, LAYER_ENEMIGO, true);
        Physics.IgnoreLayerCollision(LAYER_PROYECTIL, LAYER_PROYECTIL, true);
    }

    public static void IgnorarColisionConJugador(GameObject bossObj)
    {
        GameObject jugadorObj = GameObject.FindGameObjectWithTag("Player");
        if (jugadorObj == null || bossObj == null) return;

        Collider[] bossCols = bossObj.GetComponentsInChildren<Collider>();
        Collider[] playerCols = jugadorObj.GetComponentsInChildren<Collider>();

        foreach (Collider bc in bossCols)
        {
            foreach (Collider pc in playerCols)
            {
                if (bc != null && pc != null)
                {
                    Physics.IgnoreCollision(bc, pc, true);
                }
            }
        }
    }
}
