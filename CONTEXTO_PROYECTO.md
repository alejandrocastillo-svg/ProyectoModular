# Contexto del Proyecto — Insedious (ProyectoModular)

Documento de referencia para mantener continuidad entre sesiones de desarrollo.

## 1. Resumen del Juego
- **Motor:** Unity 6 (`6000.6.1f1`) con Universal Render Pipeline (URP) y Unity Input System.
- **Género / Perspectiva:** Juego de acción y plataformas 2.5D (gráficos 3D con movimiento restringido al plano 2D: eje X horizontal y eje Y vertical; eje Z bloqueado en `0.5`).
- **Control de versiones:** Git / GitKraken (rama activa: `Milestone3`).

## 2. Estructura de Escenas y Progresión
Orden en `ProjectSettings/EditorBuildSettings.asset`:
1. **`MenuPrincipal`** (`Assets/Scenes/MenuPrincipal.unity`) — Menú inicial con `MenuPrincipalController` y textos nativos `UI.Text`. Al entrar o pulsar `BotonIniciarJuego`, reinicia el progreso de huevos (`GestorHuevosMejora.Instancia?.ReiniciarProgreso()`) y carga `Nivel1`.
2. **`Nivel1` — La Pradera / Jardín** (`Assets/Scenes/Nivel1.unity`, extensión `150` unidades)
   - Suelo: `Pradera.mat` + Fondo parallax de 3 capas (`Assets/Texturas/Fondos/Nivel1_Pradera/`).
   - Enemigos: Solo terrestres (`Enemigo_Basico_1` / Hormigas, 5 repartidas, sin murciélagos).
   - Coleccionables: Cajas rompibles (`CajaRompibleHuevo`) que dropean `HuevoDinosaurio` (+1 daño persistente por huevo, hasta 3).
   - Meta: Bandera low-poly de checkpoint (`CambioNivel`) → `IrisTransicion` → `Nivel2`.
3. **`Nivel2` — El Desierto / Praderas** (`Assets/Scenes/Nivel2.unity`, extensión `120` unidades)
   - Suelo: `Desierto.mat` con **3 agujeros saltables** en la primera mitad (`ZonaMuerteCaida` debajo) + arena del Boss 100% sólida + Fondo parallax de 3 capas (`Assets/Texturas/Fondos/Nivel2_Desierto/`).
   - Enemigos: Hormigas terrestres (patrullan y detectan bordes con Raycast para nunca caer en los agujeros).
   - Boss: **`BossGolem`** (`BossGolemAI`, modelo 3D `oru_golem_jefe.fbx`) — 3 ataques (Doble Machetazo, Salto Aplastante, Carga Giratoria) con empuje al jugador, patrulla anti-agujeros e invocación de hormigas al 75%, 50%, 25% y 10% de vida.
   - Meta: Bandera low-poly bloqueada (roja) hasta derrotar al Golem → verde → `Nivel3`.
4. **`Nivel3` — La Cueva / Galerías Profundas** (`Assets/Scenes/Nivel3.unity`, extensión `120` unidades)
   - Suelo: `CuevaSuelo.mat` (roca oscura azul pizarra) + Fondo parallax de 3 capas (`Assets/Texturas/Fondos/Nivel3_Sabana/`).
   - Peligros ambientales: **7 estalactitas puntiagudas** (`Estalactita`) en el techo de la primera mitad (fuera del área del Boss) que caen lentamente de forma aleatoria (`1` daño).
   - Enemigos: Solo voladores (`InsectoVolador` / Murciélagos `oru_murcielago_cristal.fbx`) con IA de placaje → retroceso → espera, separación entre ellos y turno de ataque individual.
   - Boss: **`BossPlanta`** (`BossPlantaAI`, modelo 3D `planta_carnivora.fbx`) — 3 ataques (Mordisco Rápido, Escupitajo Ácido con `ProyectilPlanta`, Azote de Raíces) + invocación de murciélagos al 75%, 50% y 25% de vida.
   - Meta: Bandera low-poly bloqueada (roja) hasta derrotar a la Planta → verde → `MenuPrincipal`.

