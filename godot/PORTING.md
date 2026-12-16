# Porting G3MM4 from Unity to Godot: conventions

Every agent porting a system follows this file. The Unity source stays in `Assets/` on this branch and is the reference: **port behavior 1:1**, including the quirks the Unity docs explain (`documentacion/Systems/*.md`, `CLAUDE.md` at the repo root). Do not redesign gameplay, prompts or texts while porting. Prompt text and world text are copied byte for byte.

## Toolchain

- Godot 4.8 .NET is at `~/.local/bin/godot`. The .NET 10 SDK is `dotnet`, via mise.
- Tests (no engine): `cd godot && dotnet test Tests`.
- Game build: `cd godot && dotnet build G3MM4.csproj`, which must give 0 errors and 0 new warnings.
- Import and smoke-run: `godot --headless --path godot --import`, then `godot --headless --path godot --quit-after 30 res://Scenes/<X>.tscn` with no `ERROR`/`SCRIPT ERROR` lines.
- Screenshot of a scene (needs the desktop display; do not use `--headless`): `godot --path godot --resolution 1920x1080 res://Tools/Screenshot.tscn -- --scene=res://Scenes/X.tscn --out=/abs/path.png --frames=60`.
  On a tiling window manager (Hyprland) the window is tiled to whatever size it gets and the PNG comes out that size. Make it float at 1920x1080 for the run with a temporary, uncommitted `godot/override.cfg` holding `[display]` / `window/size/resizable=false`, and delete it afterwards.
- Ollama runs at `http://localhost:11434` with `gemma4:e2b`, so live inference can be exercised.

## Layout

```
godot/
  Core/<System>/      engine-free C#: logic, enums, interfaces, DTOs. No `using Godot`.
  Game/<System>/      Godot C#: Data/ (Resources), Nodes (gameplay), UI/ (Control scripts)
  Scenes/             .tscn: Lobby.tscn, Cases/…, UI/… (reusable UI scenes), Test/…
  Data/<Kind>/        .tres content, mirroring Assets/Gemma/Data/
  Art/ Audio/ Fonts/  copied from Assets/Gemma/{Graphics,Audio,Fonts}, same subfolders
  Tests/<System>/     NUnit tests of Core (ported from Assets/G3MM4/Tests/EditMode)
  Tools/              conversion scripts, screenshot helper
```

Namespaces follow folders: `G3MM4.<System>` in Core and `G3MM4.Game.<System>` in Game. System names keep Unity's: Cases, Chat, Detective, Inference, Interrogation, Lobby, Player, Prompts, Reconstruction, Shards, Shared, Translation.

## Mapping Unity → Godot

| Unity | Godot |
|---|---|
| ScriptableObject | `[GlobalClass] public partial class X : Resource` in `Game/<System>/Data/`, with `[Export]` properties, and the `.tres` instances in `Data/` |
| data the Core logic reads | A Core interface (`INpcProfile`, `ICaseData`, …) that the Resource implements. Core builders take interfaces, never Godot types; tests use small fakes. Enums live in Core. |
| `[SerializeField] private T _x` + getter | `[Export] public T X { get; set; }` (Godot only serializes exported members). Keep the Unity field name in an XML comment only if it helps the converter. |
| MonoBehaviour | `public partial class X : Node` / `Node2D` / `Control`. `Awake`/`OnEnable` → `_EnterTree`/`_Ready`; `Update` → `_Process`; `OnDestroy` → `_ExitTree`. |
| `DontDestroyOnLoad` singleton (`LobbyController`) | **Autoload** registered in `project.godot`, still exposing `Active` |
| `CaseController.Active`, optionally kept across scenes | Same `static Active`. To survive a scene change, reparent it under `GetTree().Root` before changing the scene. |
| C# events between systems | Keep plain C# events (same names). Add `[Signal]` only where a designer would wire it in the editor. Unsubscribe in `_ExitTree`. |
| Coroutines, `UnityWebRequest` | `async`/`await` with `System.Net.Http.HttpClient`. Godot's SynchronizationContext resumes on the main thread. Guard against freed nodes with `IsInstanceValid(this)` after every `await`. |
| `JsonUtility` | `System.Text.Json` with `[JsonPropertyName("snake_case")]`. Keep the lenient parsing (missing fields = defaults). |
| `Application.persistentDataPath` | `user://` (`ProjectSettings.GlobalizePath` for `System.IO`). Saves stay JSON with the same schema and file names, written atomically. |
| `StreamingAssets` | `res://` for bundled files. Models larger than 100 MB go in `user://models/` and are never committed. |
| uGUI Canvas, TMP | `Control` scenes built in the editor format (`.tscn`), with nodes named as Unity's GameObjects, plus the shared `Theme` at `res://UI/G3MM4Theme.tres` (Rajdhani body, Cinzel titles). **Never build UI from code at runtime.** |
| Input System, `PointerInputReader` | `InputMap` actions in `project.godot` and `_UnhandledInput`/`_GuiInput`. No polling of raw keys. |
| SpriteRenderer + Animator | `Sprite2D` / `AnimatedSprite2D` with `SpriteFrames` `.tres`, frame timing copied from the `.anim` clips |
| URP 2D lights, post Volume | `PointLight2D`/`DirectionalLight2D`, `CanvasModulate`, `WorldEnvironment` (glow, tonemap, adjustments) |
| `Debug.LogError`/`LogWarning` | `GD.PushError`/`GD.PushWarning` |
| `[RequireComponent(InferenceEngineBase)]` + `GetComponent` | The engine is a child node of the scene or the `Inference` autoload; consumers find it through an exported `NodePath` or `Inference.Active` |

