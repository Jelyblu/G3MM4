---
type: architecture
project: G3MM4
status: maintained
summary: Control del personaje — click/tap a mover con dos modos de motor 2D (horizontal platformer o free-2D) más helpers de input cross-backend.
---

# Player

## Propósito

Sistema de control del avatar de G3MM4 en escena. Convierte clicks/taps sobre suelo (capa de física `Ground`, la 9, máscara 256) en movimiento del `RigidBody2D` del personaje, activa `IsMoving` en su `CharacterAnimator` y modula un `AudioStreamPlayer` de pisadas. Diseñado para funcionar en móvil (touch, por emulación de ratón) y en PC (ratón) sin código duplicado.

## Contrato público

- **`ClickToMoveCharacterController`** ([`godot/Game/Player/ClickToMoveCharacterController.cs`](../../godot/Game/Player/ClickToMoveCharacterController.cs)) — extiende `RigidBody2D`; el movimiento se aplica en `_IntegrateForces`. Exports:
  ```csharp
  uint GroundMask;                    // capas de física, por defecto la 9 (Ground)
  bool IgnoreClicksOverUi;            // no mueve si el clic lo tomó un Control
  MovementMode MovementMode;          // HorizontalPlatform | Free2D
  float MoveSpeed, StoppingDistance;  // px/s y px (G3MM4: 196 px/s)
  bool FlipSpriteToDirection, DrawDebugTarget;
  CharacterAnimator Animator;         // si está vacío, el primero que encuentre debajo
  AnimatedSprite2D Sprite;            // ídem
  AudioStreamPlayer FootstepAudio;    // ídem, el primer hijo
  ```
  API:
  ```csharp
  bool HasTarget;
  Vector2 TargetPosition;
  void ClearTarget();
  bool TrySetTargetFromScreenPosition(Vector2 screenPos);
  ```

- **`ClickToMoveMotion`** (Core, [`godot/Core/Player/ClickToMoveMotion.cs`](../../godot/Core/Player/ClickToMoveMotion.cs)) — motor sin Godot: devuelve un `MotionStep` que el nodo aplica. `MovementMode`: `HorizontalPlatform` (solo velocidad X; la Y la lleva la gravedad) o `Free2D` (una velocidad que cubre el paso hacia el destino). Con tests en `godot/Tests/Player/`.

- **`PointerInputReader`** (static, [`godot/Game/Player/PointerInputReader.cs`](../../godot/Game/Player/PointerInputReader.cs)) — lectura por eventos sobre la acción `pointer_press` del InputMap:
  ```csharp
  bool TryGetPressedScreenPosition(InputEvent e, out Vector2 pos);              // clic/tap
  bool TryGetPointerWithPress(InputEvent e, out Vector2 pos, out bool pressed); // hover + clic
  Vector2 GetPointerPosition(Viewport vp);                                      // hover por frame
  bool IsPointerOverUi(Viewport vp);
  Vector2 ScreenToWorld(Viewport vp, Vector2 screenPos);
  ```
  Quien la usa le pasa el `InputEvent` desde `_UnhandledInput` (o `_Input` si debe ver clics sobre UI).

- **`CharacterAnimator`** + **`CharacterAnimatorStateMachine`** (Core) — la máquina de estados de la animación: estados Idle/Walk/Dance sobre un `AnimatedSprite2D` con los `SpriteFrames` de `godot/Art/Characters/G3MM4/Animations/G3MM4.tres`.
- **`SpriteReflection`** — el reflejo en el suelo: copia la textura y el volteo del fotograma actual (prioridad de proceso 100, para correr después de que el personaje se mueva y anime).

## Arquitectura interna

