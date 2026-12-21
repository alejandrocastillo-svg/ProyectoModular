using UnityEngine;

/// <summary>
/// Catálogo centralizado de clips de audio del proyecto Insedious.
/// Se carga automáticamente desde Assets/Sounds/Resources/CatalogoAudioInsedious.asset
/// para que el sonido funcione en todas las escenas (incluido MenuPrincipal) sin modificar .unity.
/// </summary>
[CreateAssetMenu(fileName = "CatalogoAudioInsedious", menuName = "Insedious/Catálogo de Audio")]
public class CatalogoAudio : ScriptableObject
{
    [Header("Oru · Combate y Estado")]
    public AudioClip espadaRapida1;
    public AudioClip espadaRapida2;
    public AudioClip ataqueCargado;
    public AudioClip oruDanio;
    public AudioClip oruCuracion;

    [Header("Oru · Movimiento")]
    [Tooltip("Clip largo (~4s) usado en loop continuo mientras Oru corre sobre hierba en Nivel1.")]
    public AudioClip pasosHierbaLoop;
    [Tooltip("Paso individual (~0.3s) usado con cadencia en Nivel2 (desierto) y con pitch grave en Nivel3 (cueva).")]
    public AudioClip pasoTierraSeca;
    public AudioClip oruSalto;
    public AudioClip oruDobleSalto;

    [Header("Música de fondo (en bucle suave)")]
    public AudioClip musicaMenuPrincipal;
    public AudioClip musicaNivel1;
    public AudioClip musicaNivel2;
    public AudioClip musicaNivel3;

    [Header("Ambiente y Peligros")]
    [Tooltip("Sonido introductorio de la cueva (suena una sola vez al empezar Nivel3).")]
    public AudioClip ambienteCuevaLatido;
    [Tooltip("Sonido de desprendimiento y caída de las estalactitas en Nivel3.")]
    public AudioClip estalactitaCaida;

    [Header("Interfaz y Progresión")]
    [Tooltip("Sonido de pulsación en botones del Menú Principal.")]
    public AudioClip sonidoBotonMenu;
    [Tooltip("Fanfarria de mejora al recoger un Huevo de Dinosaurio (+1 ATQ).")]
    public AudioClip sonidoDesbloqueoHuevo;
    [Tooltip("Sonido al cruzar la bandera y avanzar de nivel.")]
    public AudioClip sonidoAvanceNivel;

    [Header("Enemigos Básicos")]
    [Tooltip("Sonido al dañar enemigos básicos (Hormigas y Murciélagos).")]
    public AudioClip enemigoDanio;
    [Tooltip("Muerte de los murciélagos / insectos voladores (Nivel3).")]
    public AudioClip muerteVolador;

    [Header("Jefe · Golem (Nivel2)")]
    public AudioClip golemPaso;
    public AudioClip golemDanio;
    public AudioClip golemMuerte;
    [Tooltip("Fragmento 10s-20s que suena una sola vez cuando el Golem detecta al jugador y se acerca.")]
    public AudioClip golemDeteccion;

    [Header("Jefe · Planta (Nivel3)")]
    public AudioClip plantaDanio;
    public AudioClip plantaMuerte;

    [Header("Volúmenes globales")]
    [Range(0f, 1f)] public float volumenMusicaFondo = 0.24f;
    [Range(0f, 1f)] public float volumenAmbienteCueva = 0.34f;
    [Tooltip("Duración máxima (segundos) de la intro de cueva antes de desvanecerse.")]
    public float duracionIntroCueva = 4.5f;
    [Range(0f, 1f)] public float volumenMenus = 0.7f;
    [Range(0f, 1f)] public float volumenHuevo = 0.85f;
    [Range(0f, 1f)] public float volumenAvanceNivel = 0.85f;
    [Range(0f, 1f)] public float volumenEnemigoDanio = 0.75f;
    [Range(0f, 1f)] public float volumenMuerteVolador = 0.78f;
    [Range(0f, 1f)] public float volumenGolemPaso = 0.65f;
    [Range(0f, 1f)] public float volumenGolemDanio = 0.85f;
    [Range(0f, 1f)] public float volumenGolemMuerte = 0.95f;
    [Range(0f, 1f)] public float volumenGolemDeteccion = 0.9f;
    [Range(0f, 1f)] public float volumenPlantaDanio = 0.85f;
    [Range(0f, 1f)] public float volumenPlantaMuerte = 0.95f;
    [Range(0f, 1f)] public float volumenEstalactita = 0.30f;
}
