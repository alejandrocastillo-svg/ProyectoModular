# Contexto del Proyecto — Insedious (ProyectoModular)

Documento de referencia para mantener continuidad entre sesiones de desarrollo.

## 1. Resumen del Juego
- **Motor:** Unity 6 (`6000.6.1f1`) con Universal Render Pipeline (URP) y Unity Input System.
- **Género / Perspectiva:** Juego de acción 3D con movimiento restringido a 2D (eje X horizontal y eje Y vertical; eje Z bloqueado en `0.5`).
- **Control de versiones:** Git / GitKraken (rama activa: `Milestone2`).

## 2. Estructura de Escenas y Progresión
Orden en `ProjectSettings/EditorBuildSettings.asset`:
1. **`MenuPrincipal`** (`Assets/Scenes/MenuPrincipal.unity`) — Menú inicial. `BotonIniciarJuego` carga `Nivel1` mediante `MenuPrincipalController`.
2. **`Nivel1` — La Pradera** (`Assets/Scenes/Nivel1.unity`)
   - Material suelo: `Pradera.mat`
   - Enemigos: `Enemigo_Basico_1` (terrestres) + `InsectoVolador` (voladores / murciélagos)
   - Meta: `Bandera` (`CambioNivel`) → transición `IrisTransicion` → `Nivel2`
3. **`Nivel2` — El Desierto** (`Assets/Scenes/Nivel2.unity`)
   - Material suelo: `Desierto.mat`
   - Enemigos: Solo terrestres (`Enemigo_Basico_1`)
   - Boss: **`BossGolem`** (`BossGolemAI`) — 3 ataques (Doble Machetazo, Salto Aplastante, Carga Giratoria) + invocación de enemigos terrestres al 75%, 50%, 25% y 10% de vida.
   - Meta: `Bandera` → transición `IrisTransicion` → `Nivel3`
4. **`Nivel3` — La Sabana** (`Assets/Scenes/Nivel3.unity`)
   - Material suelo: `VegetacionMuerta.mat`
   - Enemigos: Solo voladores (`InsectoVolador`)
   - Boss: **`BossPlanta`** (`BossPlantaAI`, Planta Carnívora) — 3 ataques:
     1. **Mordisco Rápido:** embestida corta y rápida hacia el jugador.
     2. **Escupitajo Ácido:** ráfaga de 3 proyectiles (`ProyectilPlanta`) en arco.
     3. **Azote de Raíces:** barrido ancho a ras de suelo (esquivable con doble salto).
     - Invoca enemigos voladores al 75%, 50% y 25% de vida.
   - Meta: `Bandera` → transición `IrisTransicion` → `MenuPrincipal`

## 3. Organización de Carpetas y Scripts (`Assets/Scripts/`)
```text
Assets/
├── Animaciones/        # JugadorAnimator.controller y clips de ataque
├── Editor/
│   └── ConfigurarNivelesBase.cs   # Menú: Herramientas > Configurar Escenas y Prefabs Base
├── Materials/          # Pradera, Desierto, VegetacionMuerta, IrisMaterial, PlantaCarnivora
├── Modelos 3D/         # blublu_personaje (.fbx/.blend)
├── Prefabs/            # Jugador, Enemigo_Basico_1, InsectoVolador
├── Scenes/             # MenuPrincipal, Nivel1, Nivel2, Nivel3
├── Scripts/
│   ├── Jugador/
│   │   ├── MovimientoJugador.cs   # Movimiento físico en X + rotación visual izquierda/derecha
│   │   ├── SaltoJugador.cs        # Doble salto con altura consistente (reset de velocidad Y)
│   │   ├── AtaqueJugador.cs       # Ataque rápido y cargado (daño temporizado con retardoDanioCarga)
│   │   ├── AnimacionPersonaje.cs  # Envoltorio seguro de triggers del Animator
│   │   └── ColisionJugador.cs     # Vida básica del jugador + invulnerabilidad temporal
│   ├── Enemigos/
│   │   ├── IDaniable.cs           # Interfaz común para recibir daño (enemigos y bosses)
│   │   ├── VidaEnemigo.cs         # Vida y destrucción de enemigos básicos
│   │   ├── EnemyCrawler.cs        # Enemigo terrestre (persigue al jugador automáticamente)
│   │   └── MovimientoInsecto.cs   # Enemigo volador (patrulla y persecución aérea)
│   ├── Bosses/
│   │   ├── BossGolemAI.cs         # IA del Golem (3 ataques + invocaciones + muerte)
│   │   ├── BossPlantaAI.cs        # IA de la Planta Carnívora (3 ataques + invocaciones + muerte)
│   │   └── ProyectilPlanta.cs     # Proyectil ácido de la Planta Carnívora
│   └── Sistema/
│       ├── ConfiguracionCapas.cs  # Colisiones entre capas al iniciar el juego
│       ├── CameraFollow.cs        # Seguimiento con límites opcionales en X
│       ├── CambioNivel.cs         # Trigger de bandera hacia la siguiente escena
│       ├── IrisTransicion.cs      # Apertura y cierre de iris entre escenas
│       └── MenuPrincipalController.cs # Navegación desde MenuPrincipal
├── Sounds/             # SFX de combate, movimiento, interfaz y Golem
└── Texturas/           # Texturas de suelo
```

