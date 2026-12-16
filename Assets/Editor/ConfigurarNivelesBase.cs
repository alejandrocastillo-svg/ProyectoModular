#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class ConfigurarNivelesBase
{
    private const string RUTA_MENU = "Assets/Scenes/MenuPrincipal.unity";
    private const string RUTA_N1 = "Assets/Scenes/Nivel1.unity";
    private const string RUTA_N2 = "Assets/Scenes/Nivel2.unity";
    private const string RUTA_N3 = "Assets/Scenes/Nivel3.unity";

    private const string PREFAB_JUGADOR = "Assets/Prefabs/Jugador.prefab";
    private const string PREFAB_CRAWLER = "Assets/Prefabs/Enemigo_Basico_1.prefab";
    private const string PREFAB_VOLADOR = "Assets/Prefabs/InsectoVolador.prefab";

    private const string FBX_JUGADOR = "Assets/Modelos 3D/blublu_personaje.fbx";
    private const string FBX_ANIM_360 = "Assets/Animaciones/blublu_personaje@Standing Melee Attack 360 High.fbx";
    private const string FBX_ANIM_RAPIDO = "Assets/Animaciones/blublu_personaje@Standing Melee Combo Attack Ver. 3.fbx";
    private const string FBX_ANIM_CORRER = "Assets/Animaciones/blublu_personaje@Running.fbx";
    private const string CTRL_ANIM_JUGADOR = "Assets/Animaciones/JugadorAnimator.controller";
    private const string FBX_GOLEM = "Assets/Modelos 3D/BossGolem/oru_golem_jefe.fbx";
    private const string FBX_MURCIELAGO = "Assets/Modelos 3D/Enemigos/Murcielago/oru_murcielago_cristal.fbx";
    private const string FBX_HORMIGA = "Assets/Modelos 3D/Enemigos/Hormiga/oru_hormiga.fbx";
    private const string FBX_PLANTA = "Assets/Modelos 3D/BossPlanta/planta_carnivora.fbx";
    private const string FBX_ESPADA = "Assets/Modelos 3D/Armas/blublu_espada.fbx";

    private const string MAT_PRADERA = "Assets/Materials/Pradera.mat";
    private const string MAT_DESIERTO = "Assets/Materials/Desierto.mat";
    private const string MAT_SABANA = "Assets/Materials/CuevaSuelo.mat";
    private const string TEX_ROCAS_CUEVA = "Assets/Texturas/Rocks017_1K-JPG_Color.jpg";
    private const string MAT_IRIS = "Assets/Materials/IrisMaterial.mat";

    private const string FONDO_N1_CAPA1 = "Assets/Texturas/Fondos/Nivel1_Pradera/oru_jardin_capa1_lejana_f015.png";
    private const string FONDO_N1_CAPA2 = "Assets/Texturas/Fondos/Nivel1_Pradera/oru_jardin_capa2_media_f045.png";
    private const string FONDO_N1_CAPA3 = "Assets/Texturas/Fondos/Nivel1_Pradera/oru_jardin_capa3_cercana_f085.png";

    private const string FONDO_N2_CAPA1 = "Assets/Texturas/Fondos/Nivel2_Desierto/nivel2_capa1_background.png";
    private const string FONDO_N2_CAPA2 = "Assets/Texturas/Fondos/Nivel2_Desierto/nivel2_capa2_middleground.png";
    private const string FONDO_N2_CAPA3 = "Assets/Texturas/Fondos/Nivel2_Desierto/nivel2_capa3_foreground.png";

    private const string FONDO_N3_CAPA1 = "Assets/Texturas/Fondos/Nivel3_Sabana/oru_cueva_capa1_lejana_f015.png";
    private const string FONDO_N3_CAPA2 = "Assets/Texturas/Fondos/Nivel3_Sabana/oru_cueva_capa2_media_f045.png";
    private const string FONDO_N3_CAPA3 = "Assets/Texturas/Fondos/Nivel3_Sabana/oru_cueva_capa3_cercana_f085.png";

    [MenuItem("Herramientas/Configurar Escenas y Prefabs Base")]
    public static void EjecutarConfiguracionCompleta()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        ConfigurarRigYPrefabJugador();
        ConfigurarPrefabsEnemigos();
        ConfigurarMenuPrincipal();
        ConfigurarNivel(RUTA_N1, "Nivel2", MAT_PRADERA, 150f, NivelTipo.Pradera);
        ConfigurarNivel(RUTA_N2, "Nivel3", MAT_DESIERTO, 120f, NivelTipo.Desierto);
        ConfigurarNivel(RUTA_N3, "MenuPrincipal", MAT_SABANA, 120f, NivelTipo.Sabana);
        ConfigurarBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(RUTA_MENU);

        Debug.Log("¡Configuración base completada! Menú Principal y Niveles 1, 2 y 3 listos.");
        EditorUtility.DisplayDialog(
            "Configuración completada",
            "Se han configurado correctamente:\n- Rig Humanoid y animaciones de ataque del Jugador\n- Prefabs de enemigos y barra de vida (5 marcas)\n- MenuPrincipal\n- Nivel1 (Pradera)\n- Nivel2 (Desierto + BossGolem)\n- Nivel3 (Sabana + BossPlanta)\n\nYa puedes pulsar Play desde MenuPrincipal.",
            "¡Genial!"
        );
    }

    private enum NivelTipo { Pradera, Desierto, Sabana }

    private static void ConfigurarRigYPrefabJugador()
    {
        // blublu_personaje.fbx de Modelos 3D NO tiene esqueleto/huesos (es malla estática).
        // En cambio, FBX_ANIM_360 sí contiene la malla completa de blublu_personaje CON Rig_Oru,
        // SkinnedMeshRenderer y Avatar Humanoid. Usamos ese FBX con rig como modelo visual del Jugador.
        Avatar avatarHumanoid = null;
        Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(FBX_ANIM_360);
        foreach (Object obj in subAssets)
        {
            if (obj is Avatar av)
            {
                avatarHumanoid = av;
                break;
            }
        }

        GameObject fbxRigged = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_ANIM_360);
        AsegurarClipIdleYCorrerEnAnimator(avatarHumanoid);
        RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CTRL_ANIM_JUGADOR);

        GameObject root = PrefabUtility.LoadPrefabContents(PREFAB_JUGADOR);
        if (root == null) return;

        root.layer = ConfiguracionCapas.LAYER_JUGADOR;

        // Ocultar cubo placeholder raíz del Jugador
        MeshRenderer rootMr = root.GetComponent<MeshRenderer>();
        if (rootMr != null) rootMr.enabled = false;

        ColisionJugador cj = root.GetComponent<ColisionJugador>();
        if (cj != null) cj.vidaMaxima = 5;

        AtaqueJugador atq = root.GetComponent<AtaqueJugador>();
        if (atq != null)
        {
            atq.danioRapido = 1;
            atq.ventanaInicioRapido = 0.25f;
            atq.ventanaFinRapido = 0.85f;
            atq.radioHojaRapida = 0.8f;
            atq.danioCarga = 3;
            atq.cooldownCarga = 3.2f;
            atq.ventanaInicioCarga = 0.55f;
            atq.ventanaFinCarga = 0.90f;
            atq.radioHojaCarga = 1.15f;
        }

        if (fbxRigged != null)
        {
            // Eliminar el modelo estático antiguo (sin huesos) y cualquier hijo duplicado
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
            }

            // Instanciar el modelo con rig (Rig_Oru + SkinnedMeshRenderer)
            GameObject modelo = (GameObject)PrefabUtility.InstantiatePrefab(fbxRigged, root.transform);
            modelo.name = "blublu_personaje";
            modelo.transform.localPosition = Vector3.zero;
            modelo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            modelo.transform.localScale = Vector3.one;

            // Desactivar Camera, Light y planos de referencia que vienen de Blender dentro del FBX
            foreach (Camera cam in modelo.GetComponentsInChildren<Camera>(true))
            {
                cam.enabled = false;
                cam.gameObject.SetActive(false);
            }
            foreach (Light l in modelo.GetComponentsInChildren<Light>(true))
            {
                l.enabled = false;
                l.gameObject.SetActive(false);
            }
            foreach (Transform t in modelo.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = ConfiguracionCapas.LAYER_JUGADOR;
                if (t.name.StartsWith("Ref_"))
                {
                    t.gameObject.SetActive(false);
                }
            }

            // El FBX de blublu_personaje ya viene a escala 1:1 con los pies en y = 0
            modelo.transform.localScale = Vector3.one;
            modelo.transform.localPosition = Vector3.zero;
            modelo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Configurar el Animator único del modelo con rig
            Animator anim = modelo.GetComponent<Animator>();
            if (anim == null) anim = modelo.AddComponent<Animator>();
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;
            if (avatarHumanoid != null) anim.avatar = avatarHumanoid;
            anim.applyRootMotion = false;

            // Vincular modeloVisual en MovimientoJugador
            MovimientoJugador mov = root.GetComponent<MovimientoJugador>();
            if (mov != null)
            {
                mov.modeloVisual = modelo.transform;
                mov.anguloDerecha = 90f;
                mov.anguloIzquierda = -90f;
            }
        }

        MontarEspadaEnMano(root);

        PrefabUtility.SaveAsPrefabAsset(root, PREFAB_JUGADOR);
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static void AsegurarClipIdleYCorrerEnAnimator(Avatar avatarHumanoid)
    {
        // 1. Crear clip "JugadorIdle" (frame 0 en bucle) dentro de FBX_ANIM_RAPIDO
        ModelImporter imp = AssetImporter.GetAtPath(FBX_ANIM_RAPIDO) as ModelImporter;
        if (imp != null)
        {
            ModelImporterClipAnimation[] clips = imp.clipAnimations;
            if (clips == null || clips.Length == 0) clips = imp.defaultClipAnimations;

            bool tieneIdle = false;
            foreach (ModelImporterClipAnimation c in clips)
            {
                if (c.name == "JugadorIdle") { tieneIdle = true; break; }
            }

            if (!tieneIdle && clips.Length > 0)
            {
                ModelImporterClipAnimation baseClip = clips[0];
                ModelImporterClipAnimation idleClip = new ModelImporterClipAnimation
                {
                    name = "JugadorIdle",
                    takeName = baseClip.takeName,
                    firstFrame = 0f,
                    lastFrame = 1f,
                    loopTime = true,
                    lockRootRotation = true,
                    lockRootHeightY = true,
                    lockRootPositionXZ = true,
                    keepOriginalPositionY = true
                };

                var nuevaLista = new System.Collections.Generic.List<ModelImporterClipAnimation>(clips);
                nuevaLista.Add(idleClip);
                imp.clipAnimations = nuevaLista.ToArray();
                imp.SaveAndReimport();
            }
        }

        // 2. Forzar reset limpio del Avatar Humanoid de FBX_ANIM_CORRER (mixamorig:*)
        // pasando primero por None -> SaveAndReimport y luego Human + CreateFromThisModel
        // para que Unity genere el mapeo completo de los 33 huesos mixamorig:* (no vacío).
        ModelImporter impCorrer = AssetImporter.GetAtPath(FBX_ANIM_CORRER) as ModelImporter;
        if (impCorrer != null)
        {
            bool necesitaReset = impCorrer.animationType != ModelImporterAnimationType.Human ||
                                 impCorrer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel ||
                                 impCorrer.humanDescription.human == null ||
                                 impCorrer.humanDescription.human.Length < 10;

            if (necesitaReset)
            {
                impCorrer.animationType = ModelImporterAnimationType.None;
                impCorrer.SaveAndReimport();

                impCorrer = AssetImporter.GetAtPath(FBX_ANIM_CORRER) as ModelImporter;
                impCorrer.animationType = ModelImporterAnimationType.Human;
                impCorrer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                impCorrer.sourceAvatar = null;
                impCorrer.SaveAndReimport();
            }

            impCorrer = AssetImporter.GetAtPath(FBX_ANIM_CORRER) as ModelImporter;
            ModelImporterClipAnimation[] clipsCorrer = impCorrer.clipAnimations;
            if (clipsCorrer == null || clipsCorrer.Length == 0) clipsCorrer = impCorrer.defaultClipAnimations;
            if (clipsCorrer != null && clipsCorrer.Length > 0)
            {
                clipsCorrer[0].name = "Running";
                clipsCorrer[0].loopTime = true;
                clipsCorrer[0].lockRootRotation = true;
                clipsCorrer[0].lockRootHeightY = true;
                // lockRootPositionXZ = false extrae el avance horizontal de Mixamo como Root Motion
                // y al tener applyRootMotion = false lo descarta -> carrera 100% In-Place sin tirones.
                clipsCorrer[0].lockRootPositionXZ = false;
                clipsCorrer[0].keepOriginalPositionY = true;
                clipsCorrer[0].keepOriginalPositionXZ = false;
                impCorrer.clipAnimations = clipsCorrer;
                impCorrer.SaveAndReimport();
            }
        }

        AnimationClip clipIdle = null;
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(FBX_ANIM_RAPIDO))
        {
            if (obj is AnimationClip ac && ac.name == "JugadorIdle") { clipIdle = ac; break; }
        }

        AnimationClip clipCorrer = null;
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(FBX_ANIM_CORRER))
        {
            if (obj is AnimationClip ac && !ac.name.StartsWith("__preview__")) { clipCorrer = ac; break; }
        }

        UnityEditor.Animations.AnimatorController animCtrl =
            AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(CTRL_ANIM_JUGADOR);
        if (animCtrl == null || animCtrl.layers.Length == 0) return;

        // Asegurar parámetro bool "Corriendo"
        bool tieneParam = false;
        foreach (var p in animCtrl.parameters)
        {
            if (p.name == "Corriendo") { tieneParam = true; break; }
        }
        if (!tieneParam)
        {
            animCtrl.AddParameter("Corriendo", AnimatorControllerParameterType.Bool);
        }

        var sm = animCtrl.layers[0].stateMachine;
        UnityEditor.Animations.AnimatorState estadoIdle = null;
        UnityEditor.Animations.AnimatorState estadoCorrer = null;

        foreach (var cs in sm.states)
        {
            if (cs.state == null) continue;
            if (cs.state.name == "Idle") estadoIdle = cs.state;
            if (cs.state.name == "Running") estadoCorrer = cs.state;
        }

        if (estadoIdle != null && clipIdle != null)
        {
            estadoIdle.motion = clipIdle;
        }

        if (clipCorrer != null)
        {
            if (estadoCorrer == null)
            {
                estadoCorrer = sm.AddState("Running", new Vector3(220f, 260f, 0f));
            }
            estadoCorrer.motion = clipCorrer;
            estadoCorrer.speed = 1.15f;

            if (estadoIdle != null)
            {
                bool idleARun = false;
                foreach (var tr in estadoIdle.transitions)
                {
                    if (tr.destinationState == estadoCorrer) { idleARun = true; break; }
                }
                if (!idleARun)
                {
                    var t1 = estadoIdle.AddTransition(estadoCorrer);
                    t1.hasExitTime = false;
                    t1.duration = 0.08f;
                    t1.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Corriendo");
                }

                bool runAIdle = false;
                foreach (var tr in estadoCorrer.transitions)
                {
                    if (tr.destinationState == estadoIdle) { runAIdle = true; break; }
                }
                if (!runAIdle)
                {
                    var t2 = estadoCorrer.AddTransition(estadoIdle);
                    t2.hasExitTime = false;
                    t2.duration = 0.08f;
                    t2.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0f, "Corriendo");
                }
            }
        }

        EditorUtility.SetDirty(animCtrl);
    }

    private static bool MontarEspadaEnMano(GameObject jugadorRoot)
    {
        GameObject fbxEspada = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_ESPADA);
        if (fbxEspada == null || jugadorRoot == null) return false;

        Transform manoDer = BuscarHijoRecursivo(jugadorRoot.transform, "hand.R");
        if (manoDer == null) return false;

        for (int i = manoDer.childCount - 1; i >= 0; i--)
        {
            Transform hijo = manoDer.GetChild(i);
            if (hijo.name.ToLowerInvariant().Contains("espada"))
            {
                Object.DestroyImmediate(hijo.gameObject);
            }
        }

        GameObject espada = (GameObject)PrefabUtility.InstantiatePrefab(fbxEspada, manoDer);
        espada.name = "blublu_espada";
        // IMPORTANTE: el hueso hand.R del FBX está en escala 100x (centímetros), así que localPosition DEBE ser (0,0,0)
        // para que la empuñadura quede pegada exactamente a la palma de la mano derecha sin desplazarse al aire.
        espada.transform.localPosition = Vector3.zero;
        espada.transform.localRotation = Quaternion.Euler(-75f, 10f, -90f);
        espada.transform.localScale = Vector3.one;

        foreach (Transform t in espada.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = ConfiguracionCapas.LAYER_JUGADOR;
            Collider c = t.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }

        // Normalizar el tamaño real de la espada a ~1.4 unidades de mundo (independiente de la escala del hueso hand.R)
        Renderer[] rends = espada.GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (maxDim > 0.0001f)
            {
                float factor = 1.4f / maxDim;
                espada.transform.localScale = Vector3.one * factor;
            }
        }

        return true;
    }

    private static Transform BuscarHijoRecursivo(Transform padre, string nombre)
    {
        foreach (Transform t in padre.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == nombre) return t;
        }
        return null;
    }

    private static void ConfigurarPrefabsEnemigos()
    {
        ConfigurarPrefabEnemigo(PREFAB_CRAWLER, 3, false);
        ConfigurarPrefabEnemigo(PREFAB_VOLADOR, 2, true);
    }

    private static void ConfigurarPrefabEnemigo(string ruta, int vida, bool esVolador)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(ruta);
        if (root == null) return;

        root.tag = "Enemigo";
        root.layer = ConfiguracionCapas.LAYER_ENEMIGO;

        VidaEnemigo v = root.GetComponent<VidaEnemigo>();
        if (v == null) v = root.AddComponent<VidaEnemigo>();
        v.vidaMaxima = vida;

        Rigidbody rb = root.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
        }

        if (esVolador)
        {
            MovimientoInsecto mi = root.GetComponent<MovimientoInsecto>();
            if (mi != null)
            {
                mi.velocidadPatrulla = 3.5f;
                mi.distanciaDeteccion = 30f;
                mi.velocidadAcecho = 6.5f;
                mi.alturaAcecho = 3.8f;
                mi.alturaMinimaAtaque = 1.7f;
                mi.velocidadPlacaje = 13f;
                mi.danioPlacaje = 1;
            }
        }

        PrefabUtility.SaveAsPrefabAsset(root, ruta);
        PrefabUtility.UnloadPrefabContents(root);
    }

    private static void ConfigurarMenuPrincipal()
    {
        Scene escena = EditorSceneManager.OpenScene(RUTA_MENU, OpenSceneMode.Single);

        // 1. Asegurar EventSystem compatible con Unity Input System
        EventSystem ev = Object.FindFirstObjectByType<EventSystem>();
        if (ev == null)
        {
            GameObject evObj = new GameObject("EventSystem");
            ev = evObj.AddComponent<EventSystem>();
        }
        StandaloneInputModule legacyMod = ev.GetComponent<StandaloneInputModule>();
        if (legacyMod != null) Object.DestroyImmediate(legacyMod);
        if (ev.GetComponent<InputSystemUIInputModule>() == null)
        {
            ev.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        // 2. Asegurar controlador de menú
        MenuPrincipalController ctrl = Object.FindFirstObjectByType<MenuPrincipalController>();
        if (ctrl == null)
        {
            GameObject ctrlObj = new GameObject("MenuPrincipalController");
            ctrl = ctrlObj.AddComponent<MenuPrincipalController>();
        }
        ctrl.escenaPrimerNivel = "Nivel1";

        // 3. Reemplazar textos TMP sin fuente por Unity UI Text nativo (LegacyRuntime.ttf)
        Font fuenteNativa = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        AsegurarTextoEnObjeto("Insedious", "INSEDIOUS", fuenteNativa, 64, Color.white);
        AsegurarTextoEnBoton("BotonIniciarJuego", "INICIAR JUEGO", fuenteNativa, 28, Color.white);
        AsegurarTextoEnBoton("BotonInstrucciones", "INSTRUCCIONES", fuenteNativa, 24, new Color(0.9f, 0.9f, 0.9f));
        AsegurarTextoEnBoton("BotonHistoria", "HISTORIA", fuenteNativa, 24, new Color(0.9f, 0.9f, 0.9f));
        AsegurarTextoEnBoton("BotonAjustes", "AJUSTES", fuenteNativa, 24, new Color(0.9f, 0.9f, 0.9f));

        // 4. Conectar evento persistente en BotonIniciarJuego -> IniciarJuego()
        GameObject btnObj = GameObject.Find("BotonIniciarJuego");
        if (btnObj != null)
        {
            Button btn = btnObj.GetComponent<Button>();
            if (btn != null)
            {
                while (btn.onClick.GetPersistentEventCount() > 0)
                {
                    UnityEventTools.RemovePersistentListener(btn.onClick, 0);
                }
                UnityEventTools.AddPersistentListener(btn.onClick, ctrl.IniciarJuego);
            }
        }

        EditorSceneManager.SaveScene(escena);
    }

    private static void AsegurarTextoEnObjeto(string nombreObjeto, string contenido, Font fuente, int tamano, Color color)
    {
        GameObject obj = GameObject.Find(nombreObjeto);
        if (obj == null) return;

        EliminarTMP(obj);

        Text txt = obj.GetComponent<Text>();
        if (txt == null) txt = obj.AddComponent<Text>();
        txt.text = contenido;
        txt.font = fuente;
        txt.fontSize = tamano;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = color;
        txt.horizontalOverflow = HorizontalWrapMode.Overflow;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
    }

    private static void AsegurarTextoEnBoton(string nombreBoton, string contenido, Font fuente, int tamano, Color color)
    {
        GameObject btnObj = GameObject.Find(nombreBoton);
        if (btnObj == null) return;

        GameObject hijoTexto = btnObj.transform.childCount > 0 ? btnObj.transform.GetChild(0).gameObject : null;
        if (hijoTexto == null)
        {
            hijoTexto = new GameObject("Texto");
            hijoTexto.transform.SetParent(btnObj.transform, false);
            RectTransform rt = hijoTexto.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        EliminarTMP(hijoTexto);

        Text txt = hijoTexto.GetComponent<Text>();
        if (txt == null) txt = hijoTexto.AddComponent<Text>();
        txt.text = contenido;
        txt.font = fuente;
        txt.fontSize = tamano;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = color;
        txt.raycastTarget = false;
    }

    private static void EliminarTMP(GameObject obj)
    {
        Component[] comps = obj.GetComponents<Component>();
        foreach (Component c in comps)
        {
            if (c != null && c.GetType().Name.Contains("TextMeshPro"))
            {
                Object.DestroyImmediate(c);
            }
        }
    }

    private static void ConfigurarNivel(string rutaEscena, string siguienteEscena, string rutaMaterial, float anchoSuelo, NivelTipo tipo)
    {
        Scene escena = EditorSceneManager.OpenScene(rutaEscena, OpenSceneMode.Single);

        // 1. Limpiar objetos sueltos/duplicados en la raíz (como blublu_personaje suelto o Enemigo_Prueba)
        foreach (GameObject root in escena.GetRootGameObjects())
        {
            if (root == null) continue;
            string n = root.name.ToLowerInvariant();
            if (n.Contains("blublu") || n.Contains("enemigo_prueba"))
            {
                Object.DestroyImmediate(root);
            }
        }

        // 2. Suelo sólido (en Nivel 2 con 3 agujeros saltables al inicio y arena del Boss sólida)
        if (tipo == NivelTipo.Desierto)
        {
            ConfigurarSueloConAgujerosNivel2(anchoSuelo, rutaMaterial);
        }
        else
        {
            ConfigurarSuelo(anchoSuelo, rutaMaterial);
        }

        // 3. Límites físicos izquierda y derecha para evitar caer al vacío
        ConfigurarLimitesMapa(anchoSuelo);

        // 4. Reemplazar cualquier instancia previa de Jugador por un prefab 100% limpio
        //    (elimina automáticamente el blublu_personaje duplicado que había dentro de Jugador en Nivel2 y Nivel3)
        foreach (GameObject jPrevio in GameObject.FindGameObjectsWithTag("Player"))
        {
            Object.DestroyImmediate(jPrevio);
        }
        GameObject jugadorPorNombre = GameObject.Find("Jugador");
        if (jugadorPorNombre != null)
        {
            Object.DestroyImmediate(jugadorPorNombre);
        }

        GameObject prefabJugador = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_JUGADOR);
        GameObject jugador = (GameObject)PrefabUtility.InstantiatePrefab(prefabJugador);
        float xInicio = -anchoSuelo * 0.5f + 6f;
        jugador.transform.position = new Vector3(xInicio, 0.05f, 0.5f);
        jugador.layer = ConfiguracionCapas.LAYER_JUGADOR;

        // 5. Asegurar Transición Iris
        IrisTransicion iris = AsegurarTransicionIris();

        // 6. Asegurar Bandera de cambio de nivel al extremo derecho
        float xBandera = anchoSuelo * 0.5f - 5f;
        AsegurarBandera(xBandera, siguienteEscena, iris);

        // 7. Configurar Cámara para que el suelo cubra todo el plano inferior sin vacío
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.transform.rotation = Quaternion.Euler(6f, 0f, 0f);
            CameraFollow follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.jugador = jugador.transform;
            follow.desplazamiento = new Vector3(0f, 3.0f, -10f);
            follow.usarLimites = true;
            follow.limiteMinX = -anchoSuelo * 0.5f + 10f;
            follow.limiteMaxX = anchoSuelo * 0.5f - 10f;
        }

        // 8. Configurar Enemigos y Bosses según el escenario
        GameObject prefabCrawler = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_CRAWLER);
        GameObject prefabVolador = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_VOLADOR);

        if (tipo == NivelTipo.Pradera)
        {
            MontarFondoParallaxNivel1();

            // Sin murciélagos en Nivel 1
            foreach (MovimientoInsecto v in Object.FindObjectsByType<MovimientoInsecto>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(v.gameObject);
            }

            // 5 hormigas repartidas a lo largo del Nivel 1 ampliado (150 unidades)
            foreach (EnemyCrawler c in Object.FindObjectsByType<EnemyCrawler>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(c.gameObject);
            }
            if (prefabCrawler != null)
            {
                float[] posHormigasN1 = { -44f, -18f, 8f, 34f, 54f };
                foreach (float px in posHormigasN1)
                {
                    InstanciarEnemigo(prefabCrawler, new Vector3(px, 1.35f, 0.5f), jugador.transform);
                }
            }
        }
        else if (tipo == NivelTipo.Desierto)
        {
            MontarFondoParallaxNivel2();

            foreach (MovimientoInsecto v in Object.FindObjectsByType<MovimientoInsecto>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(v.gameObject);
            }

            if (Object.FindObjectsByType<EnemyCrawler>(FindObjectsSortMode.None).Length == 0 && prefabCrawler != null)
            {
                // Colocadas en el centro de los tramos seguros entre agujeros
                InstanciarEnemigo(prefabCrawler, new Vector3(-27f, 1.35f, 0.5f), jugador.transform);
                InstanciarEnemigo(prefabCrawler, new Vector3(-9f, 1.35f, 0.5f), jugador.transform);
            }

            BossGolemAI golem = Object.FindFirstObjectByType<BossGolemAI>();
            if (golem == null)
            {
                GameObject golemObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                golemObj.name = "BossGolem";
                golemObj.AddComponent<Rigidbody>();
                golem = golemObj.AddComponent<BossGolemAI>();
            }
            golem.transform.position = new Vector3(anchoSuelo * 0.5f - 22f, 0.05f, 0.5f);
            golem.jugador = jugador.transform;
            golem.prefabEnemigo = prefabCrawler;
            MontarModeloBossGolem(golem);
        }
        else if (tipo == NivelTipo.Sabana)
        {
            MontarFondoParallaxNivel3();
            ConfigurarEstalactitasNivel3();

            foreach (EnemyCrawler c in Object.FindObjectsByType<EnemyCrawler>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(c.gameObject);
            }

            if (Object.FindObjectsByType<MovimientoInsecto>(FindObjectsSortMode.None).Length == 0 && prefabVolador != null)
            {
                InstanciarEnemigo(prefabVolador, new Vector3(-20f, 5.5f, 0.5f), jugador.transform);
                InstanciarEnemigo(prefabVolador, new Vector3(0f, 6f, 0.5f), jugador.transform);
                InstanciarEnemigo(prefabVolador, new Vector3(18f, 5.5f, 0.5f), jugador.transform);
            }

            BossPlantaAI planta = Object.FindFirstObjectByType<BossPlantaAI>();
            if (planta == null)
            {
                GameObject plantaObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plantaObj.name = "BossPlanta";
                plantaObj.transform.localScale = new Vector3(3f, 4.5f, 3f);
                Renderer r = plantaObj.GetComponent<Renderer>();
                if (r != null)
                {
                    const string rutaMatPlanta = "Assets/Materials/PlantaCarnivora.mat";
                    Material matPlanta = AssetDatabase.LoadAssetAtPath<Material>(rutaMatPlanta);
                    if (matPlanta == null)
                    {
                        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                        matPlanta = new Material(shader);
                        matPlanta.color = new Color(0.18f, 0.65f, 0.22f);
                        AssetDatabase.CreateAsset(matPlanta, rutaMatPlanta);
                    }
                    r.sharedMaterial = matPlanta;
                }
                plantaObj.AddComponent<Rigidbody>();
                planta = plantaObj.AddComponent<BossPlantaAI>();
            }
            planta.gameObject.layer = ConfiguracionCapas.LAYER_BOSS;
            planta.transform.position = new Vector3(anchoSuelo * 0.5f - 22f, 2.3f, 0.5f);
            planta.jugador = jugador.transform;
            planta.prefabEnemigoVolador = prefabVolador;
        }

        EditorSceneManager.SaveScene(escena);
    }

    private static void ConfigurarSuelo(float ancho, string rutaMaterial)
    {
        GameObject sueloAnterior = GameObject.Find("Suelo");
        if (sueloAnterior != null)
        {
            Object.DestroyImmediate(sueloAnterior);
        }

        // Suelo con superficie en y = 0, desde z = -18 (detrás de cámara) hasta z = +4 (justo delante del fondo parallax)
        // y 40 unidades más ancho que los límites para que nunca se vea una esquina ni doble capa al saltar.
        GameObject suelo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        suelo.name = "Suelo";
        suelo.tag = "Suelo";
        suelo.transform.position = new Vector3(0f, -5f, -7f);
        suelo.transform.localScale = new Vector3(ancho + 40f, 10f, 22f);

        Material mat = rutaMaterial == MAT_SABANA
            ? ObtenerOCrearMaterialSueloCueva()
            : AssetDatabase.LoadAssetAtPath<Material>(rutaMaterial);

        if (mat != null)
        {
            Renderer r = suelo.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }
    }

    private static Material ObtenerOCrearMaterialSueloCueva()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MAT_SABANA);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, MAT_SABANA);
        }

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TEX_ROCAS_CUEVA);
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
            mat.SetTextureScale("_BaseMap", new Vector2(18f, 3f));
            mat.mainTextureScale = new Vector2(18f, 3f);
        }

        // Tono azul pizarra oscuro a juego con las paredes y cristales de la cueva
        Color tonoCueva = new Color(0.16f, 0.19f, 0.28f, 1f);
        mat.SetColor("_BaseColor", tonoCueva);
        mat.color = tonoCueva;
        mat.SetFloat("_Smoothness", 0.15f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void ConfigurarLimitesMapa(float ancho)
    {
        EliminarSiExiste("LimiteIzquierdo");
        EliminarSiExiste("LimiteDerecho");

        float mitad = ancho * 0.5f;
        CrearPared("LimiteIzquierdo", new Vector3(-mitad + 1f, 15f, 0.5f));
        CrearPared("LimiteDerecho", new Vector3(mitad - 1f, 15f, 0.5f));
    }

    private static void CrearPared(string nombre, Vector3 posicion)
    {
        GameObject pared = new GameObject(nombre);
        pared.transform.position = posicion;
        BoxCollider box = pared.AddComponent<BoxCollider>();
        box.size = new Vector3(2f, 40f, 12f);
    }

    private static IrisTransicion AsegurarTransicionIris()
    {
        IrisTransicion existente = Object.FindFirstObjectByType<IrisTransicion>();
        if (existente != null) return existente;

        GameObject canvasObj = new GameObject("Transicion");
        canvasObj.layer = 5;
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject irisObj = new GameObject("Iris");
        irisObj.layer = 5;
        irisObj.transform.SetParent(canvasObj.transform, false);

        RectTransform rt = irisObj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = irisObj.AddComponent<Image>();
        img.raycastTarget = false;
        Material matIris = AssetDatabase.LoadAssetAtPath<Material>(MAT_IRIS);
        if (matIris != null) img.material = matIris;

        return irisObj.AddComponent<IrisTransicion>();
    }

    private static void AsegurarBandera(float posX, string siguienteEscena, IrisTransicion iris)
    {
        // Reconstruir siempre con el modelo low-poly de bandera de checkpoint
        EliminarSiExiste("Bandera");

        const string rutaMallaTela = "Assets/Materials/MallaBandera.asset";
        Mesh mallaTela = AssetDatabase.LoadAssetAtPath<Mesh>(rutaMallaTela);
        if (mallaTela == null)
        {
            mallaTela = CambioNivel.CrearMallaTelaBandera(2.1f, 1.15f);
            AssetDatabase.CreateAsset(mallaTela, rutaMallaTela);
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        Material matPiedra = ObtenerOCrearMaterialSimple("Assets/Materials/BanderaPiedra.mat", shader, new Color(0.28f, 0.30f, 0.34f, 1f));
        Material matMastil = ObtenerOCrearMaterialSimple("Assets/Materials/BanderaMastil.mat", shader, new Color(0.72f, 0.72f, 0.76f, 1f));
        Material matDorado = ObtenerOCrearMaterialSimple("Assets/Materials/BanderaDorado.mat", shader, new Color(0.95f, 0.78f, 0.22f, 1f));
        Material matTela = ObtenerOCrearMaterialSimple("Assets/Materials/BanderaTela.mat", shader, new Color(0.18f, 0.88f, 0.35f, 1f));

        GameObject bandera = new GameObject("Bandera");
        bandera.transform.position = new Vector3(posX, 0f, 0.5f);

        BoxCollider trigger = bandera.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 2.2f, 0f);
        trigger.size = new Vector3(1.8f, 4.4f, 2.5f);

        // 1. Pedestal de piedra
        GameObject basePiedra = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        basePiedra.name = "BasePiedra";
        basePiedra.transform.SetParent(bandera.transform, false);
        basePiedra.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        basePiedra.transform.localScale = new Vector3(1.1f, 0.15f, 1.1f);
        Object.DestroyImmediate(basePiedra.GetComponent<Collider>());
        basePiedra.GetComponent<Renderer>().sharedMaterial = matPiedra;

        // 2. Mástil
        GameObject mastil = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        mastil.name = "Mastil";
        mastil.transform.SetParent(bandera.transform, false);
        mastil.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        mastil.transform.localScale = new Vector3(0.14f, 2.15f, 0.14f);
        Object.DestroyImmediate(mastil.GetComponent<Collider>());
        mastil.GetComponent<Renderer>().sharedMaterial = matMastil;

        // 3. Remate dorado superior
        GameObject punta = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        punta.name = "PuntaMastil";
        punta.transform.SetParent(bandera.transform, false);
        punta.transform.localPosition = new Vector3(0f, 4.4f, 0f);
        punta.transform.localScale = Vector3.one * 0.34f;
        Object.DestroyImmediate(punta.GetComponent<Collider>());
        punta.GetComponent<Renderer>().sharedMaterial = matDorado;

        // 4. Tela low-poly del estandarte (cambia de rojo a verde según el Boss y ondea)
        GameObject tela = new GameObject("TelaBandera");
        tela.transform.SetParent(bandera.transform, false);
        tela.transform.localPosition = new Vector3(0.05f, 3.1f, 0f);
        MeshFilter mf = tela.AddComponent<MeshFilter>();
        mf.sharedMesh = mallaTela;
        MeshRenderer mrTela = tela.AddComponent<MeshRenderer>();
        mrTela.sharedMaterial = matTela;

        CambioNivel cn = bandera.AddComponent<CambioNivel>();
        cn.nombreEscena = siguienteEscena;
        cn.iris = iris;
        cn.rendererTelaBandera = mrTela;
    }

    private static Material ObtenerOCrearMaterialSimple(string ruta, Shader shader, Color color)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, ruta);
        }
        mat.SetColor("_BaseColor", color);
        mat.color = color;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void InstanciarEnemigo(GameObject prefab, Vector3 posicion, Transform jugador)
    {
        GameObject instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instancia.transform.position = posicion;

        EnemyCrawler crawler = instancia.GetComponent<EnemyCrawler>();
        if (crawler != null) crawler.jugador = jugador;

        MovimientoInsecto volador = instancia.GetComponent<MovimientoInsecto>();
        if (volador != null) volador.jugador = jugador;
    }

    private static void EliminarSiExiste(string nombre)
    {
        GameObject obj = GameObject.Find(nombre);
        if (obj != null) Object.DestroyImmediate(obj);
    }

    [MenuItem("Herramientas/Aplicar Modelos 3D y Animaciones")]
    public static void AplicarModelos3D()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        AssetDatabase.Refresh();

        ConfigurarRigYPrefabJugador();
        bool espadaOk = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_ESPADA) != null;
        bool murcielagoOk = MontarModeloEnPrefab(PREFAB_VOLADOR, FBX_MURCIELAGO, "oru_murcielago_cristal", 1.8f, false, ConfiguracionCapas.LAYER_ENEMIGO);
        bool hormigaOk = MontarModeloEnPrefab(PREFAB_CRAWLER, FBX_HORMIGA, "oru_hormiga", 1.8f, true, ConfiguracionCapas.LAYER_ENEMIGO);

        Scene escena2 = EditorSceneManager.OpenScene(RUTA_N2, OpenSceneMode.Single);
        BossGolemAI golem = Object.FindFirstObjectByType<BossGolemAI>();
        bool golemOk = false;
        if (golem != null)
        {
            MontarModeloBossGolem(golem);
            EditorSceneManager.SaveScene(escena2);
            golemOk = true;
        }

        Scene escena3 = EditorSceneManager.OpenScene(RUTA_N3, OpenSceneMode.Single);
        BossPlantaAI planta = Object.FindFirstObjectByType<BossPlantaAI>();
        bool plantaOk = false;
        if (planta != null)
        {
            plantaOk = MontarModeloBossPlanta(planta);
            if (plantaOk) EditorSceneManager.SaveScene(escena3);
        }

        AnimationClip clipCorrerCheck = null;
        foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(FBX_ANIM_CORRER))
        {
            if (obj is AnimationClip ac && !ac.name.StartsWith("__preview__")) { clipCorrerCheck = ac; break; }
        }
        bool correrHumanoidOk = clipCorrerCheck != null && clipCorrerCheck.isHumanMotion;

        AssetDatabase.SaveAssets();
        string resumen =
            $"- Animaciones del Jugador (Animator único): OK\n" +
            $"- Animación Correr (Humanoid retargeting): {(correrHumanoidOk ? "OK" : "ERROR - revisar Avatar")}\n" +
            $"- BossGolem (Nivel 2): {(golemOk ? "OK" : "No encontrado")}\n" +
            $"- Murciélago (InsectoVolador.prefab): {(murcielagoOk ? "OK" : "Falta FBX")}\n" +
            $"- Hormiga (Enemigo_Basico_1.prefab): {(hormigaOk ? "OK" : "Falta oru_hormiga.fbx")}\n" +
            $"- BossPlanta (Nivel 3): {(plantaOk ? "OK" : "Falta planta_carnivora.fbx")}\n" +
            $"- Espada en hand.R (Jugador): {(espadaOk ? "OK" : "Falta blublu_espada.fbx")}";

        EditorUtility.DisplayDialog("Modelos 3D y Animaciones", resumen, "Entendido");
    }

    private static bool MontarModeloBossPlanta(BossPlantaAI planta)
    {
        GameObject fbxPlanta = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_PLANTA);
        if (fbxPlanta == null || planta == null) return false;

        GameObject plantaObj = planta.gameObject;
        plantaObj.layer = ConfiguracionCapas.LAYER_BOSS;
        plantaObj.transform.localScale = Vector3.one;
        plantaObj.transform.position = new Vector3(plantaObj.transform.position.x, 0.02f, 0.5f);

        MeshRenderer rootRenderer = plantaObj.GetComponent<MeshRenderer>();
        if (rootRenderer != null) rootRenderer.enabled = false;

        BoxCollider box = plantaObj.GetComponent<BoxCollider>();
        if (box == null) box = plantaObj.AddComponent<BoxCollider>();
        box.size = new Vector3(3f, 4.5f, 3f);
        box.center = new Vector3(0f, 2.25f, 0f);

        for (int i = plantaObj.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(plantaObj.transform.GetChild(i).gameObject);
        }

        GameObject modelo = (GameObject)PrefabUtility.InstantiatePrefab(fbxPlanta, plantaObj.transform);
        modelo.name = "planta_carnivora";
        modelo.transform.localPosition = Vector3.zero;
        modelo.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        modelo.transform.localScale = Vector3.one;

        foreach (Transform t in modelo.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = ConfiguracionCapas.LAYER_BOSS;
        }

        AjustarEscalaYBasePorVertices(plantaObj.transform, modelo.transform, 4.5f, true);
        planta.modeloVisual = modelo.transform;
        planta.anguloDerecha = 90f;
        planta.anguloIzquierda = -90f;
        return true;
    }

    private static bool MontarModeloEnPrefab(string rutaPrefab, string rutaFbx, string nombreHijo, float alturaObjetivo, bool apoyarPiesEnSuelo, int capa)
    {
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(rutaFbx);
        if (fbx == null) return false;

        GameObject root = PrefabUtility.LoadPrefabContents(rutaPrefab);
        if (root == null) return false;

        root.layer = capa;
        root.transform.localScale = Vector3.one;

        // Eliminar definitivamente el MeshRenderer y MeshFilter placeholder del objeto raíz
        // (así ningún override de escena puede volver a mostrar la esfera/cubo gris)
        MeshRenderer rootRenderer = root.GetComponent<MeshRenderer>();
        if (rootRenderer != null) Object.DestroyImmediate(rootRenderer);
        MeshFilter rootFilter = root.GetComponent<MeshFilter>();
        if (rootFilter != null) Object.DestroyImmediate(rootFilter);

        if (apoyarPiesEnSuelo)
        {
            BoxCollider box = root.GetComponent<BoxCollider>();
            if (box != null)
            {
                box.size = new Vector3(1.5f, alturaObjetivo, 1.5f);
                box.center = new Vector3(0f, alturaObjetivo * 0.5f, 0f);
            }
        }

        for (int i = root.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
        }

        GameObject modelo = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
        modelo.name = nombreHijo;
        modelo.transform.localPosition = Vector3.zero;
        modelo.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        modelo.transform.localScale = Vector3.one;

        foreach (Transform t in modelo.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = capa;
        }

        AjustarEscalaYBasePorVertices(root.transform, modelo.transform, alturaObjetivo, apoyarPiesEnSuelo);

        EnemyCrawler crawler = root.GetComponent<EnemyCrawler>();
        if (crawler != null) crawler.modeloVisual = modelo.transform;

        MovimientoInsecto volador = root.GetComponent<MovimientoInsecto>();
        if (volador != null) volador.modeloVisual = modelo.transform;

        PrefabUtility.SaveAsPrefabAsset(root, rutaPrefab);
        PrefabUtility.UnloadPrefabContents(root);
        return true;
    }

    private static void MontarModeloBossGolem(BossGolemAI golem)
    {
        if (golem == null) return;

        GameObject golemObj = golem.gameObject;
        golemObj.layer = ConfiguracionCapas.LAYER_BOSS;
        golemObj.transform.localScale = Vector3.one;
        golemObj.transform.position = new Vector3(golemObj.transform.position.x, 0.02f, 0.5f);

        MeshRenderer rootRenderer = golemObj.GetComponent<MeshRenderer>();
        if (rootRenderer != null) rootRenderer.enabled = false;

        BoxCollider box = golemObj.GetComponent<BoxCollider>();
        if (box == null) box = golemObj.AddComponent<BoxCollider>();
        box.size = new Vector3(3.2f, 5f, 3.2f);
        box.center = new Vector3(0f, 2.5f, 0f);

        for (int i = golemObj.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(golemObj.transform.GetChild(i).gameObject);
        }

        GameObject fbxGolem = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_GOLEM);
        if (fbxGolem == null)
        {
            Debug.LogWarning("No se encontró el FBX del Golem en: " + FBX_GOLEM);
            if (rootRenderer != null) rootRenderer.enabled = true;
            return;
        }

        GameObject modelo = (GameObject)PrefabUtility.InstantiatePrefab(fbxGolem, golemObj.transform);
        modelo.name = "oru_golem_jefe";
        modelo.transform.localPosition = Vector3.zero;
        modelo.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        modelo.transform.localScale = Vector3.one;

        foreach (Transform t in modelo.GetComponentsInChildren<Transform>(true))
        {
            t.gameObject.layer = ConfiguracionCapas.LAYER_BOSS;
        }

        AjustarEscalaYBasePorVertices(golemObj.transform, modelo.transform, 5f, true);

        golem.modeloVisual = modelo.transform;
        golem.anguloDerecha = 90f;
        golem.anguloIzquierda = -90f;
    }

    private static void AjustarEscalaYBasePorVertices(Transform raiz, Transform modelo, float alturaObjetivo, bool apoyarPiesEnCero)
    {
        if (!CalcularRangoYLocal(raiz, modelo, out float minY, out float maxY))
            return;

        float alturaActual = maxY - minY;
        if (alturaActual > 0.001f)
        {
            float factor = alturaObjetivo / alturaActual;
            modelo.localScale = Vector3.one * factor;
        }

        if (CalcularRangoYLocal(raiz, modelo, out minY, out maxY))
        {
            if (apoyarPiesEnCero)
            {
                // Coloca el vértice más bajo (los pies) exactamente en y = 0 local
                modelo.localPosition = new Vector3(0f, -minY, 0f);
            }
            else
            {
                // Centra verticalmente en y = 0 (ideal para enemigos voladores)
                float centroY = (minY + maxY) * 0.5f;
                modelo.localPosition = new Vector3(0f, -centroY, 0f);
            }
        }
    }

    private static bool CalcularRangoYLocal(Transform raiz, Transform modelo, out float minY, out float maxY)
    {
        minY = float.MaxValue;
        maxY = float.MinValue;
        bool encontrado = false;

        foreach (MeshFilter mf in modelo.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            foreach (Vector3 v in mf.sharedMesh.vertices)
            {
                Vector3 localEnRaiz = raiz.InverseTransformPoint(mf.transform.TransformPoint(v));
                if (localEnRaiz.y < minY) minY = localEnRaiz.y;
                if (localEnRaiz.y > maxY) maxY = localEnRaiz.y;
                encontrado = true;
            }
        }

        foreach (SkinnedMeshRenderer smr in modelo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (smr.sharedMesh == null) continue;
            Mesh baked = new Mesh();
            // useScale: true hornea ya con la escala del SkinnedMeshRenderer para no duplicar escala en huesos
            smr.BakeMesh(baked, true);
            Matrix4x4 trsSinEscala = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            foreach (Vector3 v in baked.vertices)
            {
                Vector3 mundo = trsSinEscala.MultiplyPoint3x4(v);
                Vector3 localEnRaiz = raiz.InverseTransformPoint(mundo);
                if (localEnRaiz.y < minY) minY = localEnRaiz.y;
                if (localEnRaiz.y > maxY) maxY = localEnRaiz.y;
                encontrado = true;
            }
            Object.DestroyImmediate(baked);
        }

        return encontrado;
    }

    [MenuItem("Herramientas/Aplicar Fondo Parallax (Nivel 1)")]
    public static void AplicarSoloFondoNivel1()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        AssetDatabase.Refresh();
        Scene escena = EditorSceneManager.OpenScene(RUTA_N1, OpenSceneMode.Single);
        bool ok = MontarFondoParallaxNivel1();
        EditorSceneManager.SaveScene(escena);

        EditorUtility.DisplayDialog(
            "Fondo Parallax Nivel 1",
            ok
                ? "Se han configurado las 3 capas de fondo parallax (lejana 0.15, media 0.45 y cercana 0.85) en Nivel1.\n\nPulsa Play para ver cómo avanza con el jugador."
                : "No se encontraron las texturas del fondo en Assets/Texturas/Fondos/Nivel1_Pradera/.",
            "¡Genial!"
        );
    }

    [MenuItem("Herramientas/Aplicar Fondo Parallax (Nivel 2)")]
    public static void AplicarSoloFondoNivel2()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        AssetDatabase.Refresh();
        Scene escena = EditorSceneManager.OpenScene(RUTA_N2, OpenSceneMode.Single);
        bool ok = MontarFondoParallaxNivel2();
        EditorSceneManager.SaveScene(escena);

        EditorUtility.DisplayDialog(
            "Fondo Parallax Nivel 2",
            ok
                ? "Se han configurado las 3 capas de fondo parallax (background 0.18, middleground 0.60 y foreground 0.90) en Nivel2.\n\nPulsa Play para verlo en acción."
                : "No se encontraron las texturas del fondo en Assets/Texturas/Fondos/Nivel2_Desierto/.",
            "¡Genial!"
        );
    }

    [MenuItem("Herramientas/Aplicar Fondo Parallax (Nivel 3)")]
    public static void AplicarSoloFondoNivel3()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        AssetDatabase.Refresh();
        Scene escena = EditorSceneManager.OpenScene(RUTA_N3, OpenSceneMode.Single);
        bool ok = MontarFondoParallaxNivel3();
        EditorSceneManager.SaveScene(escena);

        EditorUtility.DisplayDialog(
            "Fondo Parallax Nivel 3",
            ok
                ? "Se han configurado las 3 capas de fondo parallax (lejana 0.15, media 0.45 y cercana 0.85) en Nivel3.\n\nPulsa Play para verlo en acción."
                : "No se encontraron las texturas del fondo en Assets/Texturas/Fondos/Nivel3_Sabana/.",
            "¡Genial!"
        );
    }

    private static bool MontarFondoParallaxNivel1()
    {
        return MontarFondoParallaxGenerico(
            "FondoParallax_Nivel1",
            FONDO_N1_CAPA1, 0.15f,
            FONDO_N1_CAPA2, 0.45f,
            FONDO_N1_CAPA3, 0.85f
        );
    }

    private static bool MontarFondoParallaxNivel2()
    {
        return MontarFondoParallaxGenerico(
            "FondoParallax_Nivel2",
            FONDO_N2_CAPA1, 0.18f,
            FONDO_N2_CAPA2, 0.60f,
            FONDO_N2_CAPA3, 0.90f
        );
    }

    private static bool MontarFondoParallaxNivel3()
    {
        return MontarFondoParallaxGenerico(
            "FondoParallax_Nivel3",
            FONDO_N3_CAPA1, 0.15f,
            FONDO_N3_CAPA2, 0.45f,
            FONDO_N3_CAPA3, 0.85f
        );
    }

    private static bool MontarFondoParallaxGenerico(
        string nombreContenedor,
        string rutaCapa1, float factor1,
        string rutaCapa2, float factor2,
        string rutaCapa3, float factor3)
    {
        Sprite s1 = ImportarSpriteFondo(rutaCapa1);
        Sprite s2 = ImportarSpriteFondo(rutaCapa2);
        Sprite s3 = ImportarSpriteFondo(rutaCapa3);
        if (s1 == null || s2 == null || s3 == null) return false;

        EliminarSiExiste(nombreContenedor);

        Camera cam = Camera.main;
        GameObject jugador = GameObject.FindGameObjectWithTag("Player");
        if (cam != null && jugador != null)
        {
            CameraFollow cf = cam.GetComponent<CameraFollow>();
            Vector3 offset = cf != null ? cf.desplazamiento : new Vector3(0f, 3.0f, -10f);
            Vector3 posCam = jugador.transform.position + offset;
            if (cf != null && cf.usarLimites)
            {
                posCam.x = Mathf.Clamp(posCam.x, cf.limiteMinX, cf.limiteMaxX);
            }
            cam.transform.position = posCam;
        }

        float camX = cam != null ? cam.transform.position.x : 0f;
        float centroY = 4.2f;

        GameObject contenedor = new GameObject(nombreContenedor);
        contenedor.transform.position = Vector3.zero;

        // Colocadas inmediatamente detrás del borde posterior del Suelo (z = +4.0) y sin desplazamiento vertical
        // para fundirse en un único horizonte limpio sin doble capa al saltar.
        CrearCapaParallax(contenedor.transform, "Capa1_Lejana", s1, factor1, new Vector3(camX, centroY, 6.5f), 2.1f, -30, cam);
        CrearCapaParallax(contenedor.transform, "Capa2_Media", s2, factor2, new Vector3(camX, centroY, 5.5f), 1.95f, -20, cam);
        CrearCapaParallax(contenedor.transform, "Capa3_Cercana", s3, factor3, new Vector3(camX, centroY, 4.5f), 1.8f, -10, cam);

        return true;
    }

    private static Sprite ImportarSpriteFondo(string ruta)
    {
        TextureImporter imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp == null) return null;

        bool cambio = false;
        if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; cambio = true; }
        if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; cambio = true; }
        if (Mathf.Abs(imp.spritePixelsPerUnit - 120f) > 0.1f) { imp.spritePixelsPerUnit = 120f; cambio = true; }
        if (imp.wrapMode != TextureWrapMode.Repeat) { imp.wrapMode = TextureWrapMode.Repeat; cambio = true; }
        if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; cambio = true; }
        if (imp.maxTextureSize < 4096) { imp.maxTextureSize = 4096; cambio = true; }
        if (imp.textureCompression != TextureImporterCompression.CompressedHQ)
        {
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            cambio = true;
        }

        if (cambio) imp.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    private static void CrearCapaParallax(Transform padre, string nombre, Sprite sprite, float factor, Vector3 posicion, float escala, int sortingOrder, Camera cam)
    {
        GameObject capaObj = new GameObject(nombre);
        capaObj.transform.SetParent(padre, false);
        capaObj.transform.position = posicion;

        GameObject contentObj = new GameObject("content");
        contentObj.transform.SetParent(capaObj.transform, false);
        contentObj.transform.localPosition = Vector3.zero;
        contentObj.transform.localScale = Vector3.one * escala;

        SpriteRenderer sr = contentObj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;

        ParallaxLayer pl = capaObj.AddComponent<ParallaxLayer>();
        pl.factor = factor;
        pl.periodUnits = 32f * escala; // 3840 px / 120 ppu = 32 unidades base × escala
        pl.content = contentObj.transform;
        pl.targetCamera = cam;
        pl.vertical = false;
    }

    private static void ConfigurarSueloConAgujerosNivel2(float ancho, string rutaMaterial)
    {
        EliminarSiExiste("Suelo");
        EliminarSiExiste("SueloConAgujeros_Nivel2");
        EliminarSiExiste("ZonaMuerteCaida");

        GameObject contenedor = new GameObject("SueloConAgujeros_Nivel2");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterial);

        // 3 agujeros saltables de 4.5 unidades en la primera mitad del nivel;
        // toda el área del BossGolem (+2.5 hasta +80) queda 100% sólida sin agujeros.
        float[,] tramos = new float[,]
        {
            { -80f, -38f },   // Inicio jugador (-54)
            { -33.5f, -20f }, // Tramo intermedio 1 (hormiga en -27)
            { -15.5f, -2f },  // Tramo intermedio 2 (hormiga en -9)
            { 2.5f, 80f }     // Arena completa del BossGolem (+38) y Bandera (+55)
        };

        for (int i = 0; i < tramos.GetLength(0); i++)
        {
            float inicio = tramos[i, 0];
            float fin = tramos[i, 1];
            float largo = fin - inicio;
            float centroX = (inicio + fin) * 0.5f;

            GameObject tramo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tramo.name = "Suelo";
            tramo.tag = "Suelo";
            tramo.transform.SetParent(contenedor.transform, false);
            tramo.transform.position = new Vector3(centroX, -5f, -7f);
            tramo.transform.localScale = new Vector3(largo, 10f, 22f);

            if (mat != null)
            {
                Renderer r = tramo.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = mat;
            }
        }

        // Zona de muerte bajo los agujeros
        GameObject zonaMuerte = new GameObject("ZonaMuerteCaida");
        zonaMuerte.transform.position = new Vector3(0f, -7.5f, 0.5f);
        BoxCollider box = zonaMuerte.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(ancho + 60f, 4f, 20f);
        zonaMuerte.AddComponent<ZonaMuerteCaida>();
    }

    private static void ConfigurarEstalactitasNivel3()
    {
        EliminarSiExiste("Estalactitas_Nivel3");

        const string rutaMalla = "Assets/Materials/MallaEstalactita.asset";
        Mesh malla = AssetDatabase.LoadAssetAtPath<Mesh>(rutaMalla);
        if (malla == null)
        {
            malla = Estalactita.CrearMallaPuntiaguda(0.45f, 2.5f, 6);
            AssetDatabase.CreateAsset(malla, rutaMalla);
        }

        Material matCueva = ObtenerOCrearMaterialSueloCueva();
        GameObject contenedor = new GameObject("Estalactitas_Nivel3");

        // 7 estalactitas repartidas por la primera mitad de la cueva (lejos del BossPlanta en x = 38)
        float[] posicionesX = { -44f, -36f, -28f, -20f, -12f, -4f, 4f };
        for (int i = 0; i < posicionesX.Length; i++)
        {
            GameObject est = new GameObject("Estalactita_" + (i + 1));
            est.transform.SetParent(contenedor.transform, false);
            est.transform.position = new Vector3(posicionesX[i], 10.2f, 0.5f);

            MeshFilter mf = est.AddComponent<MeshFilter>();
            mf.sharedMesh = malla;

            MeshRenderer mr = est.AddComponent<MeshRenderer>();
            mr.sharedMaterial = matCueva;

            BoxCollider bc = est.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.center = new Vector3(0f, 1.25f, 0f);
            bc.size = new Vector3(0.75f, 2.4f, 1.2f);

            Estalactita script = est.AddComponent<Estalactita>();
            script.velocidadCaida = 6.2f;
            script.esperaInicialMin = 1.2f + (i % 3) * 0.6f;
            script.esperaInicialMax = 4.5f + (i % 3) * 0.8f;
            script.danio = 1;
        }
    }

    [MenuItem("Herramientas/Aplicar Correcciones Visuales y Timing (Niveles 1, 2 y 3)")]
    public static void AplicarCorreccionesVisualesYTiming()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        AssetDatabase.Refresh();

        // 1. Actualizar timing de ataques en Jugador.prefab y radio de impacto en InsectoVolador.prefab
        GameObject root = PrefabUtility.LoadPrefabContents(PREFAB_JUGADOR);
        if (root != null)
        {
            AtaqueJugador atq = root.GetComponent<AtaqueJugador>();
            if (atq != null)
            {
                atq.danioRapido = 1;
                atq.ventanaInicioRapido = 0.25f;
                atq.ventanaFinRapido = 0.85f;
                atq.radioHojaRapida = 0.8f;
                atq.danioCarga = 3;
                atq.cooldownCarga = 3.2f;
                atq.ventanaInicioCarga = 0.55f;
                atq.ventanaFinCarga = 0.90f;
                atq.radioHojaCarga = 1.15f;
            }
            PrefabUtility.SaveAsPrefabAsset(root, PREFAB_JUGADOR);
            PrefabUtility.UnloadPrefabContents(root);
        }

        GameObject volRoot = PrefabUtility.LoadPrefabContents(PREFAB_VOLADOR);
        if (volRoot != null)
        {
            SphereCollider sc = volRoot.GetComponent<SphereCollider>();
            if (sc != null)
            {
                sc.radius = 0.7f;
                sc.center = Vector3.zero;
            }
            PrefabUtility.SaveAsPrefabAsset(volRoot, PREFAB_VOLADOR);
            PrefabUtility.UnloadPrefabContents(volRoot);
        }

        // 2. Nivel 1 ampliado (150u): sin murciélagos, 5 hormigas, nueva bandera low-poly y parallax
        Scene s1 = EditorSceneManager.OpenScene(RUTA_N1, OpenSceneMode.Single);
        ConfigurarSuelo(150f, MAT_PRADERA);
        ConfigurarLimitesMapa(150f);
        GameObject jugN1 = GameObject.FindGameObjectWithTag("Player");
        if (jugN1 != null) jugN1.transform.position = new Vector3(-69f, 0.05f, 0.5f);
        Camera camN1 = Camera.main;
        if (camN1 != null)
        {
            CameraFollow cf1 = camN1.GetComponent<CameraFollow>();
            if (cf1 != null)
            {
                cf1.limiteMinX = -65f;
                cf1.limiteMaxX = 65f;
            }
        }
        foreach (MovimientoInsecto v in Object.FindObjectsByType<MovimientoInsecto>(FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(v.gameObject);
        }
        foreach (EnemyCrawler c in Object.FindObjectsByType<EnemyCrawler>(FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(c.gameObject);
        }
        GameObject prefabHormiga = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_CRAWLER);
        if (prefabHormiga != null && jugN1 != null)
        {
            float[] posHormigasN1 = { -44f, -18f, 8f, 34f, 54f };
            foreach (float px in posHormigasN1)
            {
                InstanciarEnemigo(prefabHormiga, new Vector3(px, 1.35f, 0.5f), jugN1.transform);
            }
        }
        MontarFondoParallaxNivel1();
        AsegurarBandera(70f, "Nivel2", Object.FindFirstObjectByType<IrisTransicion>());
        EditorSceneManager.SaveScene(s1);

        // 3. Nivel 2: agujeros + parallax + nueva bandera low-poly
        Scene s2 = EditorSceneManager.OpenScene(RUTA_N2, OpenSceneMode.Single);
        ConfigurarSueloConAgujerosNivel2(120f, MAT_DESIERTO);
        MontarFondoParallaxNivel2();
        AsegurarBandera(55f, "Nivel3", Object.FindFirstObjectByType<IrisTransicion>());
        EnemyCrawler[] hormigasN2 = Object.FindObjectsByType<EnemyCrawler>(FindObjectsSortMode.None);
        float[] posSeguras = { -27f, -9f };
        for (int i = 0; i < hormigasN2.Length && i < posSeguras.Length; i++)
        {
            hormigasN2[i].transform.position = new Vector3(posSeguras[i], 1.35f, 0.5f);
        }
        EditorSceneManager.SaveScene(s2);

        // 4. Nivel 3: suelo oscuro + parallax + estalactitas + nueva bandera low-poly
        Scene s3 = EditorSceneManager.OpenScene(RUTA_N3, OpenSceneMode.Single);
        ConfigurarSuelo(120f, MAT_SABANA);
        MontarFondoParallaxNivel3();
        ConfigurarEstalactitasNivel3();
        AsegurarBandera(55f, "MenuPrincipal", Object.FindFirstObjectByType<IrisTransicion>());
        EditorSceneManager.SaveScene(s3);

        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog(
            "Correcciones y Mecánicas aplicadas",
            "Todo actualizado:\n- Timing de ataque sincronizado (80% rápido / 85% cargado)\n- Nueva bandera low-poly de checkpoint en los 3 niveles\n- Nivel 1 ampliado (150u), sin murciélagos y con 5 hormigas\n- Hitbox ligeramente más cómoda para golpear murciélagos",
            "¡Genial!"
        );
    }

    private static void ConfigurarBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(RUTA_MENU, true),
            new EditorBuildSettingsScene(RUTA_N1, true),
            new EditorBuildSettingsScene(RUTA_N2, true),
            new EditorBuildSettingsScene(RUTA_N3, true)
        };
    }
}
#endif
