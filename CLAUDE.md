# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

G3MM4 is a mobile narrative-detective game for learning English, built in **Godot 4.8 .NET (C#)** on the `main` branch. The player is a robot detective whose language module only understands Spanish, and progresses through LLM-driven interrogations, translation puzzles and collecting vocabulary "rune shards". LLM inference is Gemma: Ollama on desktop and in the editor, LiteRT-LM on-device on Android.

Judge behavior by the design (`documentacion/GDD.md`, the lore) and by what plays well: when something in the game contradicts them or plays badly, fix it rather than preserve it.

The maintained documentation lives in `documentacion/` (Spanish). Start from `documentacion/README.md`, and read `documentacion/Systems/<system>.md` before touching a system. `documentacion/CONTRIBUTING.md` has step-by-step recipes (new NPC / shard / case / prompt / runtime script / test) and the engine conventions (world scale, sprites, physics layers, canvas scaling). `documentacion/AGENTS-godot-base.md` holds the team's agent rules, summarized below. The docs can lag the code, so check claims against the source.

The world lore is an Obsidian vault at `documentacion/G3mm4 world/`. A companion novel (Spanish, in progress) lives in its `Novela/` folder. The novel skill (`.claude/skills/novela-g3mm4`) holds the workflow; the author may keep personal rules in a local, untracked `Novela/LEEME_Agentes.md`, which wins when present.

## Build and test

Toolchain: Godot 4.8 .NET (the C# build) on `PATH` as `godot`, and the .NET 10 SDK (`dotnet`). Everything runs from the shell; the editor is optional. Commands below run from the repo root.

- Core tests (NUnit, no engine): `dotnet test godot/Tests`. One class: add `--filter LobbyStateTests`.
- Game build: `dotnet build godot/G3MM4.csproj`. Must give 0 errors and 0 new warnings.
- Import after adding or moving assets: `godot --headless --path godot --import`.
- Smoke-run a scene: `godot --headless --path godot --quit-after 30 res://Scenes/Lobby.tscn`. The process must exit 0 (`echo $?`: a crash at exit prints no `ERROR` line) and print no `ERROR`/`SCRIPT ERROR` lines, with one known exception. A scene whose music is still playing at exit may end with a fixed pair: Lobby `WARNING: 4 ObjectDB instances were leaked` + `ERROR: 2 resources still in use at exit`; Case01Test and Case01Room404 `2` + `1`. It is a race, so some runs exit clean. Rerun with `--verbose` to check it: every `Leaked instance` must be `AudioStreamMP3` or `AudioStreamPlaybackMP3` and every `Resource still in use` a `res://Audio/…mp3`. Anything else, or a higher count, is a real leak. Cause: Godot 4.8's AudioServer (godotengine/godot#76745, fixed by PR #122742, not in 4.8-stable), not a C# reference; details in `documentacion/Systems/lobby.md`, «Post-mortems».
- Event map: `python3 godot/Tools/event_map.py` regenerates `documentacion/Systems/eventos.md` (who declares, raises and subscribes to each C# event, `[Signal]` and Godot signal connection, with a heuristic check that each `+=` has a matching `-=`). Re-run it whenever you add, remove or change an `event`, a `[Signal]`, a `?.Invoke(` or a subscription, and read its «Avisos»; `--check` exits 1 if the map's structure is stale (shifted line numbers alone don't fail it). Its own tests: `python3 godot/Tools/event_map_test.py`.
- Data check: `godot --headless --path godot res://Tools/ValidateData.tscn` loads every `.tres` under `Data/` and exits 1 on a missing reference, a resource without its script or a null where a reference is required.
- Flow tests (headless, add `-- --quit-when-done`, exit 0 on success, save slots 90–93 so the player's slot 0 is untouched; ModelPreloadCheck uses 94, so pick 95+ for new probes):
  - `res://Scenes/Test/LobbyRoundTripTest.tscn`: Lobby → fake case → Lobby. Its two `ERROR: … Scene file not found` lines are expected (it checks the missing-scene path).
  - `res://Scenes/Test/Case01FlowTest.tscn`, `Case02FlowTest.tscn`, `Case03FlowTest.tscn`: a whole case from the Lobby and back, against live Ollama. Interrogations that do not reach full cooperation are forced through the binder's success path and print `FORCED`; Case01 takes `--force-interrogation` to skip the live turns. `--shots-dir=/abs/dir` saves screens (windowed runs only).
  - `res://Scenes/Test/CaseSystemsTest.tscn`, `InterrogationLiveCheck.tscn`, `TranslationLiveCheck.tscn`, `DecoderFromCardCheck.tscn` (the decoder opened from an inspection card: layering, retry, every way out, close while loading, a failed request, a 40-word signal; its one `ERROR: [TranslationGameUI] … TRANSLATION=` line is expected) check single systems the same way.
  - `res://Scenes/Test/SpeechCheck.tscn`: the «Escuchar» buttons over a silent fake speaker (no Ollama, no voice needed): on English text and not on `player_language` UI, tap speaks the cleaned text, tap again stops, another text replaces it, hiding the line's panel silences it, no English voice → no buttons, an NPC line and G3MM4's own line in different voice/pitch/rate (a missing preferred voice falls back). Then the same lines through the real Flite library (built with `godot/Tools/Flite/build_flite.sh`): non-empty PCM per speaker, played on `VoiceG3MM4`/`VoiceAegis7` with their effects, and the OS-voice fallback without the library (`--pcm-dir=/abs/dir` writes each speaker's raw Flite WAV). Without the library it prints `SKIP` and checks only the fallback; `--require-flite` makes the library mandatory (use it on Linux x86_64 once built). `--shots-dir=/abs/dir` in a window.
  - `res://Scenes/Test/ModelDownloadCheck.tscn`: the first-launch model download forced on desktop, against a local server you start (`python3 -I godot/Tools/model_download_test_server.py --file <~50 MB file> --port 18765 --log <log>`; stop it by its PID). Args `--server=http://127.0.0.1:18765 --size=<bytes> --sha=<hex> --log=<log>`; covers redirect, dropped connection and resume, app killed and relaunched, pause, a server ignoring Range and a wrong hash. Full command in `documentacion/Systems/model-download.md`, «Pruebas».
  - `res://Scenes/Test/ModelPreloadCheck.tscn`: the shared on-device model over a fake runtime (slow load, GPU → CPU, failure, timeout, REINTENTAR, USAR CPU / PROBAR GPU, an empty GPU reply, a hung GPU load, the crash markers of a new launch, Lobby → case → Room 404 → Lobby keeps it loaded, the shareable report). No Ollama needed; save slot 94 and `user://llm_check`; its `WARNING: [InferenceEngine] Load failed` lines are the failures it forces, and it may end with the Lobby's music leak pair. `--shots-dir=/abs/dir` in a window (it restores the clipboard).
  - `res://Scenes/Test/MobileSimCheck.tscn`: the desktop mobile simulator forced on, keys clicked with real mouse events into a LineEdit and a TextEdit (shift, caps, ñ, accents, ?123, backspace, Enter) and every way the keyboard shows and hides. `--game-fields` also opens Case01Test (save slot 95) and asserts that the interrogation and communicator inputs are lifted above the keyboard by their `KeyboardAvoider` and return when it hides.
- Mobile simulator (desktop only): `godot --path godot -- --mobile-sim`, or Project > Tools > G3MM4: Simulador móvil to keep it on, raises an on-screen Spanish keyboard over the bottom 45% when a text field is edited and makes the mouse a finger; add `--resolution 2340x1080` for a phone shape (`documentacion/Systems/mobile-sim.md`).
- Live inference: `godot --headless --path godot res://Scenes/Test/InferenceSmoke.tscn` runs a plain, a streamed and a structured request against Ollama and exits 0.
- Screenshot (needs the desktop display, not `--headless`): `godot --path godot --resolution 1920x1080 res://Tools/Screenshot.tscn -- --scene=res://Scenes/Lobby.tscn --out=/abs/path.png --frames=60`. On a tiling window manager the window is tiled and the PNG comes out at the tile size: for the run, create an uncommitted `godot/override.cfg` with `[display]` / `window/size/resizable=false`, and delete it afterwards.
- Open the editor: `godot --path godot -e`. Play: `godot --path godot` (main scene `Scenes/Lobby.tscn`).

Anything the flow tests and screenshots don't cover (touch input, Android, most UI details) needs a manual run in the editor. Say what you verified and what you didn't. Live-Ollama flow tests can fail once on a slow model answer; rerun before blaming code.

LLM setup:
- Desktop: Ollama at `http://localhost:11434` with `ollama pull gemma4:e2b`. Every case and test scene instances `Scenes/System/GemmaEngine.tscn` (`GemmaEngine`: Ollama off-device, LiteRT-LM on Android).
- To work on UI without a model, swap the engine node for `StubEngine` (canned responses).
- Android: export preset `Android` in `godot/export_presets.cfg`, LiteRT-LM plugin in `godot/android/plugins/`, the Flite library from `godot/Tools/Flite/build_flite.sh` (needs the NDK; an export without it fails). The phone downloads the model itself on first launch (a Lobby window, `ModelDownloadPanel`, that also keeps the player out of cases until it is installed; `documentacion/Systems/model-download.md`); `adb push` to the same folder is an optional shortcut. Build and device steps, and what has been verified on a phone: `documentacion/Systems/android-device-test.md`. The editor menu **Project > Tools > G3MM4: Check Android Setup** lists what is missing.

## Layout

```
godot/
  Core/<System>/      engine-free C#: logic, enums, interfaces, DTOs. No `using Godot`. Namespace G3MM4.<System>
  Game/<System>/      Godot C#: Data/ (Resources), nodes, UI/ (Control scripts). Namespace G3MM4.Game.<System>
  Scenes/             Lobby.tscn (main; its panels are UI/Lobby/*.tscn), Cases/ (Case01Test, Case01Room404,
                      Case02Test, Case03Test; Cases/Parts/ holds the InterestObject and GuardTarget templates),
                      UI/ (reusable UI scenes; UI/Interrogation/ = assist area and HACK button of InterrogationUI.tscn),
                      System/ (autoload, engines), Characters/, Test/
  Data/<Kind>/        .tres content: Cases, NPCs, RuneShards, Prompts, HelpTokens, Lobby, Shards, Reconstruction, Detective, Speech
  Art/ Audio/ Fonts/  imported assets; UI/G3MM4Theme.tres is the shared theme
  Tests/<System>/     NUnit tests of Core (G3MM4.Core.Tests.csproj), fakes in Tests/Support
  Tools/              ValidateData, Screenshot, event_map.py, Flite/ (build_flite.sh + the g3mm4_flite.c shim; bin/ is not committed)
  addons/g3mm4_android_llm/   editor + export plugin for the Android LLM runtimes
```

- Systems: Cases, Chat, Detective, Inference, Interrogation, Lobby, ModelDownload, Player, Prompts, Reconstruction, Shards, Shared, Translation.
- Tests call Core directly. Anything decidable without the engine goes in Core with a test.
- Commit the `*.import` and `*.uid` files Godot writes next to assets and scripts: they carry import settings and the stable ids scenes refer to.
- The `.tres` under `Data/` and `Art/` are the source: edit them in Godot (or by hand). Painted animation SpriteFrames are rewritten by `Tools/WanAnimate` (`instalar-hoja`).
- **Renames are dangerous.** An `[Export]` renamed in C# silently drops its value in every `.tres`/`.tscn`; a renamed node breaks `NodePath`s and `%Unique` lookups. Grep the old name in `godot/` (scripts, `.tscn`, `.tres`) before renaming.

## Architecture

**Inference (`Core/Inference`, `Game/Inference`).** Gameplay talks only to `IInferenceEngine` (`GenerateResponseAsync`, `GenerateResponseStreaming`, `GenerateStructuredAsync<T>`, `ResetSession`), never to HTTP or a plugin. Core builders and requesters take `IInferenceEngine`; tests fake it.
- The engine is a node in the scene (`InferenceEngineBase` subclasses: `GemmaEngine`, `OllamaEngine`, `StubEngine`, `MediaPipeEngine`). On the phone every `GemmaEngine` shares the one model of the autoload `Scenes/System/OnDeviceModel.tscn` (`OnDeviceModel.Resolve(this)`), which loads it at game start (or when the download finishes) and keeps it across scenes; the node never loads or unloads it (`CoreIsShared`). Off the phone that autoload does nothing. Load stages, timeout and GPU → CPU fallback live in Core (`OnDeviceModelLoader`), what the phone remembers (USAR CPU / PROBAR GPU, GPU off, crashed launches) in `OnDeviceSettings`, with crash markers in `user://llm/` (`documentacion/Systems/inference.md`); `ModelLoadStatus` shows them; a request made before the model is ready waits for it (`ModelWait`) and the `ThinkingIndicator` says so. Diagnostic lines are `GD.Print` with the `[G3MM4 LLM]` tag (`LlmLog`), shareable from the phone. Consumers export one and resolve it with `_engine = InferenceEngineBase.Find(this, InferenceEngine)`: the exported one, else the nearest ancestor engine, else `InferenceEngineBase.Active`.
- Logic lives in `InferenceEngineCore` (engine-free, tested): callbacks marshalled to the main thread, model loading (`ModelPathResolver`), and the structured-output fallback (prompt, balanced-JSON extraction, up to 3 retries in `StructuredOutputRetryLoop`). Ollama overrides it with grammar-constrained `format: <schema>`.
- DTOs are parsed with `LenientJson`, which is deliberately lenient: missing fields keep defaults, wrong types become defaults, unknown members are ignored, no validation. Catch `Exception`, not a specific type.
- Translation deliberately avoids structured output: a plaintext `SOURCE=`/`TRANSLATION=`/`DISTRACTORS=` protocol parsed by `TranslationPuzzleTextParser`.

**Resources and Core interfaces.** Content types are `[GlobalClass]` Resources in `Game/<System>/Data/` with `[Export]` properties (`CaseData`, `NPCProfile`, `RuneShard`, `PromptAsset`, `HelpToken`, `LobbyCaseRegistry`…). Each implements a Core interface (`ICaseData`, `INpcProfile`, `IRuneShard`, `IPromptAsset`…) that Core code takes; enums and value structs live in Core.

**Prompts.** Prompt text lives in `PromptAsset` resources (`Data/Prompts/<System>/`) with `{PLACEHOLDER}` braces.
- `PromptTemplateRenderer.Render` fills them and leaves unknown placeholders in place on purpose.
- Consumers keep a hardcoded default template plus an optional `PromptAsset` override (e.g. `NPCProfile.SystemPromptAsset` over `LegacySystemPrompt`).
- Some sub-prompts are code-only (`EidolonNarrativeDirectives`, the fixed interrogation instructions). A new placeholder needs a code change in the consuming builder.
- Prompt builders are static functions of an immutable snapshot (`InterrogationTurnContext`), so they are tested.

**Game flow and state.**
- `LobbyController` is the autoload `Scenes/System/LobbyController.tscn`, reached only through `LobbyController.Resolve(this)` (no scene contains it, so none can wire it). It owns `LobbyState`, saved by `LobbySaveService` as JSON to `user://g3mm4_lobby_slot{N}.json` (atomic replace with `.bak`). It lists cases from `Data/Lobby/LobbyCaseRegistry.tres`, unlocks them via `CaseData.Prerequisites`, and `EnterCase` loads `res://Scenes/Cases/{WorldSceneName}.tscn`. A missing file is refused with `GD.PushError`; there is no build scene list.
- Each case scene has a `CaseController`. Its consumers get it through an `[Export] CaseController` wired in the `.tscn`, read via `CaseController.Resolve(this, CaseController)`. With `PersistAcrossScenes` it reparents under the tree root, so Case01's Room 404 scene shares it: that scene cannot wire it, and it and Case01Test reloaded from it (whose own controller is a discarded copy) are the only designed users of `Resolve`'s fallback. It advances through `CaseData.Objectives`, owns a `RuneShardInventory` (plain Core object) and raises C# events (`ShardDiscovered`, `NpcInterrogated`, `ObjectiveChanged`, `CaseCompleted`…) that scene nodes subscribe to:
  - `CaseInterestObject2D` (Area2D, an instance of `Scenes/Cases/Parts/InterestObject.tscn`), clicked through `CaseInterestInput2D` (which sees every object through the `case_interest_objects` group): `DiscoverShard`, then the inspection card streams Marius's comment via `DetectiveNarratorRequest`.
  - `CaseGuardInterrogationTarget2D`: opens `InterrogationGameUI` for an `NPCProfile`.
  - `CaseInterrogationBinder`: on victory, marks the NPC interrogated and advances an `InterrogateNpc` objective.
  - `CaseDecisionPanel` (`Scenes/UI/CaseDecisionPanel.tscn`) shows on `MakeDecision` and calls `CaseDecisionRunner.PickEnding`.
  - `LobbyReturnBridge`: reports completion and shards, returns to `Scenes/Lobby.tscn` and frees a persisted case controller.
- Interrogation: `InterrogationPromptBuilder` combines the NPC profile, case context, discovered shards and the last 6 turns; `GenerateStructuredAsync<InterrogationResponse>` returns `npc_dialogue`, `tension_level` in [-1, 1] (drives the cooperation bar) and `grammar_feedback`, which passes through `InterrogationGrammarFilter`. The Eidolon-404 / Room 404 arc lives only in `EidolonNarrativeDirectives`.

**Speech (`Core/Speech`, `Game/Speech`).** The autoload `Scenes/System/SpeechService.tscn` (`SpeechService.Resolve(this)`) reads English world text aloud with **Flite**, synthesized in the game off the main thread (`libg3mm4_flite`, built by `godot/Tools/Flite/build_flite.sh` for linux-x86_64 and android-arm64, not committed) and played on its `VoicePlayer` through the speaker's audio bus, whose effects live in `godot/default_bus_layout.tres`. Where the library is missing (Windows, macOS, an unbuilt checkout) it falls back to the OS voices (`DisplayServer.Tts*`, `audio/general/text_to_speech=true`); the choice is `SpeechEngineChoice` in Core. Only English voices, else unavailable and no buttons. `TranslatableTextBinder` puts a «Escuchar» `SpeakTextButton` (`Scenes/UI/SpeakButton.tscn`) next to each «Traducir», with the same `player_language` rule; the decoder's signal has a fixed one, allowed only for EN→ES. Each speaker has a `VoiceProfile` (`Data/Speech/`: Flite voice, pitch in Hz, duration stretch and bus; OS voice ids, pitch and rate for the fallback; `NPCProfile.Voice`, G3MM4's wired in the interrogation and inspection UIs, `DefaultVoice.tres` for unattributed text), tagged on the label with `SpeakerVoice` by whoever fills it. Never auto-reads. Platform notes and what is unverified: `documentacion/Systems/speech.md`.

**UI.** Real `Control` scenes with descriptively named nodes, plus the shared theme `UI/G3MM4Theme.tres` (Rajdhani body, Cinzel via the `TitleLabel`/`HeaderLabel`/`DisplayButton` variations). Auto-sized text is `AutoSizeLabel`/`AutoSizeRichText`, nine-slice sprites `SlicedImage`, button state tinting `ButtonColorTint`. Input is `InputMap` actions (`pointer_press`, `ui_cancel`, `translation_new_puzzle`, `debug_toggle_case_panel` = F2).

**World.** Distances are pixels, Y down; one world unit is 100 px (`CameraFollow2D.OrthographicSize` and sprite scales count in it). Physics bodies are never scaled (the scale lives on a `Rig` child); physics interpolation is on project-wide. Details in `documentacion/CONTRIBUTING.md`, «Convenciones del motor».

## Team rules (mandatory; full text in `documentacion/AGENTS-godot-base.md` and `documentacion/CONTRIBUTING.md`)

- **Content is data.** New content is a new `.tres` of a `[GlobalClass]` Resource, not a new `if`/`switch` branch. Designer-tunable values are `[Export]` properties.
- **UI is real nodes in `.tscn` scenes** with descriptive names a non-programmer can find and edit. Never build UI from code at runtime; dynamic lists instance a template scene.
- **About 200 lines max per script.** Split by responsibility (`partial` files: `.Exports.cs`, `.Wiring.cs`, `.View.cs`). Check after every edit that grows a file: `find godot/Game godot/Core -name '*.cs' | xargs wc -l | sort -rn | head`.
- **Comments explain *why* only.** No development logging; `GD.PushError`/`GD.PushWarning` are for real failure paths.
- **Input through `InputMap` actions** in `_UnhandledInput`/`_GuiInput`, never polling raw keys. A panel that must block world clicks needs `mouse_filter = Stop`.
- **Scene safety.** Never open or save scenes or resources as a courtesy, only when the task requires it. An editor save rewrites the whole `.tscn`.
- **Update docs in the same turn.** Changing a documented system means updating its `documentacion/Systems/<system>.md`; new systems start from `documentacion/_templates/system.md`. Link related docs with `[[doc-name]]` wikilinks so the folder reads as a graph in Obsidian, not a flat list. Non-trivial bugs get a `> [!bug]` post-mortem covering root cause, fix, and what was and wasn't verified.
- **Say what was verified.** Tests, build, headless runs, flow tests, screenshots; and what was not (Android, touch).
- **Language split (GDD §3).**
  - UI in the player's language (Spanish) joins the Godot group `player_language` on its root, so `TranslatableTextBinder` puts no «Traducir» button on it.
  - G3MM4's internal UI is Spanish: menus, inventory, system logs, thoughts, detective comms.
  - World text is English: NPC dialogue, signage, terminals.
  - Docs are Spanish. Code, identifiers, comments and commit messages are English. Commits use conventional style, e.g. `feat(lobby): …`, `fix(cases): …`.
- **Git: one branch per change, never commit on `main`.** Branch from `origin/main` (`git fetch origin && git switch -c feat/x --no-track origin/main`, works in a worktree) as `feat/`, `fix/`, `docs/`, `refactor/`, `chore/` or `test/` + a short slug; unrelated fixes get their own branch. Small commits that each build and pass tests (so any one cherry-picks cleanly), with their test and doc. Rebase on `origin/main` (after a rebase, `git push --force-with-lease` to your own PR branch only), open a PR (`gh pr create`), get an independent review, then `gh pr merge <n> --squash` (GitHub deletes the remote branch; delete the local one and the worktree): every feature lands on `main` as one commit, easy to cherry-pick or revert. Agents work in their own worktree and branch. Regenerate `eventos.md` instead of resolving conflicts in it. Avoid two branches editing the same `.tscn`. Never reuse a merged branch. Tag every APK build with the preset's `version/name`; backport with `git cherry-pick -x`. Full text: `documentacion/CONTRIBUTING.md`, «Flujo de git».

## Godot rules and learned anti-patterns (details in `documentacion/CONTRIBUTING.md`)

- **Lifecycle.** Connect signals and C# events in `_EnterTree`, disconnect in `_ExitTree`. One-time setup stays in `_Ready`. Handlers connected in `_Ready` are lost after a reparent, which the case-controller persistence relies on.
- **`IsInstanceValid(this)` after every `await`** and in every streaming callback: the node may have been freed while the request ran.
- **`ButtonColorTint.SetImageColor(graphic, c)`** to recolor a graphic under a tinted button. A direct `SelfModulate` write is lost on the next hover.
- **Global vs local.** World-space logic reads and writes `GlobalPosition` together; never read global and write local.
- **Layout-dependent geometry** (pivots, base positions) is captured on `Resized` or after the first layout, not in `_Ready`.
- **Physics interpolation.** Nodes moved in `_Process` set `PhysicsInterpolationMode = Off` (a `Camera2D` in its constructor); code that teleports a body calls `ResetPhysicsInterpolation()`.
- **Lambda unsubscribe.** `event -= (a, b) => Handler(a, b, captured)` is a no-op and leaks the handler. Cache the delegate and unsubscribe it before resubscribing, or use method groups.
- **UI on persistent nodes.** Never put scene UI on the `LobbyController` autoload or a persisted `CaseController`. Keep persistent state separate from scene-local UI (`LobbyUI` on the Lobby canvas, which reaches it through `LobbyController.Resolve`).
- **Dependencies are exported and wired.** A node that uses the case has `[Export] public CaseController CaseController` set by a `NodePath` in the scene (for nodes inside an instanced UI scene, as an override in the case scene, and that instance needs `[editable path="…"]` or an editor save drops the override). The only lookups are `CaseController.Resolve(this, exported)`, `LobbyController.Resolve(this)`, `OnDeviceModel.Resolve(this)`, `SpeechService.Resolve(this)` and `InferenceEngineBase.Find(this, exported)`; `Active` is private, and `Diagnostics/` drivers use `RunningForDiagnostics` (grep it: only `Diagnostics/` may). `CaseController.Resolve` falls back to the running case only for Room 404 and Case01Test reloaded from it (both share Case01's persisted controller); anywhere else an unwired node logs `has no CaseController wired` once and counts in `UnwiredWarnings`, which the flow tests assert is 0: wire it, don't silence it. Details in `documentacion/Systems/cases.md`.
- **No tree searches for collaborators.** Every other dependency (inspection UI, interrogation UI, gate, decoder…) is an `[Export]` wired in the scene and checked with `RequiredWire.Check(this, X, nameof(X))`, which warns `has no X wired` once; `RequiredWire.Warnings` must stay 0 in the flow tests. No `SceneQuery`, `GetFirstNodeInGroup` or parent walks as fallbacks (a component may still default to its own parent or children, e.g. `ButtonColorTint.Button`; the accepted ones are listed in `documentacion/Systems/cases.md`, «Búsquedas que quedan»). Where seeing every node of a kind is the design (interest objects, guards), the nodes join a group in `_EnterTree` and are read with `SceneGroup.Members<T>`.
- **Instanced scenes and editor saves.** Overrides on nodes inside an instance need `[editable path="…"]` at every nesting level. A scene that gets instanced stores `anchors_preset` (right after `layout_mode`; `0` too, since the class default is `-1`) in its anchored Controls, or an editor save of the parent writes the preset as an override that resets their offsets on reload. A preset also sets `grow_*`: pin `grow_*` only with a non-default value (`0` or `2`); a `grow_* = 1` the preset would change is dropped by the next editor save. Repeated world pieces are templates: `Scenes/Cases/Parts/InterestObject.tscn` and `GuardTarget.tscn`, instanced with editable children (`documentacion/CONTRIBUTING.md`).
- **Handlers of events from persistent singletons** check `IsInstanceValid` on every node they touch. One exception stops every later handler, including the return to the Lobby.
- **Null references in exported arrays.** A `null` entry in a reference array (e.g. `Prerequisites`) must fail the gate, never be skipped. `ValidateData` reports them.
- **No `GetChildren()`.** Use `NodeChildren.Of(node)`, and dispose the `Godot.Collections` that engine calls return (`IntersectPoint`…). An undisposed one is freed by a .NET finalizer, which can run after the engine shut down and crash the process at exit (`documentacion/Systems/cases.md`, «Post-mortems»).
- **Atomic saves.** Write to a temp file and replace (`LobbySaveStore`); never delete then move.

## Tools

- Character animations (walk, idle) are painted with Wan 2.2 Animate: `Tools/WanAnimate/README.md` (the `animar-personaje` skill). `Tools/WanAnimate/rehacer_caminar.sh` rebuilds G3MM4's installed walk from inputs kept in the repo. `wananimate.py instalar-hoja` copies a sheet into `godot/Art/...` and rebuilds its animation in the SpriteFrames `.tres` named in the `anim.toml` (README, «Instalar en Godot»).
- Fonts: Cinzel (titles, short button labels) and Rajdhani (everything read) in `godot/Fonts/`, applied through the theme.
