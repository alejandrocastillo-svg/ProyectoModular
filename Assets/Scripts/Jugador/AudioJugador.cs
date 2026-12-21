using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controlador de audio del jugador (Oru) en el prefab Jugador.prefab.
/// Gestiona ataques de espada (rápido alternado y cargado 360°), salto/doble salto,
/// daño recibido, curación (esfera roja) y pasos adaptados al bioma de cada nivel.
/// </summary>
public class AudioJugador : MonoBehaviour
{
    [Header("Clips de combate y estado (Oru)")]
    public AudioClip espadaRapida1;
    public AudioClip espadaRapida2;
    public AudioClip ataqueCargado;
    public AudioClip oruDanio;
    public AudioClip oruCuracion;

    [Header("Clips de movimiento (Oru)")]
    [Tooltip("Loop continuo de pasos sobre hierba (~4s) para Nivel1.")]
    public AudioClip pasosHierbaLoop;
    [Tooltip("Paso individual sobre tierra seca/arena (~0.29s) para Nivel2 (y respaldo grave en Nivel3).")]
    public AudioClip pasoTierraSeca;
    public AudioClip oruSalto;
    public AudioClip oruDobleSalto;

    [Header("Volúmenes")]
    [Range(0f, 1f)] public float volumenAtaqueRapido = 0.8f;
    [Range(0f, 1f)] public float volumenAtaqueCargado = 0.92f;
    [Range(0f, 1f)] public float volumenDanio = 0.85f;
    [Range(0f, 1f)] public float volumenCuracion = 0.85f;
    [Range(0f, 1f)] public float volumenSalto = 0.72f;
    [Range(0f, 1f)] public float volumenDobleSalto = 0.78f;
    [Range(0f, 1f)] public float volumenPasosHierba = 0.45f;
    [Range(0f, 1f)] public float volumenPasosArena = 0.55f;
    [Range(0f, 1f)] public float volumenPasosCueva = 0.42f;

    [Header("Cadencia de pasos")]
    public float intervaloPasoArena = 0.30f;
    public float intervaloPasoCueva = 0.33f;

    private enum TipoSuperficie
    {
        Hierba,
        Arena,
        Cueva
    }

    private MovimientoJugador movimiento;
    private AudioSource fuenteAtaqueRapido;
    private AudioSource fuenteAtaqueCargado;
    private AudioSource fuenteEstado;
    private AudioSource fuenteSalto;
    private AudioSource fuentePasosLoop;
    private AudioSource fuentePasosOneShot;

    private TipoSuperficie superficieActual = TipoSuperficie.Hierba;
    private bool usarSegundoTajo = false;
    private float proximoPaso = 0f;
    private bool estabaCorriendo = false;

    void Awake()
    {
        movimiento = GetComponent<MovimientoJugador>();
        fuenteAtaqueRapido = CrearFuente(loop: false);
        fuenteAtaqueCargado = CrearFuente(loop: false);
        fuenteEstado = CrearFuente(loop: false);
        fuenteSalto = CrearFuente(loop: false);
        fuentePasosLoop = CrearFuente(loop: true);
        fuentePasosOneShot = CrearFuente(loop: false);
    }

    void Start()
    {
        CargarClipsDesdeCatalogoSiFaltan();
        DetectarSuperficiePorEscena();
    }

    void OnDisable()
    {
        if (fuentePasosLoop != null && fuentePasosLoop.isPlaying)
        {
            fuentePasosLoop.Stop();
            fuentePasosLoop.volume = 0f;
        }
    }

    AudioSource CrearFuente(bool loop)
    {
        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        return src;
    }

    void CargarClipsDesdeCatalogoSiFaltan()
    {
        CatalogoAudio cat = GestorAudioJuego.AsegurarInstancia().Catalogo;
        if (cat == null) return;

        if (espadaRapida1 == null) espadaRapida1 = cat.espadaRapida1;
        if (espadaRapida2 == null) espadaRapida2 = cat.espadaRapida2;
        if (ataqueCargado == null) ataqueCargado = cat.ataqueCargado;
        if (oruDanio == null) oruDanio = cat.oruDanio;
        if (oruCuracion == null) oruCuracion = cat.oruCuracion;
        if (pasosHierbaLoop == null) pasosHierbaLoop = cat.pasosHierbaLoop;
        if (pasoTierraSeca == null) pasoTierraSeca = cat.pasoTierraSeca;
        if (oruSalto == null) oruSalto = cat.oruSalto;
        if (oruDobleSalto == null) oruDobleSalto = cat.oruDobleSalto;
    }

    void DetectarSuperficiePorEscena()
    {
        string escena = SceneManager.GetActiveScene().name;
        if (string.Equals(escena, "Nivel2", StringComparison.OrdinalIgnoreCase))
        {
            superficieActual = TipoSuperficie.Arena;
        }
        else if (string.Equals(escena, "Nivel3", StringComparison.OrdinalIgnoreCase))
        {
            superficieActual = TipoSuperficie.Cueva;
        }
        else
        {
            superficieActual = TipoSuperficie.Hierba;
        }
    }