Unity-only code with no Godot counterpart is not ported, but every case must be listed in `godot/PORTING-STATUS.md` with a reason:
- `InitializeOnLoad` seeders: replaced by the `.tres` conversion.
- Editor scene builders: replaced by `.tscn` files.
- `SetPrivateField` reflection.

## World scale

**1 Unity unit = 100 Godot pixels, and Y points down.** A Unity position `(x, y)` is `(100x, -100y)` in Godot; speeds, distances and sizes scale by 100 (G3MM4 walks at 1.96 u/s = 196 px/s). Rotations change sign. Unity's gravity (9.81 u/s²) is within 0.1% of Godot's default 980 px/s², so `gravity_scale` copies across unchanged.

- **Sprite size.** Unity draws a texture at `pixels / PPU` units. In Godot a node's scale is `100 / PPU` times its Unity scale: PPU 100 → 1, PPU 200 (G3MM4, Aegis, hotel props) → 0.5, PPU 16 (`Ground_Sprite`, `InterestObject_Square`) → 6.25. Read the PPU from the texture's `.meta` (`spritePixelsToUnits`). Converted SpriteFrames carry it as `metadata/pixels_per_unit`.
- **Pivot.** Unity draws a sprite around its pivot; Godot's `centered` sprites draw around the texture centre. The animation converter pads every frame (AtlasTexture `margin`) so its pivot sits at the centre: put the node where Unity's transform was. For single sprites with the default centre pivot nothing changes; with another pivot use `offset`.
- **Filter.** Godot 4 has no per-texture filter in the import settings; it is `CanvasItem.texture_filter` on the node. The project default is linear (Unity's `filterMode` 1/2). Textures with `filterMode: 0` need `texture_filter = 1` (Nearest) on their node: `EidolonIdle`, `Ground_Sprite`, `InterestObject_Square`, `Items01`, `Items03`, `LH3Layers`, `LHBG`, `LHFront`, `LHMID`. SpriteFrames carry it as `metadata/texture_filter`. Mipmaps stay off, as in Unity.
- **Draw order.** `sortingOrder` becomes `z_index` (same number); equal values fall back to tree order.
- **Physics layers.** Unity layer N is Godot physics layer N + 1, so the bit value is the same: `Ground` (Unity 8) is layer 9, mask 256.
- **Camera.** The game renders at 1920x1080 with `canvas_items`/`expand`, like the 1920x1080 CanvasScaler. A Unity orthographic size S shows 2·S·100 px of world vertically: `CameraFollow2D.OrthographicSize` sets the Camera2D zoom to `viewport height / (200·S)` (Case01's 3.74 → zoom 1.444 at 1080 p).
- **Scaled physics bodies.** Godot bodies must not be scaled. A prefab root scale (G3MM4's 2.397) goes on a child `Rig` that holds the visuals, and collision shapes are sized with the scale baked in.
- **Animations.** `godot/Tools/convert_unity_anims.py` writes the SpriteFrames (one animation per controller state, state speed baked into fps, `metadata/default_animation` and `metadata/cycle_offsets`) and the transform clips as `Animation`/`AnimationLibrary` in pixels. Re-run it after changing a clip; do not edit its output by hand.

## Team rules that still apply

- **Content is data.** New content is a `.tres`, not a branch in code.
- **Scripts of about 200 lines at most.** Split by responsibility.
- **Comments say why**, in English. No development logging.
- **UI is real nodes with descriptive names**, editable by a non-programmer.
- **Language split:**
  - G3MM4's internal UI is Spanish.
  - World text and NPC dialogue are English.
  - Code, identifiers and commits are English.
  - Docs are Spanish.
- **Event handlers** coming from persistent singletons null-check (`IsInstanceValid`) every node they touch.
- **A `null` entry in a reference array fails the gate**, never gets skipped (`Prerequisites`).

## Tests

- Every test in `Assets/G3MM4/Tests/EditMode` is ported to `godot/Tests/<System>/`, with the same test names and cases, calling Core directly instead of through reflection.
- A test may change only where the Godot design forces it, and the PR says why.
- New Core logic gets tests too.

## Status

`godot/PORTING-STATUS.md` lists every Unity script, scene, prefab and data asset with its Godot counterpart, or the reason it has none. A system is done when:
- its rows are filled in;
- its tests pass;
- the game builds;
- its scenes run headless without errors;
- the reviewer (Fable) has no open findings.
