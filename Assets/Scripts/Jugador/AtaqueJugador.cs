using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class AtaqueJugador : MonoBehaviour
{
    [Header("Ataque rápido (Backspace)")]
    public int danioRapido = 1;
    [Range(0.05f, 0.9f)] public float ventanaInicioRapido = 0.25f;
    [Range(0.2f, 0.95f)] public float ventanaFinRapido = 0.85f;
    public float radioHojaRapida = 0.8f;

    [Header("Ataque con carga (3x Enter — 3 PS en el giro 360° final)")]
    public int danioCarga = 3;
    public int pulsacionesNecesarias = 3;
    public float ventanaEntrePulsaciones = 0.5f;
    public float cooldownCarga = 3.2f;
    [Range(0.2f, 0.9f)] public float ventanaInicioCarga = 0.55f;
    [Range(0.5f, 0.96f)] public float ventanaFinCarga = 0.90f;
    public float radioHojaCarga = 1.15f;

    [Header("Referencia de espada y empuje")]
    [Tooltip("Opcional: si se deja vacío, busca automáticamente 'blublu_espada' y calcula la punta exacta de su malla.")]
    public Transform origenHoja;
    public Transform puntaEspada;
    public float extensionExtraPunta = 0.35f;
    public float empujeHormigaRapido = 6f;
    public float empujeHormiga360 = 9.5f;

    private const string ESTADO_RAPIDO = "Standing Melee Combo Attack Ver_ 3";
    private const string ESTADO_CARGA = "Standing Melee Attack 360 High";

    private Collider col;
    private Animator anim;
    private MovimientoJugador movimiento;
    private SaltoJugador salto;
    private AudioJugador audioJugador;
    private float siguienteRapido = 0f;
    private float siguienteCarga = 0f;
    private bool enAnimacionAtaque = false;
    private bool hojaActivaDebug = false;
    private float direccion = 1f;
    private int contadorPulsaciones = 0;
    private float ultimaPulsacion = -10f;

    void Awake()
    {
        // Valores seguros ante prefabs antiguos sin estos campos serializados
        if (danioRapido <= 0) danioRapido = 1;
        if (danioCarga <= 0) danioCarga = 3;
        if (ventanaInicioRapido <= 0f || ventanaInicioRapido >= 0.85f) ventanaInicioRapido = 0.25f;
        if (ventanaFinRapido <= ventanaInicioRapido) ventanaFinRapido = 0.85f;
        if (ventanaInicioCarga <= 0f || ventanaInicioCarga >= 0.88f) ventanaInicioCarga = 0.55f;
        if (ventanaFinCarga <= ventanaInicioCarga) ventanaFinCarga = 0.90f;
        if (radioHojaRapida <= 0.1f) radioHojaRapida = 0.8f;
        if (radioHojaCarga <= 0.1f) radioHojaCarga = 1.15f;
        if (extensionExtraPunta <= 0f) extensionExtraPunta = 0.35f;
    }

    void Start()
    {
        col = GetComponent<Collider>();
        movimiento = GetComponent<MovimientoJugador>();
        salto = GetComponent<SaltoJugador>();
        audioJugador = GetComponent<AudioJugador>();
        if (audioJugador == null)
        {
            audioJugador = gameObject.AddComponent<AudioJugador>();
        }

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

        ConfigurarReferenciaPuntaEspada();
    }

    void ConfigurarReferenciaPuntaEspada()
    {
        if (origenHoja != null && puntaEspada != null) return;

        Transform espada = null;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name.ToLowerInvariant().Contains("espada"))
            {
                espada = t;
                break;
            }
        }

        if (espada == null)
        {
            Debug.LogWarning("[AtaqueJugador] No se encontró el objeto de la espada; se usará el hitbox frontal de respaldo.");
            return;
        }

        origenHoja = espada;

        Transform puntaExistente = espada.Find("PuntaEspada");
        if (puntaExistente != null)
        {
            puntaEspada = puntaExistente;
            return;
        }

        // Calcular el vértice más alejado de la empuñadura en la malla real de la espada -> punta exacta
        MeshFilter mf = espada.GetComponentInChildren<MeshFilter>(true);
        Vector3 verticePuntaLocal = new Vector3(0f, 0f, 1f);
        Transform espacioMalla = espada;

        if (mf != null && mf.sharedMesh != null)
        {
            espacioMalla = mf.transform;
            float maxDistSq = -1f;
            foreach (Vector3 v in mf.sharedMesh.vertices)
            {
                float dSq = v.sqrMagnitude;
                if (dSq > maxDistSq)
                {
                    maxDistSq = dSq;
                    verticePuntaLocal = v;
                }
            }
        }

        GameObject puntaObj = new GameObject("PuntaEspada");
        puntaObj.transform.SetParent(espacioMalla, false);
        puntaObj.transform.localPosition = verticePuntaLocal;
        puntaEspada = puntaObj.transform;

        Debug.Log("[AtaqueJugador] Punta de espada vinculada automáticamente en: " + verticePuntaLocal);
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
        audioJugador?.ReproducirAtaqueRapido();

        if (anim != null)
        {
            anim.ResetTrigger("AtaqueCarga");
            anim.SetTrigger("AtaqueRapido");
        }

        StartCoroutine(SecuenciaAtaqueConEspada(
            ESTADO_RAPIDO,
            ventanaInicioRapido,
            ventanaFinRapido,
            danioRapido,
            radioHojaRapida,
            empujeHormigaRapido,
            0.12f
        ));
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
        audioJugador?.ReproducirAtaqueCargado();

        if (anim != null)
        {
            anim.ResetTrigger("AtaqueRapido");
            anim.SetTrigger("AtaqueCarga");
        }

        StartCoroutine(SecuenciaAtaqueConEspada(
            ESTADO_CARGA,
            ventanaInicioCarga,
            ventanaFinCarga,
            danioCarga,
            radioHojaCarga,
            empujeHormiga360,
            0.25f
        ));
    }

    IEnumerator SecuenciaAtaqueConEspada(
        string nombreEstado,
        float inicioVentana,
        float finVentana,
        int danio,
        float radioHoja,
        float fuerzaEmpujeHormiga,
        float margenPostAnimacion)
    {
        HashSet<IDaniable> yaGolpeados = new HashSet<IDaniable>();

        if (anim != null)
        {
            // 1. Esperar a entrar en la animación del ataque
            float esperaEntrada = 0f;
            while (!anim.GetCurrentAnimatorStateInfo(0).IsName(nombreEstado) && esperaEntrada < 0.45f)
            {
                esperaEntrada += Time.deltaTime;
                yield return null;
            }

            if (!anim.GetCurrentAnimatorStateInfo(0).IsName(nombreEstado))
            {
                // Respaldo de seguridad si el estado cambió de nombre: comprobar la punta de la espada durante 0.45s
                float tRespaldo = 0f;
                hojaActivaDebug = true;
                while (tRespaldo < 0.45f)
                {
                    ComprobarImpactoConPuntaEspada(danio, radioHoja, fuerzaEmpujeHormiga, yaGolpeados);
                    tRespaldo += Time.deltaTime;
                    yield return null;
                }
                hojaActivaDebug = false;
            }
            else
            {
                // 2. Mientras dura la ventana activa del tajo, comprobar la cápsula real de la espada cada frame
                float tiempoSeguridad = 0f;
                while (tiempoSeguridad < 3.5f)
                {
                    AnimatorStateInfo info = anim.GetCurrentAnimatorStateInfo(0);
                    if (!info.IsName(nombreEstado))
                    {
                        break;
                    }

                    float t = info.normalizedTime;
                    bool enVentana = t >= inicioVentana && t <= finVentana;
                    hojaActivaDebug = enVentana;

                    if (enVentana)
                    {
                        ComprobarImpactoConPuntaEspada(danio, radioHoja, fuerzaEmpujeHormiga, yaGolpeados);
                    }

                    if (t >= 0.96f)
                    {
                        break;
                    }

                    tiempoSeguridad += Time.deltaTime;
                    yield return null;
                }
            }

            hojaActivaDebug = false;

            // 3. Esperar a que termine la transición de salida hacia Idle/Running
            float esperaSalida = 0f;
            while ((anim.IsInTransition(0) || anim.GetCurrentAnimatorStateInfo(0).IsName(nombreEstado)) && esperaSalida < 0.6f)
            {
                esperaSalida += Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(0.35f);
            ComprobarImpactoConPuntaEspada(danio, radioHoja, fuerzaEmpujeHormiga, yaGolpeados);
            yield return new WaitForSeconds(0.4f);
        }

        hojaActivaDebug = false;
        siguienteRapido = Time.time + margenPostAnimacion;
        enAnimacionAtaque = false;
    }

    void ComprobarImpactoConPuntaEspada(int danio, float radioHoja, float fuerzaEmpujeHormiga, HashSet<IDaniable> yaGolpeados)
    {
        Vector3 puntoBase;
        Vector3 puntoPunta;

        if (origenHoja != null && puntaEspada != null)
        {
            // Proyectamos la hoja real (empuñadura -> punta de la espada) al plano 2D del juego (z = transform.position.z)
            float planoZ = transform.position.z;
            puntoBase = new Vector3(origenHoja.position.x, origenHoja.position.y, planoZ);
            puntoPunta = new Vector3(puntaEspada.position.x, puntaEspada.position.y, planoZ);

            // Pequeña extensión en la dirección de la punta para que el filo conecte con precisión
            Vector3 dirHoja = puntoPunta - puntoBase;
            if (dirHoja.sqrMagnitude > 0.0001f)
            {
                puntoPunta += dirHoja.normalized * extensionExtraPunta;
            }
        }
        else if (col != null)
        {
            Bounds b = col.bounds;
            puntoBase = b.center;
            puntoPunta = b.center + Vector3.right * direccion * (b.extents.x + 2.2f);
        }
        else
        {
            return;
        }

        // Comprobar cápsula a lo largo de toda la hoja hasta la punta (enemigos terrestres y bosses)
        Collider[] golpeados = Physics.OverlapCapsule(
            puntoBase,
            puntoPunta,
            radioHoja,
            Physics.AllLayers,
            QueryTriggerInteraction.Collide
        );

        ProcesarImpactos(golpeados, danio, fuerzaEmpujeHormiga, yaGolpeados, soloVoladores: false);

        // Radio extra ligeramente superior solo para murciélagos en vuelo (sin aumentar el daño que ellos te hacen)
        Vector3 puntaElevada = puntoPunta + Vector3.up * 0.45f;
        Collider[] golpeadosAire = Physics.OverlapCapsule(
            puntoBase + Vector3.up * 0.35f,
            puntaElevada,
            radioHoja + 0.85f,
            Physics.AllLayers,
            QueryTriggerInteraction.Collide
        );

        ProcesarImpactos(golpeadosAire, danio, fuerzaEmpujeHormiga, yaGolpeados, soloVoladores: true);
    }

    void ProcesarImpactos(Collider[] golpeados, int danio, float fuerzaEmpujeHormiga, HashSet<IDaniable> yaGolpeados, bool soloVoladores)
    {
        foreach (Collider c in golpeados)
        {
            if (c == null || c.transform.IsChildOf(transform) || c.gameObject == gameObject)
            {
                continue;
            }

            if (soloVoladores && c.GetComponentInParent<MovimientoInsecto>() == null)
            {
                continue;
            }

            IDaniable objetivo = c.GetComponentInParent<IDaniable>();
            if (objetivo != null && yaGolpeados.Add(objetivo))
            {
                GestorAudioJuego.AsegurarInstancia().NotificarImpactoEnemigo(c.gameObject);
                objetivo.RecibirDanio(danio);
                Debug.Log("[AtaqueJugador] Impacto con punta de espada sobre " + c.gameObject.name + " (-" + danio + " PS)");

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

    void OnDrawGizmos()
    {
        if (origenHoja == null || puntaEspada == null) return;

        float planoZ = transform.position.z;
        Vector3 p1 = new Vector3(origenHoja.position.x, origenHoja.position.y, planoZ);
        Vector3 p2 = new Vector3(puntaEspada.position.x, puntaEspada.position.y, planoZ);
        Vector3 dir = p2 - p1;
        if (dir.sqrMagnitude > 0.0001f) p2 += dir.normalized * extensionExtraPunta;

        Gizmos.color = hojaActivaDebug ? Color.red : Color.cyan;
        Gizmos.DrawLine(p1, p2);
        Gizmos.DrawWireSphere(p2, hojaActivaDebug ? radioHojaRapida : 0.25f);
    }
}
