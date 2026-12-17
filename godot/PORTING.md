# Porting G3MM4 from Unity to Godot: conventions

> **Port finished (2026-12-16).** The Unity project was removed from this branch in commit `b339a14`, together with the converters (`godot/Tools/convert_unity_data.py`, `convert_unity_anims.py`, `unity_data/`, `unity_anims/`). Every Unity path in this file, and every mention of those converters, refers to git history (`git show b339a14^:<path>`). Unity is no longer the reference for how the game should behave (see `CLAUDE.md`). The `.tres` in `godot/Data/` and `godot/Art/` are now the source and are edited in Godot.

Every agent porting a system followed this file. The Unity source was in `Assets/` on this branch and was the reference: **port behavior 1:1**, including the quirks the Unity docs explain (`documentacion/Systems/*.md`, `CLAUDE.md` at the repo root). Do not redesign gameplay, prompts or texts while porting. Prompt text and world text are copied byte for byte.

## Toolchain

- Godot 4.8 .NET is at `~/.local/bin/godot`. The .NET 10 SDK is `dotnet`, via mise.
- Tests (no engine): `cd godot && dotnet test Tests`.
- Game build: `cd godot && dotnet build G3MM4.csproj`, which must give 0 errors and 0 new warnings.
- Import and smoke-run: `godot --headless --path godot --import`, then `godot --headless --path godot --quit-after 30 res://Scenes/<X>.tscn` with exit code 0 and no `ERROR`/`SCRIPT ERROR` lines, except the known audio leak at exit described in the root `CLAUDE.md` («Smoke-run»).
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

Commit the `*.import` and `*.uid` files Godot writes next to assets and scripts: they hold the import settings (texture, font, audio) and the stable ids scenes refer to.

Namespaces follow folders: `G3MM4.<System>` in Core and `G3MM4.Game.<System>` in Game. System names keep Unity's: Cases, Chat, Detective, Inference, Interrogation, Lobby, Player, Prompts, Reconstruction, Shards, Shared, Translation.

## Mapping Unity → Godot

