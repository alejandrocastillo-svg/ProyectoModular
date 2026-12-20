using UnityEngine;

/// <summary>
/// Catálogo centralizado de clips de audio del proyecto Insedious.
/// Se carga automáticamente desde Assets/Sounds/Resources/CatalogoAudioInsedious.asset
/// para que el sonido funcione en todas las escenas (incluido MenuPrincipal) sin modificar .unity.
/// </summary>
[CreateAssetMenu(fileName = "CatalogoAudioInsedious", menuName = "Insedious/Catálogo de Audio")]
public class CatalogoAudio : ScriptableObject
{
    [Header("Oru · Combate")]
    public AudioClip espadaRapida1;
    public AudioClip espadaRapida2;
    public AudioClip ataqueCargado;

    [Header("Oru · Movimiento")]
    [Tooltip("Clip largo (~4s) usado en loop continuo mientras Oru corre sobre hierba en Nivel1.")]
    public AudioClip pasosHierbaLoop;
    [Tooltip("Paso individual (~0.3s) usado con cadencia en Nivel2 (desierto) y con pitch grave en Nivel3 (cueva).")]
    public AudioClip pasoTierraSeca;

    [Header("Ambiente")]
    [Tooltip("Ambiente subterráneo orgánico (~12s) en loop para Nivel3 (La Cueva).")]
    public AudioClip ambienteCuevaLatido;

    [Header("Interfaz y Progresión")]
    [Tooltip("Sonido de pulsación en botones del Menú Principal.")]
    public AudioClip sonidoBotonMenu;
    [Tooltip("Fanfarria de mejora al recoger un Huevo de Dinosaurio (+1 ATQ).")]
    public AudioClip sonidoDesbloqueoHuevo;

    [Header("Enemigos")]
    [Tooltip("Muerte de los murciélagos / insectos voladores (Nivel3).")]
    public AudioClip muerteVolador;

    [Header("Jefe · Golem (Nivel2)")]
    public AudioClip golemPaso;
    public AudioClip golemDanio;
    public AudioClip golemMuerte;

    [Header("Volúmenes globales")]
    [Range(0f, 1f)] public float volumenAmbienteCueva = 0.42f;
    [Range(0f, 1f)] public float volumenMenus = 0.7f;
    [Range(0f, 1f)] public float volumenHuevo = 0.85f;
    [Range(0f, 1f)] public float volumenMuerteVolador = 0.78f;
    [Range(0f, 1f)] public float volumenGolemPaso = 0.65f;
    [Range(0f, 1f)] public float volumenGolemDanio = 0.85f;
    [Range(0f, 1f)] public float volumenGolemMuerte = 0.95f;
}
