# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

G3MM4 is a Unity 6.7 LTS (6000.7.0f1, URP 2D, new Input System) mobile narrative-detective game for learning English. The player is a robot detective whose language module only understands Spanish, and progresses through LLM-driven interrogations, translation puzzles and collecting vocabulary "rune shards". LLM inference is Gemma: Ollama in the Editor, MediaPipe on-device on Android.

The maintained documentation lives in `documentacion/` (Spanish). Start from `documentacion/README.md`, and read `documentacion/Systems/<system>.md` before touching a system. `CONTRIBUTING.md` has step-by-step recipes (new NPC / shard / case / prompt / runtime script / test). `AGENTS-unity-base.md` holds the team's agent rules, summarized below. `Assets/Gemma/Documentation/` is an older copy; ignore it. The docs can lag the code, so check claims against the source.

The world lore is an Obsidian vault at `documentacion/G3mm4 world/`. A companion novel (Spanish, in progress) lives in its `Novela/` folder. Before writing or continuing the novel, read `Novela/LEEME_Agentes.md`; it holds the workflow, conventions and Angi's rules (no spoilers to her, no `agy` for prose).

## Build and test

There is no IDE build. Unity generates the `.csproj`/`.sln` files and they are gitignored (`Gemma.slnx` only lists them). Compilation and tests run in the Unity Editor, driven from the shell with the official **Unity CLI** (`unity`) through the project's `com.unity.pipeline` package. Full guide (Spanish): `documentacion/flujo-unity-cli.md`. The official `unity-cli` and `unity-pipeline` skills cover the rest; prefer `unity command` over the MCP server when you have a shell. Add `--caller plugin --skill <skill>` to every `unity command`. The skills are ahead of the installed CLI 1.3.0 / pipeline 1.1.0 (both latest on 2026-12-11): `recompile --wait` and `unity wait` do not exist yet, so check `unity command <group>` when a documented flag fails.

- Is the Editor open and ready? `unity status --until-ready --project-path "$PWD"`. Safe Mode means compile errors: `unity status --format json` lists them. A `blockedBy` dialog needs the user.
- After editing C#: `unity command script recompile`, then poll `unity command script recompile_status` until it stops saying `compiling` (`unity status --until-ready` returns too early) and check `failed: false`, then `unity command console status` (`compilationFailed` false, `consoleErrors` 0) and `unity command console get --level error`.
- All EditMode tests: `unity command test run --mode editor` (216 on 2026-12-11). One class or test: add `--filter LobbyStateTests`. It refuses while an open scene is dirty; ask the user instead of passing `--save`.
- Editor menus (seeders, scene builders) run directly: `unity command editor invoke_menu --path "G3MM4/Data/Seed Shard Loadout"`. Bare `invoke_menu` lists them. `(destructive)` menus rebuild a scene from scratch: confirm first.
- Editor closed (CI): `unity test . --mode EditMode --output Logs/editmode.xml` (exit 8 = failing tests). It refuses while an Editor holds the project; never close the user's Editor to make room.
- `.mcp.json` registers the official MCP server (`unity mcp --tool-groups`) for clients without a shell.

If no Editor is reachable (for example in a cloud session with no Unity install), you cannot compile or run tests. Say so explicitly; don't imply verification. MonoBehaviour and Play Mode flows have no automated coverage and need a Play Mode run (`unity command editor.playmode start`, then `capture game_view` and `console get`).

LLM in Play Mode: every scene and prefab that does inference uses `OllamaEngine`. No asset references `StubEngine` or `MediaPipeEngine`.
- `OllamaEngine` needs Ollama running at `http://localhost:11434` with the model pulled (`ollama pull gemma4:e2b`).
- To test UI without a model, swap the component for `StubEngine`, which returns canned responses.
- `MediaPipeEngine` is only added by `GemmaChatBootstrap` in Android player builds and has not been validated on a device. It needs a `.task` model in `Assets/StreamingAssets/Models/`, which is gitignored.

## Layout and assemblies

- `Assets/G3MM4/` contains all C#: `Gameplay/<System>/{Data,Runtime,Runtime/UI}`, `Editor/` (tools, seeders, scene builders) and `Tests/EditMode/`. The namespace equals the folder path, e.g. `G3MM4.Gameplay.Inference.Runtime`. The legacy `Gemma.*` namespaces and `Assets/Gemma/Scripts` are gone; never reintroduce them.
- `Assets/Gemma/` contains content only:
  - `Data/`: ScriptableObject instances for Cases, NPCs, Prompts, RuneShards, HelpTokens and the Lobby registry.
  - `Prefabs/`.
  - `Scenes/`: `Lobby.unity`, the playable `Test/` scenes, and `Prototype/`.
  - Graphics and audio.
