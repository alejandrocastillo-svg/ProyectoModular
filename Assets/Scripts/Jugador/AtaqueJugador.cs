using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class AtaqueJugador : MonoBehaviour
{
    [Header("Ataque rápido (Backspace)")]
    public int danioRapido = 1;
    [Tooltip("Duración de la animación rápida (~1.08s a velocidad 2.5). No se puede repetir hasta que acabe.")]
    public float duracionAnimacionRapida = 1.05f;
    [Tooltip("Instante en el que impacta el daño durante el corte rápido.")]
    public float retardoDanioRapido = 0.45f;

    [Header("Ataque con carga (3x Enter — 2 golpes pequeños + giro 360°)")]
    public int pulsacionesNecesarias = 3;
    public float ventanaEntrePulsaciones = 0.5f;
    public float cooldownCarga = 3.5f;
    [Tooltip("Duración total de la animación cargada (~2.25s a velocidad 1.35).")]
    public float duracionAnimacionCarga = 2.25f;

    [Tooltip("Daño del 1.er golpe pequeño de la animación cargada.")]
    public int danioCargaGolpe1 = 1;
    public float tiempoCargaGolpe1 = 0.45f;

    [Tooltip("Daño del 2.º golpe pequeño de la animación cargada.")]
    public int danioCargaGolpe2 = 1;
    public float tiempoCargaGolpe2 = 0.95f;

    [Tooltip("Daño del golpe final en giro 360° (antes de acabar la animación).")]
    public int danioCargaGolpe360 = 3;
    public float tiempoCargaGolpe360 = 1.45f;

    [Header("Alcance y Empuje")]
    public float alcance = 2.4f;
    public float alcance360 = 3.2f;
    public float empujeHormigaRapido = 6f;
    public float empujeHormiga360 = 9.5f;

    private Collider col;
    private Animator anim;
    private MovimientoJugador movimiento;
    private SaltoJugador salto;
    private float siguienteRapido = 0f;
    private float siguienteCarga = 0f;
    private bool enAnimacionAtaque = false;
    private float direccion = 1f;
    private int contadorPulsaciones = 0;
    private float ultimaPulsacion = -10f;

    void Start()
    {
        col = GetComponent<Collider>();
        movimiento = GetComponent<MovimientoJugador>();
        salto = GetComponent<SaltoJugador>();

        Animator[] anims = GetComponentsInChildren<Animator>(true);
        foreach (Animator a in anims)
        {
            if (a != null && a.runtimeAnimatorController != null)
            {
                anim = a;
                break;
            }
        }
        if (anim == null && anims.Length > 0)
        {
            anim = anims[0];
        }
    }

    void Update()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (movimiento != null)
        {
            direccion = movimiento.DireccionActual;
        }
        else
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                direccion = -1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                direccion = 1f;
        }

        bool enSuelo = salto == null || salto.EstaEnSuelo;

        // No se puede atacar mientras está en el aire ni mientras se reproduce otra animación de ataque
        if (!enSuelo || enAnimacionAtaque)
        {
            if (!enSuelo) contadorPulsaciones = 0;
            return;
        }

        if (Keyboard.current.backspaceKey.wasPressedThisFrame)
        {
            AtaqueRapido();
        }

        if (Keyboard.current.enterKey.wasPressedThisFrame ||
            Keyboard.current.numpadEnterKey.wasPressedThisFrame)
        {
            if (Time.time - ultimaPulsacion <= ventanaEntrePulsaciones)
            {
                contadorPulsaciones++;
            }
            else
            {
                contadorPulsaciones = 1;
            }

            ultimaPulsacion = Time.time;

            if (contadorPulsaciones >= pulsacionesNecesarias)
            {
                contadorPulsaciones = 0;
                AtaqueConCarga();
            }
        }
    }

    void AtaqueRapido()
    {
        if (Time.time < siguienteRapido || enAnimacionAtaque)
        {
            return;
        }

        siguienteRapido = Time.time + duracionAnimacionRapida;
        enAnimacionAtaque = true;

        if (anim != null)
        {
            anim.ResetTrigger("AtaqueCarga");
            anim.SetTrigger("AtaqueRapido");
        }

        StartCoroutine(SecuenciaAtaqueRapido());
    }

    void AtaqueConCarga()
    {
        if (Time.time < siguienteCarga || enAnimacionAtaque)
        {
            Debug.Log("Ataque cargado en cooldown");
            return;
        }

        siguienteCarga = Time.time + cooldownCarga;
        enAnimacionAtaque = true;

        if (anim != null)
        {
            anim.ResetTrigger("AtaqueRapido");
            anim.SetTrigger("AtaqueCarga");
        }

        StartCoroutine(SecuenciaAtaqueCargado());
    }

    IEnumerator SecuenciaAtaqueRapido()
    {
        if (retardoDanioRapido > 0f)
        {
            yield return new WaitForSeconds(retardoDanioRapido);
        }

        GolpearFrontal(danioRapido);

        float restante = Mathf.Max(0f, duracionAnimacionRapida - retardoDanioRapido);
        if (restante > 0f)
        {
            yield return new WaitForSeconds(restante);
        }

        enAnimacionAtaque = false;
    }

    IEnumerator SecuenciaAtaqueCargado()
    {
        // Golpe 1 (pequeño: 1 PS)
        if (tiempoCargaGolpe1 > 0f)
            yield return new WaitForSeconds(tiempoCargaGolpe1);
        GolpearFrontal(danioCargaGolpe1);

        // Golpe 2 (pequeño: 1 PS)
        float espera2 = Mathf.Max(0f, tiempoCargaGolpe2 - tiempoCargaGolpe1);
        if (espera2 > 0f)
            yield return new WaitForSeconds(espera2);
        GolpearFrontal(danioCargaGolpe2);

        // Golpe 3 (giro 360°: 3 PS justo antes de terminar la animación)
        float espera3 = Mathf.Max(0f, tiempoCargaGolpe360 - tiempoCargaGolpe2);
        if (espera3 > 0f)
            yield return new WaitForSeconds(espera3);
        Golpear360(danioCargaGolpe360);

        float restante = Mathf.Max(0f, duracionAnimacionCarga - tiempoCargaGolpe360);
        if (restante > 0f)
            yield return new WaitForSeconds(restante);

        enAnimacionAtaque = false;
    }

    void GolpearFrontal(int danio)
    {
        if (col == null) return;
        AplicarDanioEnCaja(CentroGolpeFrontal(), MitadGolpeFrontal(), danio, empujeHormigaRapido);
    }

    void Golpear360(int danio)
    {
        if (col == null) return;
        Vector3 centro = col.bounds.center;
        Vector3 mitad = new Vector3(alcance360, col.bounds.extents.y + 0.3f, 2f);
        AplicarDanioEnCaja(centro, mitad, danio, empujeHormiga360);
    }

    void AplicarDanioEnCaja(Vector3 centro, Vector3 mitad, int danio, float fuerzaEmpujeHormiga)
    {
        Collider[] golpeados = Physics.OverlapBox(centro, mitad, Quaternion.identity);
        HashSet<IDaniable> yaGolpeados = new HashSet<IDaniable>();

        foreach (Collider c in golpeados)
        {
            if (c.gameObject == gameObject) continue;

            IDaniable objetivo = c.GetComponentInParent<IDaniable>();
            if (objetivo != null && yaGolpeados.Add(objetivo))
            {
                objetivo.RecibirDanio(danio);

                // Desplazar hacia atrás a los enemigos terrestres básicos (Hormigas) al recibir impacto
                EnemyCrawler hormiga = c.GetComponentInParent<EnemyCrawler>();
                if (hormiga != null)
                {
                    float diffX = hormiga.transform.position.x - transform.position.x;
                    float dirEmpuje = Mathf.Abs(diffX) > 0.05f ? Mathf.Sign(diffX) : direccion;
                    hormiga.AplicarEmpuje(dirEmpuje, fuerzaEmpujeHormiga, 2.5f, 0.22f);
                }
            }
        }
    }

    Vector3 CentroGolpeFrontal()
    {
        Bounds b = col.bounds;
        return b.center + Vector3.right * direccion * (b.extents.x + alcance * 0.5f);
    }

    Vector3 MitadGolpeFrontal()
    {
        return new Vector3(alcance * 0.5f, col.bounds.extents.y, 1.5f);
    }

    void OnDrawGizmosSelected()
    {
        if (col == null) col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(CentroGolpeFrontal(), MitadGolpeFrontal() * 2f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(col.bounds.center, new Vector3(alcance360 * 2f, col.bounds.extents.y * 2f, 4f));
    }
}