## 4. Controles del Jugador
- **Moverse:** `A` / `D` o Flechas Izquierda / Derecha (el modelo 3D rota automáticamente).
- **Saltar / Doble salto:** `Espacio` (máximo 2 saltos, misma altura siempre).
- **Ataque rápido:** `Backspace` (trigger `AtaqueRapido`).
- **Ataque cargado:** Pulsar `Enter` 3 veces seguidas dentro de `0.5s` (trigger `AtaqueCarga`, cooldown `3s`, daño aplicado tras `retardoDanioCarga = 0.45s`).

## 5. Tags y Capas (Layers)
Definidos en `ProjectSettings/TagManager.asset` y aplicados en `ConfiguracionCapas.cs`:
- **Tags:** `Player`, `Enemigo`, `Suelo`
- **Layers:**
  - `6: Jugador`
  - `7: Boss` — **Ignora colisión física con `Jugador`** para poder atravesar a ambos bosses y atacarlos por izquierda o derecha.
  - `8: Enemigo` — **Colisiona físicamente con `Jugador`** (bloquean el paso).
  - `9: Proyectil` — Solo impacta con `Jugador` y `Suelo`.

## 6. Herramienta de Configuración Rápida en Unity
En el menú superior de Unity:
**`Herramientas > Configurar Escenas y Prefabs Base`**

Este comando deja automáticamente listos:
- Prefabs de enemigos con `VidaEnemigo`, capa `Enemigo` y eje Z bloqueado.
- Suelos sólidos (Cubo en `y = -5`, altura `10`, superficie en `y = 0`) sin vacío inferior.
- Paredes invisibles `LimiteIzquierdo` y `LimiteDerecho` para evitar caer al vacío.
- `Transicion` / `Iris` y `Bandera` en los 3 niveles.
- Enemigos y bosses correspondientes a cada nivel (`BossGolem` en `Nivel2`, `BossPlanta` en `Nivel3`).
- `MenuPrincipalController` en `MenuPrincipal`.

## 7. Buenas Prácticas con GitKraken
- `UserSettings/` y `.DS_Store` ya están añadidos a `.gitignore` para evitar conflictos repetitivos de layouts del editor.
- Antes de hacer commit en GitKraken, guardar todas las escenas en Unity (`Ctrl + S`).

## 8. Próximos Pasos Sugeridos
1. Ajustar en el Inspector el parámetro `retardoDanioCarga` de `AtaqueJugador` mientras pruebas la animación en Play Mode.
2. Añadir HUD básico (barra de vida del jugador y barra de vida del boss).
3. Integrar efectos de sonido ya existentes en `Assets/Sounds/` (pasos, espada, ataque cargado, Golem, menú).
4. Añadir fondos visuales, iluminación y modelos/animaciones finales para `BossGolem`, `BossPlanta` y enemigos.
5. Conectar los botones restantes del menú (`BotonInstrucciones`, `BotonAjustes`, `BotonHistoria`).
