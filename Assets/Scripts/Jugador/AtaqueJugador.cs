using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class AtaqueJugador : MonoBehaviour
{
    [Header("Ataque rápido (Backspace)")]
    public int danioRapido = 1;
    [Tooltip("Progreso normalizado (0..1) de la animación rápida en el que aplica el daño.")]
    [Range(0.1f, 0.98f)] public float momentoDanioRapido = 0.55f;
    public float duracionAnimacionRapida = 1.15f;

    [Header("Ataque con carga (3x Enter — 3 PS justo al acabar la animación)")]
    public int danioCarga = 3;
    public int pulsacionesNecesarias = 3;
    public float ventanaEntrePulsaciones = 0.5f;
    public float cooldownCarga = 3.2f;
    [Tooltip("Progreso normalizado (0..1) de la animación 360° en el que aplica los 3 PS (0.90 = milésimas antes de terminar).")]
    [Range(0.5f, 0.98f)] public float momentoDanioCarga = 0.90f;

    [Header("Alcance y Empuje")]
    public float alcance = 2.4f;
    public float alcance360 = 3.4f;
    public float empujeHormigaRapido = 6f;
    public float empujeHormiga360 = 9.5f;

    private const string ESTADO_RAPIDO = "Standing Melee Combo Attack Ver_ 3";
    private const string ESTADO_CARGA = "Standing Melee Attack 360 High";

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

        if (!enSuelo || enAnimacionAtaque)
        {
            contadorPulsaciones = 0;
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

        enAnimacionAtaque = true;
        siguienteCarga = Time.time + cooldownCarga;

        if (anim != null)
        {
            anim.ResetTrigger("AtaqueRapido");
            anim.SetTrigger("AtaqueCarga");
        }

        StartCoroutine(SecuenciaAtaqueCargado());
    }

    IEnumerator SecuenciaAtaqueRapido()
    {
        if (anim != null)
        {
            float esperaEntrada = 0f;
            while (!anim.GetCurrentAnimatorStateInfo(0).IsName(ESTADO_RAPIDO) && esperaEntrada < 0.4f)
            {
                esperaEntrada += Time.deltaTime;
                yield return null;
            }

            bool danioAplicado = false;
            float tiempoSeguridad = 0f;
            while (tiempoSeguridad < 2.5f)
            {
                AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
                if (!info.IsName(ESTADO_RAPIDO))
                {
                    if (!danioAplicado)
                    {
                        GolpearFrontal(danioRapido);
                        danioAplicado = true;
                    }
                    break;
                }

                if (!danioAplicado && info.normalizedTime >= momentoDanioRapido)
                {
                    GolpearFrontal(danioRapido);
                    danioAplicado = true;
                }

                if (info.normalizedTime >= 0.98f)
                {
                    break;
                }

                tiempoSeguridad += Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(0.4f);
            GolpearFrontal(danioRapido);
            yield return new WaitForSeconds(0.5f);
        }

        yield return new WaitForSeconds(0.12f);
        siguienteRapido = Time.time + 0.08f;
        enAnimacionAtaque = false;
    }

    IEnumerator SecuenciaAtaqueCargado()
    {
        if (anim != null)
        {
            // Esperar a que el Animator entre realmente en el estado de ataque 360°
            float esperaEntrada = 0f;
            while (!anim.GetCurrentAnimatorStateInfo(0).IsName(ESTADO_CARGA) && esperaEntrada < 0.4f)
            {
                esperaEntrada += Time.deltaTime;
                yield return null;
            }

            bool danioAplicado = false;
            float tiempoSeguridad = 0f;
            while (tiempoSeguridad < 3.5f)
            {
                AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
                if (!info.IsName(ESTADO_CARGA))
                {
                    // Si ya salió del estado y no se había aplicado el golpe, aplicarlo aquí
                    if (!danioAplicado)
                    {
                        Golpear360(danioCarga);
                        danioAplicado = true;
                    }
                    break;
                }

                // Aplica los 3 PS exactamente al 90% de la animación (milésimas antes de terminar)
                if (!danioAplicado && info.normalizedTime >= momentoDanioCarga)
                {
                    Golpear360(danioCarga);
                    danioAplicado = true;
                }

                if (info.normalizedTime >= 0.99f)
                {
                    break;
                }

                tiempoSeguridad += Time.deltaTime;
                yield return null;
            }

            // Esperar a que termine la transición de vuelta a Idle para impedir ataques rápidos fantasma
            float esperaSalida = 0f;
            while ((anim.IsInTransition(0) || anim.GetCurrentAnimatorStateInfo(0).IsName(ESTADO_CARGA)) && esperaSalida < 0.6f)
            {
                esperaSalida += Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(1.2f);
            Golpear360(danioCarga);
            yield return new WaitForSeconds(0.2f);
        }

        siguienteRapido = Time.time + 0.25f;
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
        Vector3 mitad = new Vector3(alcance360, col.bounds.extents.y + 0.4f, 2.2f);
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
