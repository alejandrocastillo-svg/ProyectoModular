using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ColisionJugador : MonoBehaviour
{
    [Header("Vida del Jugador (5 marcas)")]
    public int vidaMaxima = 5;
    public float tiempoInvulnerabilidad = 0.9f;
    public bool reiniciarEscenaAlMorir = true;
    public float tiempoEsperaReinicioMuerte = 3.2f;

    [Header("Empuje al recibir daño")]
    public float empujeHorizontalDefecto = 8f;
    public float empujeVerticalDefecto = 4.5f;

    [Header("Feedback visual al recibir golpe")]
    public float intervaloParpadeo = 0.08f;

    public int VidaActual { get; private set; }
    public event Action<int, int> OnVidaCambiada;

    private float siguienteDanioPermitido = 0f;
    private MovimientoJugador movimiento;
    private SaltoJugador salto;
    private AtaqueJugador ataque;
    private Rigidbody rb;
    private Animator anim;
    private Renderer[] renderersModelo;
    private Coroutine rutinaParpadeo;
    private bool muerto = false;

    void Awake()
    {
        VidaActual = vidaMaxima;
        movimiento = GetComponent<MovimientoJugador>();
        salto = GetComponent<SaltoJugador>();
        ataque = GetComponent<AtaqueJugador>();
        rb = GetComponent<Rigidbody>();
        renderersModelo = GetComponentsInChildren<Renderer>(true);
    }

    void Start()
    {
        foreach (Animator a in GetComponentsInChildren<Animator>(true))
        {
            if (a != null && a.runtimeAnimatorController != null)
            {
                anim = a;
                break;
            }
        }

        AsegurarBarraVidaHUD();
        OnVidaCambiada?.Invoke(VidaActual, vidaMaxima);
    }

    void AsegurarBarraVidaHUD()
    {
        BarraVidaHUD hud = FindFirstObjectByType<BarraVidaHUD>();
        if (hud == null)
        {
            GameObject hudObj = new GameObject("HUD_VidaJugador");
            hud = hudObj.AddComponent<BarraVidaHUD>();
        }
        hud.VincularJugador(this);
    }

    public void Curar(int cantidad = 1)
    {
        if (cantidad <= 0 || VidaActual <= 0) return;

        VidaActual = Mathf.Min(vidaMaxima, VidaActual + cantidad);
        OnVidaCambiada?.Invoke(VidaActual, vidaMaxima);
        Debug.Log("Jugador curado +" + cantidad + ". Vida actual: " + VidaActual + "/" + vidaMaxima);
    }

    public void RecibirDanio(int cantidad)
    {
        RecibirDanio(cantidad, transform.position + Vector3.right, 0f, 0f);
    }

    public void RecibirDanio(int cantidad, Vector3 origenAtaque, float fuerzaEmpujeX, float fuerzaEmpujeY, float duracionBloqueo = 0.28f)
    {
        if (Time.time < siguienteDanioPermitido || cantidad <= 0 || VidaActual <= 0)
        {
            return;
        }

        siguienteDanioPermitido = Time.time + tiempoInvulnerabilidad;
        VidaActual = Mathf.Max(0, VidaActual - cantidad);
        OnVidaCambiada?.Invoke(VidaActual, vidaMaxima);

        Debug.Log("Jugador recibe " + cantidad + " de daño. Vida restante: " + VidaActual + "/" + vidaMaxima);

        if (VidaActual <= 0)
        {
            EjecutarMuerte();
            return;
        }

        if (movimiento != null && (fuerzaEmpujeX > 0f || fuerzaEmpujeY > 0f))
        {
            float dirX = transform.position.x >= origenAtaque.x ? 1f : -1f;
            movimiento.AplicarEmpuje(new Vector3(dirX * fuerzaEmpujeX, fuerzaEmpujeY, 0f), duracionBloqueo);
        }

        if (rutinaParpadeo != null) StopCoroutine(rutinaParpadeo);
        rutinaParpadeo = StartCoroutine(ParpadearAlRecibirDanio());
    }

    void EjecutarMuerte()
    {
        if (muerto) return;
        muerto = true;

        if (rutinaParpadeo != null)
        {
            StopCoroutine(rutinaParpadeo);
            rutinaParpadeo = null;
        }
        EstablecerVisibilidadModelo(true);

        if (movimiento != null) movimiento.enabled = false;
        if (salto != null) salto.enabled = false;
        if (ataque != null) ataque.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }

        if (anim == null)
        {
            foreach (Animator a in GetComponentsInChildren<Animator>(true))
            {
                if (a != null && a.runtimeAnimatorController != null)
                {
                    anim = a;
                    break;
                }
            }
        }

        if (anim != null)
        {
            anim.SetBool("Corriendo", false);
            anim.ResetTrigger("AtaqueRapido");
            anim.ResetTrigger("AtaqueCarga");
            anim.SetTrigger("Morir");
        }

        if (reiniciarEscenaAlMorir)
        {
            StartCoroutine(ReiniciarTrasMuerte());
        }
    }

    IEnumerator ParpadearAlRecibirDanio()
    {
        float tiempoTranscurrido = 0f;
        bool visible = true;

        while (tiempoTranscurrido < tiempoInvulnerabilidad)
        {
            visible = !visible;
            EstablecerVisibilidadModelo(visible);
            yield return new WaitForSeconds(intervaloParpadeo);
            tiempoTranscurrido += intervaloParpadeo;
        }

        EstablecerVisibilidadModelo(true);
        rutinaParpadeo = null;
    }

    void EstablecerVisibilidadModelo(bool visible)
    {
        if (renderersModelo == null) return;

        foreach (Renderer r in renderersModelo)
        {
            // No tocar el MeshRenderer del cubo raíz si ya estaba desactivado en el prefab
            if (r == null || r.gameObject == gameObject) continue;
            r.enabled = visible;
        }
    }

    IEnumerator ReiniciarTrasMuerte()
    {
        yield return new WaitForSeconds(tiempoEsperaReinicioMuerte);
        Debug.Log("Jugador derrotado. Reiniciando nivel...");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Enemigo"))
        {
            RecibirDanio(1, collision.transform.position, empujeHorizontalDefecto * 0.6f, empujeVerticalDefecto * 0.6f, 0.18f);
        }
    }
}