- Runtime code has no asmdef, so it compiles into `Assembly-CSharp`. The test asmdef `G3MM4.EditMode.Tests` cannot reference that assembly. Tests therefore reach runtime types by reflection: `TestTypeLookup.Find("G3MM4.Gameplay.X.Runtime.Type")`, then `GetMethod`/`GetField` by string name. New tests follow this pattern and target pure or static logic.
- **Renames are dangerous.** Several places refer to members by string name:
  - test reflection;
  - Editor seeders and scene builders, via `SerializedObject.FindProperty("_field")` (used extensively);
  - `GemmaChatBootstrap.SetPrivateField`.

  A rename still compiles and then fails at runtime. Renaming a `[SerializeField]` also silently drops its value in every asset, scene and prefab unless you add `[FormerlySerializedAs]` (not used anywhere yet). Grep for the old name before renaming.

## Architecture

**Inference (`Gameplay/Inference/Runtime/`).** Gameplay code talks only to `IInferenceEngine` (`GenerateResponseAsync`, `GenerateResponseStreaming`, `GenerateStructuredAsync<T>`, `ResetSession`), never to HTTP, JNI or a concrete engine.
- The active engine is whichever `InferenceEngineBase` subclass sits as a component on the GameObject. Consumers find it via `[RequireComponent(typeof(InferenceEngineBase))]` + `GetComponent`, or via `FindFirstObjectByType`. Switching engines means swapping the component.
- The base class handles threading (callbacks marshalled to the main thread) and model loading (StreamingAssets → persistentDataPath on Android). It also provides a structured-output fallback: prompt, then balanced-JSON extraction, then up to 3 retries (`StructuredOutputRetryLoop`).
- `OllamaEngine` overrides structured output with Ollama's grammar-constrained `format: <schema>`.
- DTOs are parsed with `JsonUtility`, which does not validate required fields or enums.
- Translation deliberately avoids structured output. It uses a plaintext `SOURCE=`/`TRANSLATION=`/`DISTRACTORS=` protocol parsed by `TranslationPuzzleTextParser`, because the small model grouped JSON arrays inconsistently.

**Prompts.** Prompt text lives in `PromptAsset` ScriptableObjects (`Assets/Gemma/Data/Prompts/<System>/`) with `{PLACEHOLDER}` braces.
- `PromptTemplateRenderer.Render` fills them. It leaves unknown placeholders in place on purpose.
- Migrated consumers keep a hardcoded default template plus an optional `PromptAsset` override slot. Example: `NPCProfile._systemPromptAsset` overrides the legacy `_systemPrompt`.
- Some sub-prompts are still code-only, e.g. `EidolonNarrativeDirectives` and the fixed interrogation instructions.
- A new placeholder requires a code change in the consuming builder.
- Prompt builders are static functions of an immutable snapshot (e.g. `InterrogationTurnContext`) so they stay testable.

**Game flow and state.**
- `LobbyController` is a `DontDestroyOnLoad` singleton (`LobbyController.Active`).
  - It owns global progress (`LobbyState`), which `LobbySaveService` writes as JSON to `persistentDataPath/g3mm4_lobby_slot{N}.json` using atomic `File.Replace`.
  - It lists cases from the `LobbyCaseRegistry` asset and unlocks them via `CaseData.Prerequisites`.
  - `EnterCase` loads `CaseData.WorldSceneName`.
- Each case scene has a `CaseController` (`CaseController.Active`), optionally `DontDestroyOnLoad` so the separate Room 404 scene can share it. It advances sequentially through `CaseData.Objectives`, owns a `RuneShardInventory`, and raises events (`ShardDiscovered`, `NpcInterrogated`, `ObjectiveChanged`, `CaseCompleted`, …). Scene components subscribe to them:
  - `CaseInterestObject2D`: scanning an object calls `DiscoverShard` and opens the inspection card, which streams Marius's comment via `DetectiveNarratorRequest`.
  - `CaseGuardInterrogationTarget2D`: opens `InterrogationGameUI` for an `NPCProfile`.
  - `CaseInterrogationBinder`: on victory, marks the NPC interrogated and advances an `InterrogateNpc` objective.
  - `LobbyReturnBridge`: reports completion and shards to the Lobby, then loads the Lobby scene by name.
- Interrogation flow:
  - `InterrogationPromptBuilder` combines the NPC profile, case context, discovered shards and the last 6 turns.
  - The prompt goes to `GenerateStructuredAsync<InterrogationResponse>`, which returns `npc_dialogue`, `tension_level` in [-1, 1] and `grammar_feedback`. `tension_level` drives the cooperation bar.
  - `grammar_feedback` passes through `InterrogationGrammarFilter`, because small models praise the NPC's tone instead of correcting the player.
  - The Eidolon-404 / Room 404 story arc lives only in `EidolonNarrativeDirectives`.
- `SceneManager.LoadScene` by name requires the scene in File > Build Profiles > Scene List. Currently only `SampleScene`, `Case01Test` and `Case01Room404` are listed. The Lobby → case → Lobby round trip also needs `Lobby.unity` and `Case02Test.unity`.