## 3. Mecánica de Huevos de Dinosaurio y Mejora de Daño
Sistema persistente entre escenas gestionado desde `Assets/Scripts/Sistema/`:
- **`GestorHuevosMejora.cs`:** Singleton persistente (`DontDestroyOnLoad`) con `SceneManager.sceneLoaded`.
  - Mantiene `HuevosRecogidos` (por defecto `maxHuevos = 3`) y un `HashSet<string>` (`idsRecogidos`) anti-farmeo para evitar que cajas ya recogidas en `Nivel2`/`Nivel3` reaparezcan al morir y recargar escena.
  - Dibuja el HUD de huevos en la **esquina superior derecha** (extremo opuesto a `BarraVidaHUD`, con ancho dinámico si `maxHuevos > 3`) y lo oculta automáticamente en `MenuPrincipal`.
  - Aplica automáticamente **`+1` de daño por cada huevo** tanto a `AtaqueJugador.danioRapido` (base `1`) como a `AtaqueJugador.danioCarga` (base `3`) al recoger un huevo y al cargar cada escena.
  - **Reglas de persistencia y reinicio:**
    - `Nivel1` → `Nivel2` → `Nivel3`: conserva todos los huevos y reaplica `+BonusDanio`.
    - Muerte en `Nivel2` o `Nivel3` (`ColisionJugador` / `ZonaMuerteCaida`): conserva los huevos obtenidos hasta ese punto y evita re-farmear cajas ya abiertas.
    - Volver a `MenuPrincipal`, pulsar **Iniciar Juego** (`MenuPrincipalController`), o reiniciar `Nivel1`: reinicia `HuevosRecogidos = 0` y limpia `idsRecogidos`.
    - Pruebas directas de `Nivel2` o `Nivel3` en el Editor: `ColisionJugador.Start()` llama a `GestorHuevosMejora.AsegurarInstancia()` para que el HUD y el gestor existan siempre desde el primer frame.
- **`CajaRompibleHuevo.cs`:** Caja rompible con la espada (`IDaniable`) con luz azul pista; al destruirse genera fragmentos y suelta un `HuevoDinosaurio` con su `idUnico`.
- **`HuevoDinosaurio.cs`:** Huevo ovoide con aura y luz puntual azul suave; al tocarlo llama a `GestorHuevosMejora.AsegurarInstancia().RecogerHuevo(idUnico)`.