| Unity | Godot |
|---|---|
| ScriptableObject | `[GlobalClass] public partial class X : Resource` in `Game/<System>/Data/`, with `[Export]` properties, and the `.tres` instances in `Data/` |
| data the Core logic reads | A Core interface (`INpcProfile`, `ICaseData`, …) that the Resource implements. Core builders take interfaces, never Godot types; tests use small fakes. Enums live in Core. |
| `[SerializeField] private T _x` + getter | `[Export] public T X { get; set; }` (Godot only serializes exported members). Keep the Unity field name in an XML comment only if it helps the converter. |
| MonoBehaviour | `public partial class X : Node` / `Node2D` / `Control`. `Awake`/`OnEnable` → `_EnterTree`/`_Ready`; `Update` → `_Process`; `OnDestroy` → `_ExitTree`. |
| `DontDestroyOnLoad` singleton (`LobbyController`) | **Autoload** registered in `project.godot`; reached only through `LobbyController.Resolve(this)` |
| `CaseController.Active`, optionally kept across scenes | An `[Export] CaseController` wired in the scene; `CaseController.Resolve(this, exported)` is the only lookup (its fallback is meant for Room 404 and Case01Test reloaded from it, and warns elsewhere; overrides on nodes of an instanced scene need `[editable path]` to survive an editor save). To survive a scene change, reparent it under `GetTree().Root` before changing the scene. |
| C# events between systems | Keep plain C# events (same names). Add `[Signal]` only where a designer would wire it in the editor. Unsubscribe in `_ExitTree`. |
| Coroutines, `UnityWebRequest` | `async`/`await` with `System.Net.Http.HttpClient`. Godot's SynchronizationContext resumes on the main thread. Guard against freed nodes with `IsInstanceValid(this)` after every `await`. |
| `JsonUtility` | `System.Text.Json` with `[JsonPropertyName("snake_case")]`. Keep the lenient parsing (missing fields = defaults). |
| `Application.persistentDataPath` | `user://` (`ProjectSettings.GlobalizePath` for `System.IO`). Saves stay JSON with the same schema and file names, written atomically. |
| `StreamingAssets` | `res://` for bundled files. Models larger than 100 MB go in `user://models/` and are never committed. |
| uGUI Canvas, TMP | `Control` scenes built in the editor format (`.tscn`), with nodes named as Unity's GameObjects, plus the shared `Theme` at `res://UI/G3MM4Theme.tres` (Rajdhani body, Cinzel titles). **Never build UI from code at runtime.** |
| Input System, `PointerInputReader` | `InputMap` actions in `project.godot` and `_UnhandledInput`/`_GuiInput`. No polling of raw keys. |
| SpriteRenderer + Animator | `Sprite2D` / `AnimatedSprite2D` with `SpriteFrames` `.tres`, frame timing copied from the `.anim` clips |
| URP 2D lights, post Volume | `PointLight2D`/`DirectionalLight2D`, `CanvasModulate`, `WorldEnvironment` (glow, tonemap, adjustments) |
| Button ColorTint over `Image.color` | A `ButtonColorTint` child of the Button, which owns its graphic's `SelfModulate` (= `ImageColor` × state colour). Code that set `Image.color` calls `ButtonColorTint.SetImageColor(graphic, c)`; a direct `SelfModulate` write is lost on the next hover. |
| `Debug.LogError`/`LogWarning` | `GD.PushError`/`GD.PushWarning` |
| `[RequireComponent(InferenceEngineBase)]` + `GetComponent` | See **Inference access** below: an exported `InferenceEngineBase`, else `InferenceEngineBase.Find(this, exported)` |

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
- **Canvas scaling.** `expand` equals Unity's "match height" on any screen at least 16:9 wide. A canvas Unity scaled from a 1280x720 reference (Case02/03 overlays, Room 404) uses `Game/Shared/UI/ReferenceCanvasScaler.cs` with Unity's match value. The 1920x1080 canvases with match 0.5 (interrogation, inspection card, communicator, reconstruction) come out about 11 % smaller than in Unity on a 20:9 phone, and `TranslationUI` (match 0) about 20 %; the layout stays correct and this is accepted. The same scaler closes it per canvas if it matters.
- **Physics interpolation is on project-wide** (`physics/common/physics_interpolation`), standing in for Unity's `Rigidbody2D` interpolation, so bodies render smoothly on screens faster than the 60 Hz tick. Two duties come with it:
  - A node moved every rendered frame in `_Process` (camera, parallax, UI motion) sets `PhysicsInterpolationMode = Off`, or it renders held to tick steps. A `Camera2D` must do it before entering the tree (constructor): an interpolated camera switches itself to physics-tick updates.
  - Code that teleports an interpolated node (writes its position outside the physics step, or reparents it to a new place) calls `ResetPhysicsInterpolation()` right after, or it is drawn sliding from the old place for one tick. Move bodies with velocities, not by writing their transform.
