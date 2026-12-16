---
type: architecture
project: G3MM4
status: maintained
summary: Control del personaje — click/tap a mover con dos modos de motor 2D (horizontal platformer o free-2D) más helpers de input cross-backend.
---

# Player

## Propósito

Sistema de control del avatar de G3MM4 en escena. Convierte clicks/taps sobre suelo (LayerMask `Ground`) en movimiento del `Rigidbody2D` del personaje, dispara el parámetro `IsMoving` del Animator y modula un `AudioSource` de pisadas. Diseñado para funcionar en móvil (touch) y en Editor (mouse) sin código duplicado.

## Contrato público

- **`ClickToMoveCharacterController`** — MonoBehaviour ancla, requiere `Rigidbody2D` + `Collider2D`. Serialized fields:
  ```csharp
  Camera _camera;
  LayerMask _groundMask;              // capa "Ground" por defecto
  bool _ignoreClicksOverUi;           // no muevo si el pointer está sobre UI
  MovementMode _movementMode;         // HorizontalPlatform | Free2D
  float _moveSpeed, _stoppingDistance;
  bool _flipSpriteToDirection;
  Animator _animator;
  string _isMovingParameter;          // "IsMoving"
  SpriteRenderer _spriteRenderer;
  AudioSource _footstepAudioSource;
  ```
  API:
  ```csharp
  bool HasTarget;
  Vector3 TargetPosition;
  void ClearTarget();
  bool TrySetTargetFromScreenPosition(Vector2 screenPos);
  ```

- **`ClickToMoveMotion.MovementMode`** — enum `HorizontalPlatform` (drives only X velocity — Y ceded to gravity/jumping) o `Free2D` (mueve el Rigidbody directamente hacia el target, sin gravedad efectiva).

- **`PointerInputReader`** (static) — cross-input-system:
  ```csharp
  bool TryGetPressedScreenPosition(out Vector2 pos);   // click/tap this frame
  bool TryGetPointerWithPress(out Vector2 pos, out bool wasPressed); // hover+press combinado
  bool IsPointerOverUi();                              // EventSystem check
  ```
  Branches internas gateadas por `ENABLE_INPUT_SYSTEM` (nuevo Input System) y `ENABLE_LEGACY_INPUT_MANAGER`.

## Arquitectura interna

```
ClickToMoveCharacterController (MonoBehaviour, 165 lines)
  ├── Update()
  │     ├── PointerInputReader.TryGetPressedScreenPosition
  │     └── TrySetTargetFromScreenPosition (raycast al Ground layer)
  ├── FixedUpdate()
  │     └── ClickToMoveMotion.Tick(ref hasTarget, targetPos, deltaTime)
  │           ├── MoveHorizontal — drive X velocity, ceded Y to gravity
  │           └── MoveFree      — MovePosition directo, sin gravedad
  └── Animator + footstep AudioSource driven off _isMoving

Helpers (Runtime/):
  ├── PointerInputReader (static, 134) — mouse/touch/legacy input + UI hit test
  └── ClickToMoveMotion (109) — motor 2D + sprite flip
```

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `ClickToMoveCharacterController` | ✅ | 165 líneas. Split reciente (era 329). |
| `ClickToMoveMotion` | ✅ | 109 líneas. Dos modos de motor cubren platformer y top-down. |
| `PointerInputReader` | ✅ | 134 líneas. Cross-backend. Reusable — la usa también [[cases]] `CaseGuardInterrogationTarget2D`. |
| Prefab `Assets/Gemma/Prefabs/Characters/G3MM4.prefab` | ✅ | Generado por `G3MM4PrefabCreator` (Editor tool). Incluye Animator con Idle/Walk/Dance, capsule collider, footstep AudioSource. |
| Comportamiento en `Free2D` mode | 🟡 | Implementado pero no probado en escena real — Case01 usa `HorizontalPlatform`. |
| Salto / caídas / jump-buffer | ⏳ | No implementado. Currently gravity-driven only. |
| Diálogo con `AudioSource` externo (voice-over) | ⏳ | No implementado. |

## Dependencias

- **Hacia arriba**: escenas 2D de investigación (`Case01Test`, `Case01Room404`).
- **Hacia abajo**: `UnityEngine.Physics2D`, `UnityEngine.InputSystem` (nuevo), `UnityEngine.Input` (legacy fallback), `EventSystem` de UI.
- **Terceros**: ninguno.

## Decisiones vivas

- **2026-07-12** — Dos modos de motor (`HorizontalPlatform` + `Free2D`) en la misma clase en vez de dos MonoBehaviours separados. Razón: el switch en el Inspector es más práctico para prototipar; la lógica compartida (target-set desde click, animator, footsteps) no cambia entre modos.
- **2026-07-12** — Extracción de `PointerInputReader` como static utility en `Player/Runtime/`. Alternativa: ubicarlo en `Shared/`. Descartada porque su primer consumidor es Player y las convenciones de nombre (Mouse/Touchscreen del Input System) también lo son.
- **2026-07-12** — Layer `Ground` como filtro. Assign en `Reset()` intenta `LayerMask.NameToLayer("Ground")` y hace warning si no existe. Alternativa: tag-based. Descartada por rendimiento (LayerMask filtra en el raycast, tag requiere comparación post-hit).

## Referencias

- Código: [`Assets/G3MM4/Gameplay/Player/Runtime/`](../../Assets/G3MM4/Gameplay/Player/Runtime/)
- Prefab: `Assets/Gemma/Prefabs/Characters/G3MM4.prefab`
- Editor tool: `Assets/G3MM4/Editor/Utilities/G3MM4PrefabCreator.cs` (+ `G3MM4AnimationClipFactory`, `G3MM4AnimatorControllerBuilder`)
- Consumers: [[cases]] `CaseGuardInterrogationTarget2D` reusa `PointerInputReader`.
- Reglas: [[AGENTS-unity-base]] §8 (no mezclar Input.legacy con nuevo Input System — respetado vía branches condicionales).