## 4. Organización de Carpetas y Scripts (`Assets/Scripts/`)
```text
Assets/
├── Animaciones/        # JugadorAnimator.controller, Running, Standing Melee Attack 360 High, Combo Ver. 3
├── Editor/
│   └── ConfigurarNivelesBase.cs   # Menú Herramientas > Configurar / Aplicar Modelos / Fondos / Correcciones
├── Materials/          # Pradera, Desierto, CuevaSuelo, IrisMaterial, MallaEstalactita, MallaBandera, etc.
├── Modelos 3D/         # blublu_personaje, Armas/blublu_espada.fbx, BossGolem/, BossPlanta/, Enemigos/
├── Prefabs/            # Jugador, Enemigo_Basico_1, InsectoVolador
├── Scenes/             # MenuPrincipal, Nivel1, Nivel2, Nivel3
├── Scripts/
│   ├── Jugador/
│   │   ├── MovimientoJugador.cs   # Movimiento físico en X, rotación visual, parámetro Corriendo y knockback
│   │   ├── SaltoJugador.cs        # Doble salto consistente + EstaEnSuelo
│   │   ├── AtaqueJugador.cs       # Combate basado en la punta real de blublu_espada (OverlapCapsule)
│   │   ├── AnimacionPersonaje.cs  # Envoltorio seguro de triggers del Animator
│   │   └── ColisionJugador.cs     # Vida de 5 marcas, curación, invulnerabilidad, parpadeo y enlace HUDs
│   ├── Enemigos/
│   │   ├── IDaniable.cs           # Interfaz común para recibir daño (enemigos, bosses y cajas)
│   │   ├── VidaEnemigo.cs         # Vida, parpadeo 1 golpe y drop 1/2 de OrbeCuracion
│   │   ├── EnemyCrawler.cs        # Hormiga: patrulla, persecución, retroceso y detección de agujeros
│   │   └── MovimientoInsecto.cs   # Murciélago: acecho, separación, placaje por turnos y retroceso
│   ├── Bosses/
│   │   ├── BossGolemAI.cs         # IA del Golem (3 ataques, empuje, patrulla anti-agujeros, parpadeo)
│   │   ├── BossPlantaAI.cs        # IA de la Planta Carnívora (3 ataques, rotación, parpadeo)
│   │   └── ProyectilPlanta.cs     # Proyectil ácido de la Planta Carnívora
│   └── Sistema/
│       ├── BarraVidaHUD.cs        # HUD de 5 marcas de vida (esquina superior izquierda)
│       ├── GestorHuevosMejora.cs  # Progresión persistente de huevos (+1 daño/huevo) y HUD superior derecho
│       ├── CajaRompibleHuevo.cs   # Caja rompible con espada que suelta HuevoDinosaurio
│       ├── HuevoDinosaurio.cs     # Coleccionable de mejora de daño con luz azul suave
│       ├── OrbeCuracion.cs        # Esfera roja dropeada cada 2 enemigos básicos (+1 vida)
│       ├── Estalactita.cs         # Peligro de techo en Nivel 3 (caída lenta aleatoria, -1 vida)
│       ├── ZonaMuerteCaida.cs     # Trigger de muerte en los agujeros de Nivel 2
│       ├── ParallaxLayer.cs       # Fondo parallax horizontal sin costura en 3 capas
│       ├── ConfiguracionCapas.cs  # Colisiones entre capas al iniciar el juego
│       ├── CameraFollow.cs        # Seguimiento con límites en X
│       ├── CambioNivel.cs         # Bandera low-poly de checkpoint (bloqueada si hay Boss vivo)
│       ├── IrisTransicion.cs      # Apertura y cierre de iris entre escenas
│       └── MenuPrincipalController.cs # Navegación y reinicio de progreso desde MenuPrincipal
├── Sounds/             # SFX de combate, movimiento, interfaz y Golem
└── Texturas/           # Texturas de suelo y Fondos/ (Nivel1_Pradera, Nivel2_Desierto, Nivel3_Sabana)
```

## 5. Controles y Combate del Jugador
- **Moverse:** `A` / `D` o Flechas Izquierda / Derecha (rotación visual automática + animación `Running`).
- **Saltar / Doble salto:** `Espacio` (máximo 2 saltos, misma altura siempre).
- **Ataque rápido:** `Backspace` (solo en el suelo, `1 PS` base + bonus de huevos, daño con la punta real de la espada).
- **Ataque cargado:** Pulsar `Enter` 3 veces seguidas dentro de `0.5s` (solo en el suelo, `3 PS` base + bonus de huevos en el barrido 360°, cooldown `3.2s`).
- **Vida:** 5 marcas (`BarraVidaHUD`, esquina superior izquierda). Enemigos básicos y ataques normales de boss quitan `1`; ataques fuertes de boss quitan `2`. Cada 2 enemigos básicos derrotados sueltan un `OrbeCuracion` (`+1` vida).

## 6. Tags y Capas (Layers)
Definidos en `ProjectSettings/TagManager.asset` y aplicados en `ConfiguracionCapas.cs`:
- **Tags:** `Player`, `Enemigo`, `Suelo`
- **Layers:**
  - `6: Jugador`
  - `7: Boss` — **Ignora colisión física con `Jugador`** para poder atravesar a ambos bosses y atacarlos por izquierda o derecha.
  - `8: Enemigo` — **Colisiona físicamente con `Jugador`** (bloquean el paso).
  - `9: Proyectil` — Solo impacta con `Jugador` y `Suelo`.

## 7. Buenas Prácticas con GitKraken
- `UserSettings/` y `.DS_Store` están en `.gitignore` para evitar conflictos de layouts del editor.
- Antes de hacer commit en GitKraken, guardar todas las escenas en Unity (`Ctrl + S`).
- Convención de ramas: crear rama `T<num>` desde `Milestone3`, hacer commit, merge `--no-ff` en `Milestone3` y `Push`.