- **Scaled physics bodies.** Godot bodies must not be scaled. A prefab root scale (G3MM4's 2.397) goes on a child `Rig` that holds the visuals, and collision shapes are sized with the scale baked in.
- **Animations.** `godot/Tools/convert_unity_anims.py` writes the SpriteFrames (one animation per controller state, state speed baked into fps, `metadata/default_animation` and `metadata/cycle_offsets`) and the transform clips as `Animation`/`AnimationLibrary` in pixels. Removed with Unity: edit the SpriteFrames in Godot, except the painted animations, which `Tools/WanAnimate` (`instalar-hoja`) rewrites from their `anim.toml`.

## Inference access

The inference port lives in `Core/Inference` (namespace `G3MM4.Inference`, no Godot) and `Game/Inference` (nodes).

- **Talk only to `IInferenceEngine`** (`G3MM4.Inference`): `GenerateResponseAsync`, `GenerateResponseStreaming`, `GenerateStructuredAsync<T>`, `ResetSession`, `State`, `IsGenerating`, `LastError`. Same signatures as Unity. Builders and requesters in Core take `IInferenceEngine`; tests fake it.
- **The engine is a node in the scene.** Case and test scenes instance `res://Scenes/System/GemmaEngine.tscn` (a `GemmaEngine`: Ollama on desktop and in the editor, LiteRT-LM on Android; same defaults as Unity's prefab). Use `StubEngine` to work on UI without a model. There is no autoload.
- **Finding it**, in place of `GetComponent` / `GetComponentInParent` / `FindFirstObjectByType`:
  ```csharp
  [Export] public InferenceEngineBase InferenceEngine { get; set; }   // wire it in the scene when you can
  _engine = InferenceEngineBase.Find(this, InferenceEngine);           // exported, else nearest ancestor engine, else Active
  ```
  `InferenceEngineBase.Active` is the engine that entered the tree most recently among those still in it, so when a scene's engine is freed a persistent one takes over again. Calling `Dispose()` through `IInferenceEngine` unloads the model and leaves the node usable, as in Unity; free the node with `QueueFree()`. The engine keeps its model when reparented (for example under `GetTree().Root` across a scene change) and unloads it only when freed.
- **Threads.** Streaming callbacks (`onToken`, `onComplete`, `onError`) and every `await` continuation arrive on the main thread, as in Unity. A node may be freed while a request runs: check `IsInstanceValid(this)` in callbacks and after each `await`.
- **Structured output.** DTOs keep Unity's shape (public fields named like the JSON, `npc_dialogue`) or use `[JsonPropertyName]`. They are parsed with `G3MM4.Inference.LenientJson`, which mirrors JsonUtility: fields included, case-sensitive names, unknown members ignored, missing members keep their default or initializer, enums take any integer. A value of the wrong JSON type (a string or `null` where a number goes, a number where a string goes) leaves the member at its type's default, as JsonUtility did not validate types (`3.0` still reads as an int 3). Known differences: a string member is `null`, not empty, when the JSON has `null` or a wrong type; enum names are accepted as strings; malformed JSON throws `JsonException` instead of `ArgumentException`, and its message (the retry prompt's `Error:` line) is System.Text.Json's. Catch `Exception`, not a specific type. The JSON Schema strings stay hand-written constants on each DTO (`InterrogationResponse.JsonSchema`, `TranslationPuzzle.JsonSchema`), copied byte for byte.
- **Live check:** `godot --headless --path godot res://Scenes/Test/InferenceSmoke.tscn` runs a plain, a streamed and a structured request against Ollama and exits 0 when all three succeed.

## Lobby and case scenes

- `LobbyController` is the autoload `res://Scenes/System/LobbyController.tscn` (reached through `LobbyController.Resolve`); `res://Scenes/Lobby.tscn` is the main scene.
- `EnterCase` loads `CaseData.WorldSceneName` (or `{0}Test` on the case id) through `CaseScenePathFormat` = `res://Scenes/Cases/{0}.tscn`: put case scenes there under their Unity names, `Case01Test.tscn`, `Case02Test.tscn`, `Case03Test.tscn`. A missing file is refused with a `GD.PushError`, and nothing is saved.
- Every case scene carries a `LobbyReturnBridge` node after its `CaseController`, with its `CaseController` export wired to it; it returns to `res://Scenes/Lobby.tscn`.
- Check a change with `godot --headless --path godot res://Scenes/Test/LobbyRoundTripTest.tscn -- --quit-when-done` (exit 0), which uses save slot 90, not the player's.
- A whole case is checked by `res://Scenes/Test/Case03FlowTest.tscn -- --quit-when-done` (save slot 93): Lobby → Case03 → shards, live and forced interrogations, ending → Lobby. Its `CooperativeNpcEngine` is a test-only engine whose NPC always cooperates; never put it in a game scene.

## Setup guide

Unity's `Gemma > Setup Guide` window (`GemmaSetupWindow`) and `SceneDebug` have no editor counterpart; this is where each step lives now.

- **Desktop and editor:** `GemmaEngine` talks to Ollama. `ollama pull gemma4:e2b`, then `Scenes/Test/InferenceSmoke.tscn` checks it. `Scenes/Test/GemmaChatTest.tscn` is the "add GemmaChatBootstrap to the scene" button: a ready chat with its engine.
- **Android:** the tool menu **G3MM4: Check Android Setup** lists what is missing (model, built plugin AAR, export preset). Device steps, including where `adb push` puts the model, are in `documentacion/Systems/android-device-test.md`, «En el port a Godot». The `.task` + MediaPipe AAR steps of the old window are obsolete: the default on-device runtime is LiteRT-LM.
- **Seeing a scene's tree** (what `SceneDebug` logged on every reload): a `.tscn` is text, so `grep '^\[node' godot/Scenes/X.tscn` lists its nodes; while the game runs, the editor's Remote tab shows the live tree.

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
- **Connect signals and C# events in `_EnterTree`, disconnect in `_ExitTree`** (Unity's OnEnable/OnDisable symmetry). One-time setup stays in `_Ready`. Connecting in `_Ready` loses the handlers after a reparent, which the scene-change persistence above relies on.
- **Work in global space when Unity worked in world space** (`GlobalPosition` read and written together); never read global and write local.
- **Geometry that depends on container layout** (pivots, base positions) is captured on `Resized`/after the first layout, not in `_Ready`.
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