**Editor tooling (Unity menus).**
- `G3MM4/Data/*` seeders only touch ScriptableObjects and are safe to re-run.
  - They also auto-run on domain reload when a `Library/g3mm4_seed_*.trigger` marker file exists.
  - `Seed Case02 (full)` builds 21 assets. Its data is copied into `Editor/Case02/Case02Seeder*Data.cs` from `documentacion/Case02/design.raw.json`, so editing the design doc changes nothing by itself.
  - Re-seeding overwrites every seeded field; only a non-empty `CaseData._briefing`/`_truth` is kept. Inspector edits to any other seeded field are lost.
- `G3MM4/Scenes/Build X (safe)` and `REBUILD X (destructive)` generate `Lobby.unity` and `Case02Test.unity`.
- Older tools sit under the `Gemma/` menu: Case01 data, Room 404 flow, Interrogation/Translation UI setup, and the G3MM4 character prefab.
- Fonts: Cinzel (titles, short button labels) and Rajdhani (everything read) live in `Assets/Gemma/Fonts/`. `G3MM4/UI/Apply Game Fonts To UI (safe)` moves labels still on LiberationSans in the listed prefabs and test scenes; new UI should use `GameFonts.Load` instead of the TMP default.
- `G3MM4/Scenes/Case01 Apply Hotel Look (safe)` gives `Case01Test` the Lobby's painted look: full-resolution camera (no PixelPerfectCamera), parallax backdrop, camera follow, 2D lights, post volume and the `CaseHUD` frame. Re-runnable; see `documentacion/Systems/cases.md`.
- Character animations (walk, idle) are painted with Wan 2.2 Animate: `Tools/WanAnimate/README.md` (the `animar-personaje` skill). `Tools/WanAnimate/rehacer_caminar.sh` rebuilds G3MM4's installed walk from inputs kept in the repo.
- For a new case, copy `Editor/Case02/` as the template: a seeder with split data files, and a scene builder split into World/UI/Systems.

## Team rules (mandatory; full text in `documentacion/AGENTS-unity-base.md` and `CONTRIBUTING.md`)

- **Content is data.** New content means a new asset (`[CreateAssetMenu]`, all under `G3MM4/Data/...`), not a new `if`/`switch` branch in a system. Designer-tunable values are `[SerializeField]` private fields named `_camelCase`.
- **UI is real GameObjects and prefabs.** Give them descriptive names that a non-programmer can find and edit in the Inspector; don't generate whole UIs from code at runtime. `InterrogationUISetup`/`TranslationUISetup` are known violations.
- **About 200 lines max per new script.** Split by responsibility; the `Split X (N→M)` commits show the pattern. Several legacy UI scripts exceed this; don't grow them.
- **Comments explain *why* only.** Runtime code has no development `Debug.Log`; `LogError`/`LogWarning` are for real failure paths.
- **New Input System only.** Use `Keyboard.current`, `Mouse.current` or `PointerInputReader`, never legacy `Input.GetKey*`.
- **Scene safety.** Never open or save scenes or prefabs as a courtesy, only when the task requires it. Keep `.meta` files with their assets; their GUIDs carry the references.
- **Update docs in the same turn.** Changing a documented system means updating its `documentacion/Systems/<system>.md`; new systems start from `documentacion/_templates/system.md`. Non-trivial bugs get a `> [!bug]` post-mortem covering root cause, fix, and what was and wasn't verified.
- **Say what was verified.** Report what you verified (compile, EditMode tests) and what you did not (Play Mode).
- **Language split (GDD §3).**
  - G3MM4's internal UI is Spanish: menus, inventory, system logs, thoughts, detective comms.
  - World text is English: NPC dialogue, signage, terminals.
  - Docs are Spanish. Code, identifiers, comments and commit messages are English. Commits use conventional style, e.g. `feat(lobby): …`, `fix(editor): …`.

## Learned anti-patterns (details in `CONTRIBUTING.md`)

- **Lambda unsubscribe.** `event -= (a, b) => Handler(a, b, captured)` is a no-op and leaks the handler. Cache the delegate and unsubscribe it before resubscribing, or use method groups.
- **Seeders creating cross-referencing assets.** Call `AssetDatabase.SaveAssets()` between stages, otherwise references serialize as `{fileID: 0}`. Validate that referenced assets exist before writing.
- **Marker files.** Delete the marker only on success.
- **Scene builders.**
  - Never auto-run them: no `[InitializeOnLoadMethod]`, because the AssetDatabase isn't fully imported yet.
  - They must refuse when any open scene is dirty.
  - Expose both safe and destructive menus.
- **UI on persistent objects.** Never put scene-UI MonoBehaviours on a `DontDestroyOnLoad` object. Keep persistent state (`LobbyController`) separate from scene-local UI (`LobbyUI` on the Canvas, which looks up `LobbyController.Active`).
- **Handlers of events from persistent singletons.** Null-check every Unity object access. One `MissingReferenceException` stops every later handler, including the return-to-Lobby coroutine.
- **Null references in serialized arrays.** A `null` entry in a reference array (e.g. `Prerequisites`) must fail the gate, never be skipped.