    void Update()
    {
        bool corriendo = movimiento != null && movimiento.enabled && movimiento.EstaCorriendoEnSuelo;

        if (superficieActual == TipoSuperficie.Hierba)
        {
            ActualizarPasosHierbaLoop(corriendo);
        }
        else
        {
            DetenerLoopHierbaSiActivo();
            ActualizarPasosOneShot(corriendo);
        }

        estabaCorriendo = corriendo;
    }

    void ActualizarPasosHierbaLoop(bool corriendo)
    {
        if (pasosHierbaLoop == null || fuentePasosLoop == null) return;

        if (corriendo)
        {
            if (fuentePasosLoop.clip != pasosHierbaLoop)
            {
                fuentePasosLoop.clip = pasosHierbaLoop;
            }
            if (!fuentePasosLoop.isPlaying)
            {
                fuentePasosLoop.volume = 0f;
                fuentePasosLoop.Play();
            }
            fuentePasosLoop.volume = Mathf.MoveTowards(fuentePasosLoop.volume, volumenPasosHierba, Time.deltaTime * 4.5f);
        }
        else if (fuentePasosLoop.isPlaying)
        {
            fuentePasosLoop.volume = Mathf.MoveTowards(fuentePasosLoop.volume, 0f, Time.deltaTime * 6.5f);
            if (fuentePasosLoop.volume <= 0.005f)
            {
                fuentePasosLoop.Stop();
            }
        }
    }

    void DetenerLoopHierbaSiActivo()
    {
        if (fuentePasosLoop != null && fuentePasosLoop.isPlaying)
        {
            fuentePasosLoop.Stop();
            fuentePasosLoop.volume = 0f;
        }
    }

    void ActualizarPasosOneShot(bool corriendo)
    {
        if (!corriendo || pasoTierraSeca == null || fuentePasosOneShot == null) return;

        if (!estabaCorriendo)
        {
            proximoPaso = Time.time + 0.06f;
        }

        if (Time.time < proximoPaso) return;

        if (superficieActual == TipoSuperficie.Cueva)
        {
            fuentePasosOneShot.pitch = UnityEngine.Random.Range(0.78f, 0.88f);
            fuentePasosOneShot.PlayOneShot(pasoTierraSeca, volumenPasosCueva * UnityEngine.Random.Range(0.88f, 1f));
            proximoPaso = Time.time + Mathf.Max(0.15f, intervaloPasoCueva);
        }
        else
        {
            fuentePasosOneShot.pitch = UnityEngine.Random.Range(0.94f, 1.08f);
            fuentePasosOneShot.PlayOneShot(pasoTierraSeca, volumenPasosArena * UnityEngine.Random.Range(0.88f, 1f));
            proximoPaso = Time.time + Mathf.Max(0.15f, intervaloPasoArena);
        }
    }

    public void ReproducirAtaqueRapido()
    {
        AudioClip clip = SeleccionarTajoRapido();
        if (clip == null || fuenteAtaqueRapido == null) return;

        fuenteAtaqueRapido.pitch = UnityEngine.Random.Range(0.95f, 1.06f);
        fuenteAtaqueRapido.PlayOneShot(clip, volumenAtaqueRapido);
    }

    public void ReproducirAtaqueCargado()
    {
        if (ataqueCargado == null || fuenteAtaqueCargado == null) return;

        fuenteAtaqueCargado.pitch = 1f;
        fuenteAtaqueCargado.PlayOneShot(ataqueCargado, volumenAtaqueCargado);
    }

    public void ReproducirSalto(bool esDobleSalto)
    {
        if (fuenteSalto == null) return;

        if (esDobleSalto)
        {
            AudioClip clip = oruDobleSalto != null ? oruDobleSalto : oruSalto;
            if (clip == null) return;
            fuenteSalto.pitch = UnityEngine.Random.Range(0.97f, 1.05f);
            fuenteSalto.PlayOneShot(clip, volumenDobleSalto);
        }
        else
        {
            if (oruSalto == null) return;
            fuenteSalto.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
            fuenteSalto.PlayOneShot(oruSalto, volumenSalto);
        }
    }

    public void ReproducirDanioJugador()
    {
        if (oruDanio == null || fuenteEstado == null) return;

        fuenteEstado.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
        fuenteEstado.PlayOneShot(oruDanio, volumenDanio);
    }

    public void ReproducirCuracion()
    {
        if (oruCuracion == null || fuenteEstado == null) return;

        fuenteEstado.pitch = 1f;
        fuenteEstado.PlayOneShot(oruCuracion, volumenCuracion);
    }

    AudioClip SeleccionarTajoRapido()
    {
        if (espadaRapida1 != null && espadaRapida2 != null)
        {
            AudioClip elegido = usarSegundoTajo ? espadaRapida2 : espadaRapida1;
            usarSegundoTajo = !usarSegundoTajo;
            return elegido;
        }
        return espadaRapida1 != null ? espadaRapida1 : espadaRapida2;
    }
}
