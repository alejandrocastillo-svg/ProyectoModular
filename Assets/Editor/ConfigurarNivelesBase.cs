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
    private const string CTRL_ANIM_JUGADOR = "Assets/Animaciones/JugadorAnimator.controller";

    private const string MAT_PRADERA = "Assets/Materials/Pradera.mat";
    private const string MAT_DESIERTO = "Assets/Materials/Desierto.mat";
    private const string MAT_SABANA = "Assets/Materials/VegetacionMuerta.mat";
    private const string MAT_IRIS = "Assets/Materials/IrisMaterial.mat";

    [MenuItem("Herramientas/Configurar Escenas y Prefabs Base")]
    public static void EjecutarConfiguracionCompleta()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        ConfigurarRigYPrefabJugador();
        ConfigurarPrefabsEnemigos();
        ConfigurarMenuPrincipal();
        ConfigurarNivel(RUTA_N1, "Nivel2", MAT_PRADERA, 100f, NivelTipo.Pradera);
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
        // 1. Asegurar que blublu_personaje.fbx use Rig Humanoid copiando el Avatar de las animaciones Mixamo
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

        ModelImporter importer = AssetImporter.GetAtPath(FBX_JUGADOR) as ModelImporter;
        if (importer != null)
        {
            bool cambio = false;
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                cambio = true;
            }
            if (avatarHumanoid != null && (importer.avatarSetup != ModelImporterAvatarSetup.CopyFromOther || importer.sourceAvatar != avatarHumanoid))
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = avatarHumanoid;
                cambio = true;
            }
            if (cambio)
            {
                importer.SaveAndReimport();
            }
        }

        // 2. Asegurar Animator, Controller, Avatar y Vida (5 marcas) en Jugador.prefab
        GameObject root = PrefabUtility.LoadPrefabContents(PREFAB_JUGADOR);
        if (root == null) return;

        root.layer = ConfiguracionCapas.LAYER_JUGADOR;

        ColisionJugador cj = root.GetComponent<ColisionJugador>();
        if (cj != null) cj.vidaMaxima = 5;

        Animator anim = root.GetComponentInChildren<Animator>(true);
        RuntimeAnimatorController ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CTRL_ANIM_JUGADOR);
        if (anim != null)
        {
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;
            if (avatarHumanoid != null) anim.avatar = avatarHumanoid;
            anim.applyRootMotion = false;
        }

        PrefabUtility.SaveAsPrefabAsset(root, PREFAB_JUGADOR);
        PrefabUtility.UnloadPrefabContents(root);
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

        // 2. Suelo sólido sin vacío inferior (superficie superior exacta en y = 0, profundidad 40)
        ConfigurarSuelo(anchoSuelo, rutaMaterial);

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
            if (Object.FindObjectsByType<EnemyCrawler>(FindObjectsSortMode.None).Length == 0 && prefabCrawler != null)
            {
                InstanciarEnemigo(prefabCrawler, new Vector3(-10f, 1.35f, 0.5f), jugador.transform);
                InstanciarEnemigo(prefabCrawler, new Vector3(15f, 1.35f, 0.5f), jugador.transform);
            }
            if (Object.FindObjectsByType<MovimientoInsecto>(FindObjectsSortMode.None).Length == 0 && prefabVolador != null)
            {
                InstanciarEnemigo(prefabVolador, new Vector3(0f, 5.5f, 0.5f), jugador.transform);
                InstanciarEnemigo(prefabVolador, new Vector3(25f, 5.5f, 0.5f), jugador.transform);
            }
        }
        else if (tipo == NivelTipo.Desierto)
        {
            foreach (MovimientoInsecto v in Object.FindObjectsByType<MovimientoInsecto>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(v.gameObject);
            }

            if (Object.FindObjectsByType<EnemyCrawler>(FindObjectsSortMode.None).Length == 0 && prefabCrawler != null)
            {
                InstanciarEnemigo(prefabCrawler, new Vector3(-20f, 1.35f, 0.5f), jugador.transform);
                InstanciarEnemigo(prefabCrawler, new Vector3(0f, 1.35f, 0.5f), jugador.transform);
            }

            BossGolemAI golem = Object.FindFirstObjectByType<BossGolemAI>();
            if (golem == null)
            {
                GameObject golemObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                golemObj.name = "BossGolem";
                golemObj.transform.localScale = new Vector3(3f, 5f, 3f);
                golemObj.AddComponent<Rigidbody>();
                golem = golemObj.AddComponent<BossGolemAI>();
            }
            golem.gameObject.layer = ConfiguracionCapas.LAYER_BOSS;
            golem.transform.position = new Vector3(anchoSuelo * 0.5f - 22f, 2.6f, 0.5f);
            golem.jugador = jugador.transform;
            golem.prefabEnemigo = prefabCrawler;
        }
        else if (tipo == NivelTipo.Sabana)
        {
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

        // Cubo de altura 10 en y = -5 (superficie en y = 0) y profundidad Z = 40 (de z=-20 a z=+20)
        // para cubrir por completo todo el plano inferior de la cámara sin mostrar vacío.
        GameObject suelo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        suelo.name = "Suelo";
        suelo.tag = "Suelo";
        suelo.transform.position = new Vector3(0f, -5f, 0f);
        suelo.transform.localScale = new Vector3(ancho, 10f, 40f);

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterial);
        if (mat != null)
        {
            Renderer r = suelo.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }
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
        GameObject bandera = GameObject.Find("Bandera");
        if (bandera == null)
        {
            bandera = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bandera.name = "Bandera";
            bandera.transform.localScale = new Vector3(0.4f, 4f, 0.4f);
            BoxCollider bc = bandera.GetComponent<BoxCollider>();
            if (bc != null) bc.isTrigger = true;
        }

        bandera.transform.position = new Vector3(posX, 2f, 0.5f);

        CambioNivel cn = bandera.GetComponent<CambioNivel>();
        if (cn == null) cn = bandera.AddComponent<CambioNivel>();
        cn.nombreEscena = siguienteEscena;
        cn.iris = iris;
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