```
ClickToMoveCharacterController (RigidBody2D, 181 lines)
  ├── _UnhandledInput(e)
  │     ├── PointerInputReader.TryGetPressedScreenPosition(e)
  │     └── TrySetTargetFromScreenPosition (consulta de punto sobre GroundMask)
  ├── _IntegrateForces(state)
  │     └── ClickToMoveMotion.Tick(...) → MotionStep (velocidad, volteo, IsMoving)
  └── CharacterAnimator.IsMoving + pisadas (AudioStreamPlayer)

Escena: godot/Scenes/Characters/G3MM4.tscn
  G3MM4 (RigidBody2D, PhysicsMaterial sin rozamiento)
    ├── CollisionShape2D (cápsula con la escala horneada)
    ├── Rig (escala 2.397: los cuerpos físicos no se escalan)
    │     ├── GemmaShadow (Sprite2D + SpriteReflection)
    │     └── Visual (AnimatedSprite2D)
    ├── Animator (CharacterAnimator)
    └── Footsteps (AudioStreamPlayer)
```

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `ClickToMoveCharacterController` | ✅ | 181 líneas. |
| `ClickToMoveMotion` | ✅ | Core, 109 líneas, con tests. Dos modos de motor cubren platformer y top-down. |
| `PointerInputReader` | ✅ | 64 líneas, por eventos. La usan también [[cases]] `CaseInterestInput2D` y `CaseGuardInterrogationTarget2D`. |
| Escena `godot/Scenes/Characters/G3MM4.tscn` | ✅ | `CharacterAnimator` con Idle/Walk/Dance, cápsula, pisadas, reflejo. Prueba visual: `Scenes/Test/PlayerTest.tscn` (clic en el suelo para moverla, botón BAILAR). |
| Comportamiento en `Free2D` mode | 🟡 | Implementado pero no probado en escena real — Case01 usa `HorizontalPlatform`. |
| Salto / caídas / jump-buffer | ⏳ | No implementado. Currently gravity-driven only. |
| Diálogo con `AudioSource` externo (voice-over) | ⏳ | No implementado. |

## Dependencias

- **Hacia arriba**: escenas 2D de investigación (`Case01Test.tscn`, `Case01Room404.tscn`), `PlayerTest.tscn`.
- **Hacia abajo**: física 2D de Godot (consulta de punto), el InputMap (`pointer_press`).
- **Terceros**: ninguno.

## Detalles de comportamiento

- `RigidBody2D` movido con velocidades en `_IntegrateForces`; en `Free2D` la velocidad cubre el paso para que el solver la barra. La interpolación de física está activa en todo el proyecto (`physics/common/physics_interpolation`).
- Escala del mundo: distancias en px, Y hacia abajo. La escala del personaje (2,397) vive en un hijo `Rig` porque los cuerpos físicos no se escalan; la cápsula lleva la escala horneada (ver [[CONTRIBUTING]], «Convenciones del motor»).
- Capa `Ground`: la 9 de Godot (máscara 256).
- El destino del clic se busca con una consulta de punto bajo la transformación del canvas, sin rayo.
- Input: solo la acción `pointer_press` por eventos. Sobre UI cuenta solo un `Control` con `mouse_filter = Stop`.
- `CharacterAnimator.IsMoving` sobre `CharacterAnimatorStateMachine`. Las velocidades de cada animación van horneadas en los fps de los `SpriteFrames` (Walk 30 fps, desfase de ciclo 0,26 en metadatos).
- El objetivo de depuración se dibuja con *Depurar > Formas de colisión visibles*.

## Decisiones vivas

- **2026-07-12** — Dos modos de motor (`HorizontalPlatform` + `Free2D`) en la misma clase en vez de dos nodos separados. Razón: el switch en el Inspector es más práctico para prototipar; la lógica compartida (target-set desde click, animator, footsteps) no cambia entre modos.
- **2026-07-12** — Extracción de `PointerInputReader` como static utility en `Player/Runtime/`. Alternativa: ubicarlo en `Shared/`. Descartada porque su primer consumidor es Player y las convenciones de nombre (Mouse/Touchscreen del Input System) también lo son.
- **2026-07-12** — Capa de física `Ground` como filtro (`GroundMask` = 256 por defecto). Alternativa: filtrar por grupo tras la consulta. Descartada por rendimiento: la máscara filtra dentro de la consulta de física.

## Referencias

- Código: [`godot/Game/Player/`](../../godot/Game/Player/), [`godot/Core/Player/`](../../godot/Core/Player/)
- Escena: `godot/Scenes/Characters/G3MM4.tscn`; animaciones en `godot/Art/Characters/G3MM4/Animations/G3MM4.tres` (el caminar y el reposo los reescribe `Tools/WanAnimate` al instalar una hoja)
- Consumers: [[cases]] `CaseGuardInterrogationTarget2D` reusa `PointerInputReader`.
- Reglas: [[AGENTS-godot-base]] §8 (input solo por acciones del InputMap; escala y capas de física).
