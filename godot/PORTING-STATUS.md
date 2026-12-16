# Porting status

One row per Unity item. Fill `Godot` with the path that replaces it, or `—` plus the reason in `Notes`. Status: `todo`, `done`, `n/a`.

## Runtime scripts

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/G3MM4/Gameplay/Cases/Data/CaseData.cs` | `godot/Game/Cases/Data/CaseData.cs`, `CaseObjectiveData.cs`, `CaseEndingData.cs`; Core `Cases/ICaseData.cs`, `CaseObjective.cs`, `CaseEnding.cs`, `CaseDifficulty.cs`, `CaseObjectiveType.cs`, `CaseBriefing.cs` | done | Nested structs are Core value structs, stored as sub-resources. `Prerequisites` has no default array on purpose (a self-typed default leaks the script at exit). `ICaseData.Objectives`/`Endings` keep their converted arrays until the exported array holds different entries (field edits to an entry after the first read are not seen). |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseController.cs` | `Game/Cases/CaseController.cs` | done | Node; same events, methods and static `Active` (falls back to a tree search). `PersistAcrossScenes` moves it under the tree root (deferred, from `_Ready`) instead of DontDestroyOnLoad; a second persistent controller frees itself. `Inventory` is a plain Core object it owns, not a sibling component. Destroy-time cleanup on predelete so the move does not clear `Active`. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseDecisionRunner.cs` | `Game/Cases/CaseDecisionRunner.cs` | done |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseGuardInterrogationTarget2D.cs` | `Game/Cases/CaseGuardInterrogationTarget2D.cs` | done | Now an `Area2D`: hover follows the viewport mouse, the press is an unhandled input event (a click a Control took never reaches it), as `CaseInterestInput2D`. Point query on its own shapes replaces `Collider2D.OverlapPoint`. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseInterestInput2D.cs` | `Game/Cases/CaseInterestInput2D.cs` | done | Hover from the viewport mouse position, press from `_UnhandledInput` (`pointer_press`), so clicks a Control took never scan; with `IgnoreClicksOverUi` off the press is read in `_Input`, so objects under UI scan as in Unity. On touch, hover lasts only while a finger is down (Unity had no pointer otherwise; Godot's emulated mouse stays at the last tap). Interest mask = physics layer bits. `_camera` dropped (canvas transform). |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseInterestObject2D.cs` | `Game/Cases/CaseInterestObject2D.cs` | done | Area2D; hit area = its CollisionShape2D children (point query). `_displayName` → `DisplayNameRaw`. Unity's OnMouseEnter/Exit/Down are not ported: with Input System only they never fired. OnValidate warning moved to `_Ready`. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseInterestSpriteHighlighter.cs` | `Game/Cases/CaseInterestSpriteHighlighter.cs` | done | Built on `SpriteTintCache` (SelfModulate of Sprite2D/AnimatedSprite2D); `FirstSprite` is a Texture2D. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseInterestTextBuilder.cs` | `Core/Cases/CaseInterestTextBuilder.cs` | done | Takes `IRuneShard`/`IPromptAsset`; the override renders `BuildRaw()` like Unity's `Render(PromptAsset, …)`. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseInterrogationBinder.cs` | `Game/Cases/CaseInterrogationBinder.cs` | done | Subscribes in `_EnterTree`; re-resolves `CaseController.Active` on success because the UI can outlive the case scene. In `Scenes/System/InferenceEngine.tscn`. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseReconstructionBinder.cs` | — | todo | Deferred: `ReconstructionGameUI` is not ported yet (concurrent Reconstruction port); coding against it would break the build. ~110 lines, straight port once it exists. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseRelevantObjectGate.cs` | `Game/Cases/CaseRelevantObjectGate.cs` | done | Scans the scene for useful objects one deferred call after entering the tree (all objects ready). |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseRuntimeState.cs` | `Core/Cases/CaseRuntimeState.cs` | done | Engine-free over `ICaseData`/`IRuneShard`/`INpcProfile`. Tests: `Tests/Cases/CaseRuntimeStateTests.cs` (new). |
| `Assets/G3MM4/Gameplay/Cases/Runtime/RuneShardInventory.cs` | `Core/Cases/RuneShardInventory.cs` | done | Plain class owned by `CaseController` (was a MonoBehaviour holding no scene state); event is `Action<IRuneShard>`. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/CaseDebugPanel.cs` | `Game/Cases/UI/CaseDebugPanel.cs` + `Scenes/UI/CaseDebugPanel.tscn`, `Scenes/UI/CaseDebugRow.tscn` | done | OnGUI → real nodes, refreshed from the controller's events; one `CaseDebugRow` per shard/NPC/ending. F2 is the `debug_toggle_case_panel` InputMap action. Look is not IMGUI's. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/CaseDecisionPanelVisibility.cs` | `Game/Cases/UI/CaseDecisionPanelVisibility.cs` | done | Toggles `Visible`. **Deliberate fix, see `Case02TestSceneUI`**: in Unity the builders put it on the panel and deactivated it, so OnEnable never ran and the panel could never appear; a hidden Godot node keeps listening. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/CaseInterestInspectionUI.cs` | `Game/Cases/UI/CaseInterestInspectionUI.cs` + `Scenes/UI/CaseInterestInspectionUI.tscn` | done | CanvasLayer (layer 240 = sortingOrder). Verified live: scan → shard → Marius streamed (screenshot). `Hide()` shadows `CanvasLayer.Hide` (name kept for callers): call it through this type. The request is cancelled on free (Unity's OnDestroy); leaving the tree only stops the typing sound (OnDisable). |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/CaseObjectiveBannerUpdater.cs` | `Game/Cases/UI/CaseObjectiveBannerUpdater.cs` (in `Scenes/UI/CaseHUD.tscn`) | done | Label is a RichTextLabel; the HUD's formats are the Unity strings with TMP tags rewritten as BBCode. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/DetectiveNarratorRequest.cs` | `Game/Cases/UI/DetectiveNarratorRequest.cs` | done | Targets a `Label`. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/Room404DecisionFlow.cs` | `Game/Cases/UI/Room404DecisionFlow.cs` | done | Reads `ICaseData` (data or runtime case). Unity's unused `Subscribe`/`Unsubscribe` (the controller wires the buttons itself) are dropped. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/Room404EidolonSession.cs` | `Game/Cases/UI/Room404EidolonSession.cs` | done | `Resolve` takes the `SceneTree` for the UI lookup (`SceneQuery.FindAll`). |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/Room404EntranceButton.cs` | `Game/Cases/UI/Room404EntranceButton.cs` + `Scenes/UI/Room404EntranceButton.tscn` | done | Loads `TargetScenePath` (`res://Scenes/Test/Case01Room404.tscn`, not ported yet) with `ChangeSceneToFile` instead of a scene name. Subscribes to the UI whenever it resolves one, since it may appear late. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/Room404SceneController.cs` | `Game/Cases/UI/Room404SceneController.cs` + `Scenes/UI/Room404UI.tscn` | done | Return goes to `ReturnScenePath` (`res://Scenes/Test/Case01Test.tscn`, not ported yet); while that file is missing it hides the solution panel, Unity's non-play-mode branch. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/Room404TextBuilder.cs` | `Core/Cases/Room404TextBuilder.cs` | done | Takes `CaseRuntimeState` + `RuneShardInventory` instead of the controller. Tests: `Tests/Cases/Room404TextBuilderTests.cs` (new). |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/Room404UnlockGate.cs` | `Core/Cases/Room404UnlockGate.cs` | done | `IsUnlocked(CaseRuntimeState, bool)` instead of the controller, so it is now tested too. |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/TypingAudioLoop.cs` | `Game/Cases/UI/TypingAudioLoop.cs` | done | AudioStreamPlayer. Unity set `AudioSource.loop`; Godot's loop flag lives on the shared stream, so the typing clip is imported with `loop=true` (it looped everywhere Unity used it: the inspection prefab and `Lobby.unity`). |
| `Assets/G3MM4/Gameplay/Chat/Runtime/GemmaChatBootstrap.cs` | `Game/Chat/GemmaChatBootstrap.cs` + `Scenes/Test/GemmaChatTest.tscn` | done | Instances `Scenes/UI/GemmaChat.tscn` and sets typed properties instead of `SetPrivateField`. |
| `Assets/G3MM4/Gameplay/Chat/Runtime/GemmaChatManager.cs` | `Game/Chat/GemmaChatManager.cs` | done | Verified a send → streamed answer round trip with a screenshot. |
| `Assets/G3MM4/Gameplay/Chat/Runtime/GemmaChatUI.cs` | `Game/Chat/GemmaChatUI.cs` + `Scenes/UI/GemmaChat.tscn` + `Scenes/UI/ChatMessageBubble.tscn` | done | UI built in the scene instead of from code; same colors, texts and sizes (no bold button font). `Game/Chat/ChatCanvasScaler.cs` on `GemmaChatCanvas` replaces the CanvasScaler (1080 reference width, match width); checked by screenshot at 1920x1080 (1.78×) and 540x960 (0.5×). |
| `Assets/G3MM4/Gameplay/Detective/Data/DetectiveCommunicatorConfig.cs` | `godot/Game/Detective/Data/DetectiveCommunicatorConfig.cs`; Core `Detective/IDetectiveCommunicatorConfig.cs`, `DetectiveCommunicatorDefaults.cs` | done | Stored fields are `HintsPerCaseRaw`/`PersonaRaw`; `HintsPerCase`/`Persona` apply the Unity clamp and fallback. |
| `Assets/G3MM4/Gameplay/Detective/Data/DetectiveQuestionKind.cs` | `godot/Core/Detective/DetectiveQuestionKind.cs` | done |  |
| `Assets/G3MM4/Gameplay/Detective/Data/DetectiveQuickQuestion.cs` | `godot/Core/Detective/DetectiveQuickQuestion.cs`, `godot/Game/Detective/Data/DetectiveQuickQuestionData.cs` | done | Core value struct; the resource stores one. |
| `Assets/G3MM4/Gameplay/Detective/Runtime/DetectiveContextCollector.cs` | `Core/Detective/DetectiveContextCollector.cs` | done | Takes case data, state, inventory and config instead of the controller. Tests: `Tests/Detective/DetectiveContextCollectorTests.cs` (new). |
| `Assets/G3MM4/Gameplay/Detective/Runtime/DetectiveHintBudget.cs` | `Core/Detective/DetectiveHintBudget.cs` | done |  |
| `Assets/G3MM4/Gameplay/Detective/Runtime/DetectivePromptBuilder.cs` | `Core/Detective/DetectivePromptBuilder.cs` | done | Byte-identical prompt text. |
| `Assets/G3MM4/Gameplay/Detective/Runtime/DetectivePromptContext.cs` | `Core/Detective/DetectivePromptContext.cs` | done |  |
| `Assets/G3MM4/Gameplay/Detective/Runtime/UI/DetectiveCommunicatorUI.cs` | `Game/Detective/UI/DetectiveCommunicatorUI.cs` (+ `.Wiring.cs`) + `Scenes/UI/DetectiveCommunicatorUI.tscn` | done | Start coroutine → deferred async wait for `CaseController.Active`. Input is a LineEdit. Briefing (offline fallback) verified on screen; a live LLM question was not exercised. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/Diagnostics/AndroidApiProbe.cs` | `Game/Inference/Diagnostics/AndroidApiProbe.cs` | done | Reflection runs in the G3MM4LiteRtLm plugin (`classExists`/`classMethods`). Not device-tested. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/Diagnostics/InferenceProbeReport.cs` | `Core/Inference/Diagnostics/InferenceProbeReport.cs` | done |  |
| `Assets/G3MM4/Gameplay/Inference/Runtime/Diagnostics/InferenceSmokeTest.cs` | `Game/Inference/Diagnostics/InferenceSmokeTest.cs` + `Scenes/Test/AndroidInferenceTest.tscn` | done | OnGUI replaced by real Control nodes. Desktop run verified against Ollama (3/3); not device-tested. Memory via the plugin's `processPssKb`. Headless live check: `Game/Inference/Diagnostics/InferenceSmokeRunner.cs` + `Scenes/Test/InferenceSmoke.tscn`. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/GemmaEngine.cs` | `Game/Inference/GemmaEngine.cs` + `Scenes/System/GemmaEngine.tscn` | done | Ollama off-device; on Android (`OS.HasFeature("android")`) an `OnDeviceEngineCore` over the G3MM4LiteRtLm plugin. Android path compiles but is not device-tested. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/IInferenceEngine.cs` | `Core/Inference/IInferenceEngine.cs` | done | Same members and signatures. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/InferenceConfig.cs` | `Core/Inference/InferenceConfig.cs` | done | Struct + enums unchanged. Nodes export its fields one by one (Godot cannot export a struct). |
| `Assets/G3MM4/Gameplay/Inference/Runtime/InferenceEngineBase.cs` | `Core/Inference/InferenceEngineCore.cs` + `Game/Inference/InferenceEngineBase.cs` | done | Logic in the engine-free core (tested); the node holds the exports (setters reach the live core), forwards `IInferenceEngine` (its `Dispose` only unloads, as in Unity) and adds `Active`/`Find` (`Active` falls back to the previous engine still in the tree). Unloads on free, not on exit tree, so reparenting keeps the model. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/LiteRtLmClient.cs` | `Game/Inference/AndroidLlmPluginClient.cs` + `android/plugins/litertlm/…/LiteRtLmPlugin.kt` | done | Godot v2 Android plugin; compiles with Gradle 8.11 against litertlm-android 0.18.0 and godot 4.8.0. One native model per plugin, so one on-device engine loaded at a time (Unity: one bridge per engine). Not device-tested. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/MediaPipeEngine.cs` | `Game/Inference/MediaPipeEngine.cs` + `android/plugins/mediapipe/…/MediaPipePlugin.kt` | done | Optional plugin, packed only when its AAR is built and the Android preset ticks `g3mm4/include_mediapipe`. Pins tasks-genai 0.10.24 at compile time instead of Unity's by-name JNI fallbacks. Not device-tested. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/MediaPipeJni.cs` | `Game/Inference/AndroidLlmPluginClient.cs`, `Core/Inference/AndroidRuntime.cs` | done | JNI helpers are unneeded with a Kotlin plugin; class names and settings moved to `AndroidRuntime`. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/OllamaEngine.cs` | `Core/Inference/OllamaEngineCore.cs` + `Game/Inference/OllamaEngine.cs` | done | HTTP, NDJSON streaming, `format` schema and fallback ported as-is; verified live (InferenceSmoke). |
| `Assets/G3MM4/Gameplay/Inference/Runtime/OllamaErrors.cs` | `Core/Inference/OllamaErrors.cs` | done |  |
| `Assets/G3MM4/Gameplay/Inference/Runtime/OllamaJson.cs` | `Core/Inference/OllamaJson.cs` | done | Byte-identical logic. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/OllamaRequestBuilder.cs` | `Core/Inference/OllamaRequestBuilder.cs` | done | Body locked by `OllamaRequestBuilderTests`. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/StreamingAssetsResolver.cs` | `Game/Inference/ModelPathResolver.cs` | done | On Android the external files folder first (Unity's persistentDataPath, where the device guide `adb push`es the model), then user://, then res:// on disk in the editor, else copies res:// (APK/PCK) to user:// on a worker thread. Export filter must include `*.task, *.litertlm` if a model is bundled. Device steps: `documentacion/Systems/android-device-test.md`, «En el port a Godot». |
| `Assets/G3MM4/Gameplay/Inference/Runtime/StreamingCallbackCoordinator.cs` | `Core/Inference/StreamingCallbackCoordinator.cs` | done | Posts to the captured Godot SynchronizationContext; runs inline when there is none (tests). |
| `Assets/G3MM4/Gameplay/Inference/Runtime/StructuredOutputRetryLoop.cs` | `Core/Inference/StructuredOutputRetryLoop.cs` | done | JsonUtility → `LenientJson` (see PORTING.md, Inference access). |
| `Assets/G3MM4/Gameplay/Inference/Runtime/StubEngine.cs` | `Core/Inference/StubEngineCore.cs` + `Game/Inference/StubEngine.cs` | done | Same canned texts and delays; dev logs dropped. |
| `Assets/G3MM4/Gameplay/Interrogation/Data/HelpToken.cs` | `godot/Game/Interrogation/Data/HelpToken.cs`; Core `Interrogation/IHelpToken.cs`, `HelpTokenType.cs` | done |  |
| `Assets/G3MM4/Gameplay/Interrogation/Data/InterrogationDifficulty.cs` | `godot/Core/Interrogation/InterrogationDifficulty.cs` | done |  |
| `Assets/G3MM4/Gameplay/Interrogation/Data/NPCProfile.cs` | `godot/Game/Interrogation/Data/NPCProfile.cs`; Core `Interrogation/INpcProfile.cs`, `NPCRole.cs`, `NPCDisposition.cs`, `NpcSystemPrompt.cs` | done | `_systemPrompt` is stored as `LegacySystemPrompt`, so `SystemPrompt` keeps Unity's meaning (resolved prompt). Portrait is a `Texture2D` on the resource only. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/EidolonNarrativeDirectives.cs` | `Core/Interrogation/EidolonNarrativeDirectives.cs` | done | Text verbatim. Tests: `Tests/Interrogation/EidolonQuestionClassifierTests.cs`. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationAssistParser.cs` | `Core/Interrogation/InterrogationAssistParser.cs` | done |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationAssistPromptBuilder.cs` | `Core/Interrogation/InterrogationAssistPromptBuilder.cs` | done | Override slot is `IPromptAsset`. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationAssistRequester.cs` | `Core/Interrogation/InterrogationAssistRequester.cs` | done | Tested with a fake engine (`InterrogationSessionAndAssistTests`). |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationDifficultySession.cs` | `Core/Interrogation/InterrogationDifficultySession.cs` | done | `Clear()` replaces the `RuntimeInitializeOnLoadMethod` reset. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationGrammarFilter.cs` | `Core/Interrogation/InterrogationGrammarFilter.cs` | done |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationLoadoutContext.cs` | `Core/Interrogation/InterrogationLoadoutContext.cs` | done |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationLoadoutEffects.cs` | `Core/Interrogation/InterrogationLoadoutEffects.cs` | done |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationPromptBuilder.cs` | `Core/Interrogation/InterrogationPromptBuilder.cs` | done | `AppendLine` spelled `'\n'` (Unity on Linux/Android). Golden tests: `Tests/Interrogation/InterrogationPromptGoldenTests.cs` (expected text derived by hand from the Unity source; no Editor was available to capture it). |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationResponse.cs` | `Core/Interrogation/InterrogationResponse.cs` | done | Schema verbatim. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationSessionResetter.cs` | `Core/Interrogation/InterrogationSessionResetter.cs` | done | Warning sink is an `Action<string>`. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationTest.cs` | `Game/Interrogation/Diagnostics/InterrogationTest.cs` | done | Key press via `_UnhandledInput` instead of polling. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationTurnContext.cs` | `Core/Interrogation/InterrogationTurnContext.cs` | done | Carries `ICaseData`, `CaseRuntimeState` and `RuneShardInventory` instead of the `CaseController`. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationWordBankText.cs` | `Core/Interrogation/InterrogationWordBankText.cs` | done |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/ChatBubble.cs` | `Game/Interrogation/UI/ChatBubble.cs` + `Scenes/UI/ChatBubble.tscn` | done | Root `PanelContainer`; background colour is its self-modulate. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/HelpTokenTile.cs` | `Game/Interrogation/UI/HelpTokenTile.cs` + `Scenes/UI/HelpTokenTile.tscn` | done | The tile is the `Button`. Also used for the word bank. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/InterrogationAssistController.cs` | `Game/Interrogation/UI/InterrogationAssistController.cs` (+ `.Fetch.cs`) | done | OnEnable/OnDisable follow the node becoming visible in the tree. Easy/Medium not run live. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/InterrogationChatView.cs` | `Game/Interrogation/UI/InterrogationChatView.cs` | done | Scroll-to-bottom waits for the scroll bar range instead of the next frame. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/InterrogationCooperationBar.cs` | `Game/Interrogation/UI/InterrogationCooperationBar.cs` + `CooperationSlider.cs` | done | `CooperationSlider` stands in for the uGUI Slider (fill and handle anchors). |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/InterrogationGameUI.cs` | `Game/Interrogation/UI/InterrogationGameUI.cs` (+ `.Turn.cs`, `.Wiring.cs`) | done | Root `CanvasLayer` of `Scenes/UI/InterrogationUI.tscn`; `UiRoot` is its `Canvas` control. `LineEdit` replaces TMP_InputField (Enter = `text_submitted`; read-only folds into `Editable`). Live check: `Scenes/Test/InterrogationLiveCheck.tscn`. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/InterrogationHackButton.cs` | `Game/Interrogation/UI/InterrogationHackButton.cs` | done | Finds the decoder through group `translation_game_ui`. Not exercised live end to end. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/InterrogationStatusPresenter.cs` | `Game/Interrogation/UI/InterrogationStatusPresenter.cs` | done | Text in `Core/Interrogation/InterrogationStatusText.cs` (tested). |
| `Assets/G3MM4/Gameplay/Lobby/Data/CaseAvailability.cs` | `godot/Core/Lobby/CaseAvailability.cs` | done |  |
| `Assets/G3MM4/Gameplay/Lobby/Data/LobbyCaseRegistry.cs` | `godot/Game/Lobby/Data/LobbyCaseRegistry.cs`, `LobbyCaseEntryData.cs`; Core `Lobby/ILobbyCaseRegistry.cs`, `LobbyCaseEntry.cs`, `LobbyCaseRules.cs` | done | Logic in `LobbyCaseRules` (extension methods); the resource keeps the Unity instance methods. A null prerequisite still fails the gate. |
| `Assets/G3MM4/Gameplay/Lobby/Data/LobbyState.cs` | `godot/Core/Lobby/LobbyState.cs`, `LobbyStateJson.cs` | done | Same field names and JSON schema. `LobbyStateJson` also holds `MigrateIfNeeded` from `LobbySaveService` (the file IO stays with the Lobby port). |
| `Assets/G3MM4/Gameplay/Lobby/Data/MariusLineSet.cs` | `godot/Game/Lobby/Data/MariusLineSet.cs`; Core `Lobby/IMariusLineSet.cs` | done |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/LobbyController.cs` | `Game/Lobby/LobbyController.cs` + autoload `Scenes/System/LobbyController.tscn`; Core `Lobby/LobbyCaseScenes.cs` | done | Autoload named `LobbyController` (so not a `[GlobalClass]`), keeps `Active`; `_persistAcrossScenes` dropped (an autoload always persists). Scene name → path: `WorldSceneName` (or `{0}Test` on the case id) through `CaseScenePathFormat` = `res://Scenes/Cases/{0}.tscn`, so `Case01Test` → `res://Scenes/Cases/Case01Test.tscn`. A missing file gives `GD.PushError` and `false`, nothing saved. `CaseEntered` fires before `ChangeSceneToPacked`, because Godot removes the outgoing scene at once (Unity loaded a frame later). **Deferred:** `InterrogationDifficultySession.Set(State.interrogationDifficulty)` in `EnterCase`, waiting for the Interrogation port to add that type. Added `UseSaveSlot(int)` for diagnostics. Unity's no-op `translationPuzzlesSolved += 0` dropped; nothing calls `ReportTranslationPuzzleSolved` in Unity either. |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/LobbyLoadoutController.cs` | `Game/Lobby/LobbyLoadoutController.cs` (node `LobbyLoadoutController` in `Scenes/Lobby.tscn`) | done | Polls `_Process` until the autoload exists instead of a coroutine. |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/LobbyReturnBridge.cs` | `Game/Lobby/LobbyReturnBridge.cs` | done | `_lobbySceneName` "Lobby" → `LobbyScenePath` `res://Scenes/Lobby.tscn`. Delay with a SceneTreeTimer. Unity quirk kept: a case's persistent `CaseController` (moved under the root) is not freed on the return, so the next case's persistent controller frees itself; worth fixing in the Cases port of the case scenes. |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/LobbySaveService.cs` | `Game/Lobby/LobbySaveService.cs`; Core `Lobby/LobbySaveStore.cs` | done | Same file names (`g3mm4_lobby_slot{N}.json`) and schema under `user://`; atomic `File.Replace` (rename on Unix) with `.bak`, corrupted file kept as `.corrupted`. File handling in Core with tests (`LobbySaveStoreTests`). |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/MariusGreetingPicker.cs` | `Core/Lobby/MariusGreetingPicker.cs` | done | Also holds the save → situation and situation → line pool parts of `MariusGreeting.PickLine`. |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/CaseSelectionButton.cs` | `Game/Lobby/UI/CaseSelectionButton.cs` + `Scenes/UI/Lobby/CaseSelectionButton.tscn`; Core `Lobby/LobbyCaseFileText.cs` | done | Root `Button`; Unity's root Image is the `Plate` child (dimmed via `SelfModulate`). Texts in Core. |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/DifficultySelector.cs` | `Game/Lobby/UI/DifficultySelector.cs` (node in `DifficultyPanel`) | done | Sprite swap = the `SlicedImage` region/border of the gold or cyan Botones frame. |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/LobbyCaseFileView.cs` | `Game/Lobby/UI/LobbyCaseFileView.cs` (node in `BriefingPanel`) | done | Briefing is a RichTextLabel (`AutoSizeRichText`) so the teaser keeps its italics; the briefing text is BBCode-escaped. |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/LobbyEnterTransition.cs` | `Game/Lobby/UI/LobbyEnterTransition.cs` (on `EnterTransition`) | done | CanvasGroup alpha → the overlay's `Modulate`; blocksRaycasts → mouse filter. Music volume faded in linear terms through `VolumeDb`. |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/LobbyLoadoutPanel.cs` | `Game/Lobby/UI/LobbyLoadoutPanel.cs` (node in `LobbyCanvas`) | done | Rows instanced from `Scenes/UI/Lobby/ShardLoadoutRow.tscn` into a GridContainer inside a ScrollContainer. |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/LobbyStatsPanel.cs` | `Game/Lobby/UI/LobbyStatsPanel.cs`, `LobbyStatRow.cs`; Core `Lobby/LobbyStats.cs` | done | Unity's one-label "name left, value right" trick (`<line-height=0>`) is two Labels per row (`LobbyStatRow`). Vocabulary bar = ProgressBar. |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/LobbyUI.cs` | `Game/Lobby/UI/LobbyUI.cs` (on `LobbyCanvas`) | done |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/MariusGreeting.cs` | `Game/Lobby/UI/MariusGreeting.cs` (RichTextLabel `Header/MariusLine`) | done | `maxVisibleCharacters` → `VisibleCharacters`; typing loop through `TypingAudioLoop`. |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/ShardLoadoutRow.cs` | `Game/Lobby/UI/ShardLoadoutRow.cs` + `Scenes/UI/Lobby/ShardLoadoutRow.tscn` | done |  |
| `Assets/G3MM4/Gameplay/Player/Runtime/ClickToMoveCharacterController.cs` | `godot/Game/Player/ClickToMoveCharacterController.cs` | done | RigidBody2D; motion in `_IntegrateForces`. Ground = physics layer 9 (same bit 256). `_camera`/`_maxRayDistance` dropped: a point query under the canvas transform replaces the ray. `_isMovingParameter` string → `CharacterAnimator.IsMoving`. Debug target drawn with Debug > Visible Collision Shapes. Unwired `Sprite`/`Animator`/`FootstepAudio` fall back to the first `AnimatedSprite2D`/`CharacterAnimator` below and the first child `AudioStreamPlayer` (Unity's `GetComponentInChildren`). Free2D's `MovePosition` is a velocity that covers the step, so the solver sweeps it. |
| `Assets/G3MM4/Gameplay/Player/Runtime/ClickToMoveMotion.cs` | `godot/Core/Player/ClickToMoveMotion.cs` | done | Engine-free; returns a `MotionStep` the node applies. Tests in `Tests/Player/ClickToMoveMotionTests.cs`. |
| `Assets/G3MM4/Gameplay/Player/Runtime/PointerInputReader.cs` | `godot/Game/Player/PointerInputReader.cs` | done | `pointer_press` InputMap action (left mouse; touch via mouse emulation). Event-based: callers pass their `InputEvent`. `TryGetPointerWithPress(event, …)` is the hover + click read (motion or button events), `GetPointerPosition(viewport)` the per-frame hover position. Over-UI = `_UnhandledInput` or `IsPointerOverUi(viewport)`. Unity counted any raycast-target graphic as UI; `_UnhandledInput` is blocked only by Controls with `mouse_filter` Stop, so ported panels that blocked world clicks need Stop. |
| `Assets/G3MM4/Gameplay/Player/Runtime/SpriteReflection.cs` | `godot/Game/Player/SpriteReflection.cs` | done | Sprite2D copying the source AnimatedSprite2D frame texture and flip, process priority 100 (LateUpdate). |
| `Assets/G3MM4/Gameplay/Prompts/Data/PromptAsset.cs` | `godot/Game/Prompts/Data/PromptAsset.cs`; Core `Prompts/IPromptAsset.cs`, `PromptRawBuilder.cs` | done | `BuildRaw` writes `\n` line ends on every platform (Unity used the OS newline, `\n` on Linux/Android). |
| `Assets/G3MM4/Gameplay/Prompts/Runtime/PromptTemplateRenderer.cs` | `godot/Core/Prompts/PromptTemplateRenderer.cs` | done | Both overloads; the asset one takes `IPromptAsset` (null renders empty). |
| `Assets/G3MM4/Gameplay/Reconstruction/Data/ReconstructionPuzzle.cs` | `godot/Game/Reconstruction/Data/ReconstructionPuzzle.cs`; Core `Reconstruction/IReconstructionPuzzle.cs`, `ReconstructionSentences.cs` | done |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionBankBuilder.cs` | `godot/Core/Reconstruction/ReconstructionBankBuilder.cs` | done | Same seeded `System.Random` algorithm as Mono, so seeds give the same banks. |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionEvaluator.cs` | `godot/Core/Reconstruction/ReconstructionEvaluator.cs` | done |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionFeedbackText.cs` | `godot/Core/Reconstruction/ReconstructionFeedbackText.cs` | done |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionResult.cs` | `godot/Core/Reconstruction/ReconstructionResult.cs` | done |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionTokenizer.cs` | `godot/Core/Reconstruction/ReconstructionTokenizer.cs` | done |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/UI/ReconstructionGameUI.cs` | `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs` | done | CanvasLayer (layer 70) in group `reconstruction_game_ui`. `Open`/events take `IReconstructionPuzzle` (what `CaseObjective` holds); `OpenPuzzle(ReconstructionPuzzle)` is the signal-bindable overload. Close key → `ui_cancel` action. |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/UI/ReconstructionTileBoard.cs` | `godot/Game/Reconstruction/UI/ReconstructionTileBoard.cs` | done | Instances `WordTile.tscn`. |
| `Assets/G3MM4/Gameplay/Shards/Data/RuneShard.cs` | `godot/Game/Shards/Data/RuneShard.cs`; Core `Shards/IRuneShard.cs`, `RuneShardCategory.cs`, `RuneShardRarity.cs`, `RuneShardState.cs` | done |  |
| `Assets/G3MM4/Gameplay/Shards/Data/RuneShardCatalog.cs` | `godot/Game/Shards/Data/RuneShardCatalog.cs`; Core `Shards/IRuneShardCatalog.cs`, `RuneShardLookup.cs` | done |  |
| `Assets/G3MM4/Gameplay/Shards/Data/ShardLoadoutConfig.cs` | `godot/Game/Shards/Data/ShardLoadoutConfig.cs`; Core `Shards/IShardLoadoutConfig.cs` | done | `CreateLoadout()` added with the Shards runtime port. |
| `Assets/G3MM4/Gameplay/Shards/Data/ShardSynergy.cs` | `godot/Core/Shards/ShardSynergy.cs`, `godot/Game/Shards/Data/ShardSynergyData.cs` | done | Core value struct with the same constructors and clamps; the resource stores one. |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardLoadout.cs` | `godot/Core/Shards/ShardLoadout.cs`, `ShardLoadoutFactory.cs` | done | Works on `IRuneShard`. `ShardLoadoutConfig.CreateLoadout()` added (and `IShardLoadoutConfig.CreateLoadout()` extension). |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardLoadoutSession.cs` | `godot/Core/Shards/ShardLoadoutSession.cs` | done | No `RuntimeInitializeOnLoadMethod` reset: Godot has no domain-reload-off mode. |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardLoadoutSnapshot.cs` | `godot/Core/Shards/ShardLoadoutSnapshot.cs` | done |  |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardSynergyEffectText.cs` | `godot/Core/Shards/ShardSynergyEffectText.cs` | done |  |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardSynergyResolver.cs` | `godot/Core/Shards/ShardSynergyResolver.cs` | done |  |
| `Assets/G3MM4/Gameplay/Shared/Runtime/CameraFollow2D.cs` | `godot/Game/Shared/CameraFollow2D.cs` | done | Extends Camera2D. Limits in px (-250/100). Adds `OrthographicSize` (Unity camera size) → zoom. SmoothDamp ported to Core. |
| `Assets/G3MM4/Gameplay/Shared/Runtime/ParallaxLayer2D.cs` | `godot/Game/Shared/ParallaxLayer2D.cs` | done | Extends Sprite2D; adds `PixelsPerUnit` export since scale carries PPU. Math in `Core/Shared/ParallaxMath.cs`. |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/ButtonClickAudio.cs` | `godot/Game/Shared/UI/ButtonClickAudio.cs` | done | Child node of a BaseButton; ready-made `Scenes/UI/ButtonClickAudio.tscn` with the pop clip, 0.8 volume, 0.94–1.06 pitch. |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/ButtonClickAudioBus.cs` | `godot/Game/Shared/UI/ButtonClickAudioBus.cs` | done | AudioStreamPlayer + AudioStreamPolyphonic (PlayOneShot with per-voice volume/pitch); found via static or group `button_click_audio_bus`. |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/CanvasFadeIn.cs` | `godot/Game/Shared/UI/CanvasFadeIn.cs` | done | Full-rect last child of the screen root: fades the parent Modulate and blocks clicks until done (no CanvasGroup in Godot). |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/SpriteTintCache.cs` | `godot/Game/Shared/UI/SpriteTintCache.cs` | done | SpriteRenderer.color → SelfModulate on Sprite2D/AnimatedSprite2D under the host (host included). |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/UIAmbientMotes.cs` | `godot/Game/Shared/UI/UIAmbientMotes.cs` | done | Control drawing motes in `_Draw` instead of spawning Images; Y flipped (rise = -Y). |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/UIHoverScale.cs` | `godot/Game/Shared/UI/UIHoverScale.cs` | done | Child node of the Control; pivot centred. OnDisable → hidden resets. |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/UIKenBurns.cs` | `godot/Game/Shared/UI/UIKenBurns.cs` | done | Child node of the Control; drift default (14, -6) because Y is down. |
| `Assets/G3MM4/Gameplay/Translation/Runtime/TranslationDirection.cs` | `godot/Core/Translation/TranslationDirection.cs` | done |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/TranslationPromptBuilder.cs` | `godot/Core/Translation/TranslationPromptBuilder.cs` | done | Templates byte for byte. Takes `TranslationTopicTag`/`TranslationDifficulty` (Core enums, were nested in `TranslationGameUI`) and an `IPromptAsset` override. |
| `Assets/G3MM4/Gameplay/Translation/Runtime/TranslationPuzzle.cs` | `godot/Core/Translation/TranslationPuzzle.cs` | done | Same public fields and schema string. |
| `Assets/G3MM4/Gameplay/Translation/Runtime/TranslationPuzzleRequester.cs` | `godot/Core/Translation/TranslationPuzzleRequester.cs` | done | Retry warning goes through `InferenceLog.Warning`. |
| `Assets/G3MM4/Gameplay/Translation/Runtime/TranslationPuzzleTest.cs` | `godot/Game/Translation/TranslationPuzzleTest.cs`; prompt in Core `TranslationPuzzleTestPrompt.cs` | done | Trigger is the `translation_new_puzzle` action (T) instead of a raw key. |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslatableTextBinder.cs` | `godot/Game/Translation/UI/TranslatableTextBinder.cs` | done | Real child node of TranslationUI. Scans visible `Label`/`RichTextLabel` every 0.5 s. |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslatableTextButton.cs` | `godot/Game/Translation/UI/TranslatableTextButton.cs`, `Scenes/UI/TranslateButton.tscn` | done | The button is instanced from a scene (Unity built it in code) as child `TranslateButton` of the label. |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslationAnswerEvaluator.cs` | `godot/Game/Translation/UI/TranslationAnswerEvaluator.cs`; rules in Core `TranslationAnswerCheck.cs` | done | Scoring split into Core so it is tested. |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslationCanvasVisibility.cs` | `godot/Game/Translation/UI/TranslationCanvasVisibility.cs` | done | CanvasLayer.Visible replaces CanvasGroup alpha/raycasts; repair skips `ResultPanel`, `*_Template`, tiles and translate buttons. |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslationGameUI.cs` | `godot/Game/Translation/UI/TranslationGameUI.cs` + `TranslationPuzzleBoard.cs`, `TranslationDecoderView.cs`, `TranslationLabels.cs` | done | CanvasLayer in group `translation_game_ui`. Keys → actions `translation_new_puzzle` (T) and `ui_cancel`. Split to 250 lines (Unity 347). Unity named colours kept (yellow ≠ Godot yellow). |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslationPuzzleTextParser.cs` | `godot/Core/Translation/TranslationPuzzleTextParser.cs` | done | Namespace `G3MM4.Translation` (was under Runtime.UI). |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslationTracerTimer.cs` | `godot/Game/Translation/UI/TranslationTracerTimer.cs` | done | Drives a ProgressBar; recolours a private copy of its fill StyleBox. |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/WordDropZone.cs` | `godot/Game/Translation/UI/WordDropZone.cs`, `WordGridContainer.cs` | done | `_CanDropData`/`_DropData`. `WordGridContainer` reproduces GridLayoutGroup + ContentSizeFitter + LayoutElement (cell size, padding, alignment, min height, grow by pivot). |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/WordTile.cs` | `godot/Game/Translation/UI/WordTile.cs`, `Scenes/UI/WordTile.tscn` | done | `_GetDragData` with a 0.75-alpha preview; the tile hides while dragged and reappears on a missed drop (Unity reparented to the canvas root). TMP auto-size 10–25 is reimplemented against the authored label rect. |

## Editor scripts

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/G3MM4/Editor/Case01/Case01HotelAtmosphere.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case01/Case01HotelHudBuilder.cs` | `Scenes/UI/CaseHUD.tscn` | done | Banner + motes. CanvasLayer 1: Unity's sortingOrder -5 overlay still drew above the world. PlaceName size tag 60% → `font_size=20`. PlaceName and ObjectiveLine are RichTextLabels with no auto size: a line wider than 660 px is cut, not shrunk (longest today: 588 px). Objective titles are BBCode-escaped. |
| `Assets/G3MM4/Editor/Case01/Case01HotelLookBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case01/Case01HotelProps.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02Seeder.cs` | `godot/Tools/convert_unity_data.py` | n/a | Replaced by converting the committed Case02 assets. `convert_unity_data.py --check-seeders` compares: everything matches except `_objectives`, where the seeder adds `obj_reconstruct_extraction` (ReconstructScene → `Case02_Extraction`) that the stale committed asset lacks. The converter takes `_objectives` from the seeder (`SEEDER_OVER_ASSET`), as a Unity build after `Seed Case02 (full)` has them. |
| `Assets/G3MM4/Editor/Case02/Case02SeederCaseData.cs` | `godot/Tools/convert_unity_data.py` | n/a | Replaced by converting the committed Case02 assets. `convert_unity_data.py --check-seeders` compares: everything matches except `_objectives`, where the seeder adds `obj_reconstruct_extraction` (ReconstructScene → `Case02_Extraction`) that the stale committed asset lacks. The converter takes `_objectives` from the seeder (`SEEDER_OVER_ASSET`), as a Unity build after `Seed Case02 (full)` has them. |
| `Assets/G3MM4/Editor/Case02/Case02SeederNpcData.cs` | `godot/Tools/convert_unity_data.py` | n/a | Replaced by converting the committed Case02 assets. `convert_unity_data.py --check-seeders` compares: everything matches except `_objectives`, where the seeder adds `obj_reconstruct_extraction` (ReconstructScene → `Case02_Extraction`) that the stale committed asset lacks. The converter takes `_objectives` from the seeder (`SEEDER_OVER_ASSET`), as a Unity build after `Seed Case02 (full)` has them. |
| `Assets/G3MM4/Editor/Case02/Case02SeederShardData.cs` | `godot/Tools/convert_unity_data.py` | n/a | Replaced by converting the committed Case02 assets. `convert_unity_data.py --check-seeders` compares: everything matches except `_objectives`, where the seeder adds `obj_reconstruct_extraction` (ReconstructScene → `Case02_Extraction`) that the stale committed asset lacks. The converter takes `_objectives` from the seeder (`SEEDER_OVER_ASSET`), as a Unity build after `Seed Case02 (full)` has them. |
| `Assets/G3MM4/Editor/Case02/Case02TestSceneBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02TestSceneSystems.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02TestSceneUI.cs` |  | todo | Its decision panel is ported as `Scenes/UI/CaseDecisionPanel.tscn` (`CaseDecisionPanel` root with an exported `HeaderText`, set per case scene; `CaseDecisionButton` per ending reads the title from the case and hides when the case has no ending at its index); the rest comes with the Case02 scene. **Deliberate fix of two Unity bugs, so the ending is playable:** (1) the builder added `CaseDecisionPanelVisibility` to the panel and then deactivated the panel, so OnEnable never ran and the panel never appeared; (2) the ending buttons were wired with `onClick.AddListener(lambda)`, which an editor builder does not save (all `m_PersistentCalls` in `Case02Test.unity` are empty), so they did nothing. In Unity an ending could only be picked from the F2 debug panel. In Godot the panel shows on every `MakeDecision` objective and its buttons call `CaseDecisionRunner.PickEnding`. Same for `Case03TestSceneUI`. Fonts as `GameFontApplier` left Case02Test: Cinzel-Bold 18 (header) and 17 (endings). Pending Angi's confirmation that both fixes stay. |
| `Assets/G3MM4/Editor/Case02/Case02TestSceneWorld.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03Seeder.cs` | `godot/Tools/unity_data/seeders.py` → `godot/Data/{RuneShards,NPCs,Prompts/Interrogation}/Case03/`, `godot/Data/Cases/Case03_RoboDistritoVapor.tres` | done | No Case03 .asset exists in Unity; the converter evaluates the seeder literals and writes what `Seed Case03 (full)` would. Not added to the registry or catalog (their committed assets predate Case03). |
| `Assets/G3MM4/Editor/Case03/Case03SeederCaseData.cs` | `godot/Tools/unity_data/seeders.py` → `godot/Data/{RuneShards,NPCs,Prompts/Interrogation}/Case03/`, `godot/Data/Cases/Case03_RoboDistritoVapor.tres` | done | No Case03 .asset exists in Unity; the converter evaluates the seeder literals and writes what `Seed Case03 (full)` would. Not added to the registry or catalog (their committed assets predate Case03). |
| `Assets/G3MM4/Editor/Case03/Case03SeederNpcData.cs` | `godot/Tools/unity_data/seeders.py` → `godot/Data/{RuneShards,NPCs,Prompts/Interrogation}/Case03/`, `godot/Data/Cases/Case03_RoboDistritoVapor.tres` | done | No Case03 .asset exists in Unity; the converter evaluates the seeder literals and writes what `Seed Case03 (full)` would. Not added to the registry or catalog (their committed assets predate Case03). |
| `Assets/G3MM4/Editor/Case03/Case03SeederShardData.cs` | `godot/Tools/unity_data/seeders.py` → `godot/Data/{RuneShards,NPCs,Prompts/Interrogation}/Case03/`, `godot/Data/Cases/Case03_RoboDistritoVapor.tres` | done | No Case03 .asset exists in Unity; the converter evaluates the seeder literals and writes what `Seed Case03 (full)` would. Not added to the registry or catalog (their committed assets predate Case03). |
| `Assets/G3MM4/Editor/Case03/Case03TestSceneBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03TestSceneSystems.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03TestSceneUI.cs` |  | todo | Its decision panel is the same `Scenes/UI/CaseDecisionPanel.tscn` with `HeaderText = "Decide what happens to the furnace"`, and carries the same two deliberate fixes (see `Case02TestSceneUI`). |
| `Assets/G3MM4/Editor/Case03/Case03TestSceneWorld.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Detective/DetectiveCommunicatorPrefabBuilder.cs` | `Scenes/UI/DetectiveCommunicatorUI.tscn` | done | No prefab was committed; layout from the builder. Labels were LiberationSans (not in GameFontApplier's list): Rajdhani at ×1.15 sizes. Buttons tint like Unity's ColorTint through `ButtonColorTint` (resting colour = builder colour squared, highlight/press lerps). Header, hints and question auto-size down to `max(10, size − 4)` (×1.15) with ellipsis. The input placeholder is not italic: LineEdit has one font for text and placeholder. |
| `Assets/G3MM4/Editor/Detective/DetectiveCommunicatorSceneInstaller.cs` | — | n/a | Editor tool: instance `Scenes/UI/DetectiveCommunicatorUI.tscn` and set its `CaseController`. |
| `Assets/G3MM4/Editor/Detective/DetectiveCommunicatorSeeder.cs` | `godot/Tools/unity_data/seeders.py` → `godot/Data/Detective/DetectiveCommunicatorConfig.tres` | done | No .asset in Unity; built from the seeder. |
| `Assets/G3MM4/Editor/GemmaSetupWindow.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Inference/AndroidInferenceTestSceneBuilder.cs` | `Scenes/Test/AndroidInferenceTest.tscn` | n/a | Scene builder replaced by the `.tscn`. |
| `Assets/G3MM4/Editor/Inference/AndroidSetupChecker.cs` | `addons/g3mm4_android_llm/AndroidSetupChecker.cs` | done | Tool menu "G3MM4: Check Android Setup". Checks model, built AAR, Android export preset (Gradle build, arm64, min SDK) and test scene; IL2CPP has no Godot counterpart. |
| `Assets/G3MM4/Editor/Interrogation/InterrogationAssistStyle.cs` | `Scenes/UI/PrototypeUI/InterrogationUI.tscn` (AssistArea) | done | Builder replaced by the scene. |
| `Assets/G3MM4/Editor/Interrogation/InterrogationAssistUIBuilder.cs` | `Scenes/UI/PrototypeUI/InterrogationUI.tscn` (AssistArea) | done | Builder replaced by the scene. |
| `Assets/G3MM4/Editor/Interrogation/InterrogationHeaderBuilder.cs` | `Scenes/UI/InterrogationUI.tscn`, `Scenes/UI/PrototypeUI/InterrogationUI.tscn` | done | Builder replaced by the scenes. |
| `Assets/G3MM4/Editor/Interrogation/InterrogationLayoutBuilder.cs` | `Scenes/UI/InterrogationUI.tscn`, `Scenes/UI/PrototypeUI/InterrogationUI.tscn` | done | Builder replaced by the scenes. |
| `Assets/G3MM4/Editor/Interrogation/InterrogationUISetup.cs` | `Scenes/UI/InterrogationUI.tscn`, `Scenes/UI/PrototypeUI/InterrogationUI.tscn` | done | Builder replaced by the scenes, reproduced from the generated prefab and InterrogationTest.unity. |
| `Assets/G3MM4/Editor/Lobby/LobbyAmbienceBuilder.cs` | `Scenes/Lobby.tscn` | n/a | Editor scene builder, replaced by the hand-written scene. |
| `Assets/G3MM4/Editor/Lobby/LobbyCaseButtonPrefabBuilder.cs` | `Scenes/UI/Lobby/CaseSelectionButton.tscn` | n/a | Editor scene builder, replaced by the hand-written scene. |
| `Assets/G3MM4/Editor/Lobby/LobbyCaseFileBuilder.cs` | `Scenes/Lobby.tscn` | n/a | Editor scene builder, replaced by the hand-written scene. |
| `Assets/G3MM4/Editor/Lobby/LobbyDifficultyUIBuilder.cs` | `Scenes/Lobby.tscn` | n/a | Editor scene builder, replaced by the hand-written scene. |
| `Assets/G3MM4/Editor/Lobby/LobbyLoadoutUIBuilder.cs` | `Scenes/Lobby.tscn`, `Scenes/UI/Lobby/ShardLoadoutRow.tscn` | n/a | Editor scene builder, replaced by the hand-written scene. |
| `Assets/G3MM4/Editor/Lobby/LobbyRegistrySeeder.cs` | `godot/Data/Lobby/LobbyCaseRegistry.tres` (converted) | todo | Converted from the committed asset (Case01 always available, Case02 gated). Pending the Case03 scene port (`Case03TestSceneBuilder` row): then run `convert_unity_data.py --register-case03`, which adds Case03 as a third, gated entry like the seeder. Until then a registry entry would offer a case whose scene (`Case03Test`) exists in neither engine. |
| `Assets/G3MM4/Editor/Lobby/LobbySceneBuilder.cs` | `Scenes/Lobby.tscn` | n/a | Editor scene builder, replaced by the hand-written scene. |
| `Assets/G3MM4/Editor/Lobby/LobbyStyle.cs` | `Scenes/Lobby.tscn` | n/a | Grid and colours baked into the scenes; frames are `SlicedImage` regions of the same sheets with the same pixels-per-unit multipliers. |
| `Assets/G3MM4/Editor/Lobby/LobbyUIBuilder.cs` | `Scenes/Lobby.tscn` | n/a | Editor scene builder, replaced by the hand-written scene. |
| `Assets/G3MM4/Editor/Reconstruction/ReconstructionPuzzleSeeder.cs` | `godot/Tools/unity_data/seeders.py` → `godot/Data/Reconstruction/*.tres` | done | No .asset in Unity; both puzzles built from the seeder. |
| `Assets/G3MM4/Editor/Reconstruction/ReconstructionTestSceneBuilder.cs` | `godot/Scenes/Test/ReconstructionTest.tscn` | n/a | Builder replaced by the scene: tutorial opens on start, launcher buttons bind both puzzles via `OpenPuzzle`. Camera clear colour painted by a layer -1 ColorRect. |
| `Assets/G3MM4/Editor/Reconstruction/ReconstructionUIPrefabBuilder.cs` | `godot/Scenes/UI/ReconstructionUI.tscn` | n/a | Builder replaced by the scene (no Unity prefab was committed). Drop zones keep their authored height as minimum: in Unity the ContentSizeFitter likely collapsed an empty answer zone to 0 px. |
| `Assets/G3MM4/Editor/Shards/ShardLoadoutSeeder.cs` | `godot/Data/Shards/*.tres` (converted) | n/a | Converted from the committed assets: the catalog lists the 22 Case01/Case02 shards (no Case03). |
| `Assets/G3MM4/Editor/Utilities/EditorUIFactory.cs` | `Game/Shared/UI/SlicedImage.cs`, `AutoSizeLabel.cs` | n/a | Editor factory replaced by hand-written scenes. Its sliced Image (pixels-per-unit multiplier, shrinking borders) and TMP auto size have no Godot node: `SlicedImage` and `AutoSizeLabel` stand in. |
| `Assets/G3MM4/Editor/Utilities/G3MM4AnimationClipFactory.cs` | `godot/Tools/convert_unity_anims.py` | n/a | Editor tool; its clips are converted to SpriteFrames by the script. |
| `Assets/G3MM4/Editor/Utilities/G3MM4AnimatorControllerBuilder.cs` | `godot/Core/Player/CharacterAnimatorStateMachine.cs` | n/a | Editor tool; the controller it builds runs as CharacterAnimatorStateMachine + CharacterAnimator. |
| `Assets/G3MM4/Editor/Utilities/G3MM4PrefabCreator.cs` | `godot/Scenes/Characters/G3MM4.tscn` | n/a | Editor tool; replaced by the hand-written scene. |
| `Assets/G3MM4/Editor/Utilities/GameFontApplier.cs` | `godot/UI/G3MM4Theme.tres` | n/a | Editor tool; the Theme gives Rajdhani by default and Cinzel via `TitleLabel`/`HeaderLabel`/`DisplayButton` variations. |
| `Assets/G3MM4/Editor/Utilities/GameFonts.cs` | `godot/UI/G3MM4Theme.tres` | n/a | TMP SDF assets are unnecessary: Godot renders the TTFs in `godot/Fonts` directly. TMP's `<i>` slant (`italicStyle: 35`) is the theme's RichTextLabel `italics_font`/`bold_italics_font`, FontVariations slanted 0.35. |
| `Assets/G3MM4/Editor/Utilities/InferenceDefaultsApplier.cs` | — | n/a | Creates no data asset: it writes MaxTokens 512, Temperature 0.8, TopK 40, seed 0, backend Auto into engine components of scenes/prefabs. Those defaults belong in the Inference engine port. |
| `Assets/G3MM4/Editor/Utilities/InitialDataAssetCreator.cs` | `godot/Tools/convert_unity_data.py` | n/a | Replaced by the conversion: everything it creates is in the committed Case01 assets. |
| `Assets/G3MM4/Editor/Utilities/PromptAssetSeeder.cs` | `godot/Tools/convert_unity_data.py` | n/a | Replaced by the conversion: the four prompts and their NPC wiring are in the committed assets. |
| `Assets/G3MM4/Editor/Utilities/Room404FlowSetup.cs` | `Scenes/UI/Room404EntranceButton.tscn` | done | Builder replaced by the scene (from Case01Test.unity). |
| `Assets/G3MM4/Editor/Utilities/Room404SceneBuilder.cs` |  | todo | Builds the Case01Room404 world (room sprite, Eidolon, Vesper traces); goes with that scene. Its UI is `Scenes/UI/Room404UI.tscn`. |
| `Assets/G3MM4/Editor/Utilities/Room404UIFactory.cs` | `Scenes/UI/Room404UI.tscn` | done | Builder replaced by the scene (from Case01Room404.unity). The 1280x720 canvas is a 1280x720 Control at scale 1.5. |
| `Assets/G3MM4/Editor/Utilities/Room404VesperVisuals.cs` |  | todo | Vesper LineRenderer traces of the Case01Room404 world; goes with that scene. |
| `Assets/G3MM4/Editor/Utilities/SceneDebug.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/TranslationUISetup.cs` | `godot/Scenes/UI/TranslationUI.tscn` | n/a | The known violation is gone: the UI is a real scene, matching the setup prefab `Prefabs/UI/TranslationUI.prefab`. |

## Tests

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/G3MM4/Tests/EditMode/Case03DesignDataTests.cs` | `godot/Tests/Cases/Case03DesignDataTests.cs` | done | Reads the converted Case03 .tres (via `Tests/Support/TresFile.cs`) instead of the seeder tables, which no longer exist in Godot. |
| `Assets/G3MM4/Tests/EditMode/CaseDataBriefingTests.cs` | `godot/Tests/Cases/CaseDataBriefingTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/CaseInterestTextBuilderTests.cs` | `Tests/Cases/CaseInterestTextBuilderTests.cs` | done | Plus two cases for shard rendering and the prompt override. |
| `Assets/G3MM4/Tests/EditMode/DetectiveHintBudgetTests.cs` | `Tests/Detective/DetectiveHintBudgetTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/DetectivePromptBuilderTests.cs` | `Tests/Detective/DetectivePromptBuilderTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/EidolonQuestionClassifierTests.cs` | `Tests/Interrogation/EidolonQuestionClassifierTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/InferenceProbeReportTests.cs` | `Tests/Inference/InferenceProbeReportTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/InterrogationAssistParserTests.cs` | `Tests/Interrogation/InterrogationAssistParserTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/InterrogationGrammarFilterTests.cs` | `Tests/Interrogation/InterrogationGrammarFilterTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/InterrogationLoadoutContextTests.cs` | `Tests/Interrogation/InterrogationLoadoutContextTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/InterrogationLoadoutEffectsTests.cs` | `Tests/Interrogation/InterrogationLoadoutEffectsTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/InterrogationPromptBuilderTests.cs` | `Tests/Interrogation/InterrogationPromptBuilderTests.cs` | done | Plus `InterrogationPromptGoldenTests.cs` and `InterrogationSessionAndAssistTests.cs` (new). |
| `Assets/G3MM4/Tests/EditMode/InterrogationWordBankTextTests.cs` | `Tests/Interrogation/InterrogationWordBankTextTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/LobbyCaseRegistryNullPrereqTests.cs` | `godot/Tests/Lobby/LobbyCaseRegistryNullPrereqTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/LobbyCaseRegistryTests.cs` | `godot/Tests/Lobby/LobbyCaseRegistryTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/LobbyStateMarkCompletedTests.cs` | `godot/Tests/Lobby/LobbyStateMarkCompletedTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/LobbyStateTests.cs` | `godot/Tests/Lobby/LobbyStateTests.cs` | done | Migration tests parse with `LobbyStateJson` instead of `JsonUtility`. |
| `Assets/G3MM4/Tests/EditMode/MariusGreetingPickerTests.cs` | `godot/Tests/Lobby/MariusGreetingPickerTests.cs` | done | Same 5 tests, calling Core directly; plus `MariusGreetingPickerStateTests`, `LobbySaveStoreTests`, `LobbyTextTests` for the logic moved to Core. |
| `Assets/G3MM4/Tests/EditMode/OllamaEngineResponseParserTests.cs` | `Tests/Inference/OllamaEngineResponseParserTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/OllamaJsonEscapeTests.cs` | `Tests/Inference/OllamaJsonEscapeTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/PromptTemplateRendererTests.cs` | `godot/Tests/Prompts/PromptTemplateRendererTests.cs` | done | The nine Unity tests, plus two for the `IPromptAsset` overload. |
| `Assets/G3MM4/Tests/EditMode/ReconstructionBankBuilderTests.cs` | `godot/Tests/Reconstruction/ReconstructionBankBuilderTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/ReconstructionEvaluatorTests.cs` | `godot/Tests/Reconstruction/ReconstructionEvaluatorTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/ReconstructionFeedbackTextTests.cs` | `godot/Tests/Reconstruction/ReconstructionFeedbackTextTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/ReconstructionTokenizerTests.cs` | `godot/Tests/Reconstruction/ReconstructionTokenizerTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/Room404UnlockGateTests.cs` | `Tests/Cases/Room404UnlockGateTests.cs` | done | Plus four `IsUnlocked` cases, possible now that it reads `CaseRuntimeState`. |
| `Assets/G3MM4/Tests/EditMode/ShardLoadoutTests.cs` | `godot/Tests/Shards/ShardLoadoutTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/ShardSynergyResolverTests.cs` | `godot/Tests/Shards/ShardSynergyResolverTests.cs` | done | `Synergies(...)` helper returns `ShardSynergy[]` for the Interrogation tests. |
| `Assets/G3MM4/Tests/EditMode/ShardTestFactory.cs` | `godot/Tests/Shards/ShardTestFactory.cs` | done | Builds `FakeRuneShard`s (`Tests/Support/Fakes.cs`); `DestroyAll` is a no-op. |
| `Assets/G3MM4/Tests/EditMode/StructuredOutputExtractJsonTests.cs` | `Tests/Inference/StructuredOutputExtractJsonTests.cs` | done | New Core tests too: `LenientJsonTests`, `OllamaRequestBuilderTests`, `InferenceEngineCoreTests`, `OnDeviceEngineCoreTests`. |
| `Assets/G3MM4/Tests/EditMode/TestTypeLookup.cs` | — | n/a | Tests call Core directly; no reflection lookup needed. |
| `Assets/G3MM4/Tests/EditMode/TranslationDirectionPromptTests.cs` | `godot/Tests/Translation/TranslationDirectionPromptTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/TranslationPromptBuilderTests.cs` | `godot/Tests/Translation/TranslationPromptBuilderTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/TranslationPuzzleTextParserTests.cs` | `godot/Tests/Translation/TranslationPuzzleTextParserTests.cs` | done | `Parse_ThrowsWhenNoTranslationTag…` expects `FormatException` directly (no reflection wrapper). New: `TranslationAnswerCheckTests`, `TranslationPuzzleRequesterTests`. |

## Scenes

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/Gemma/Scenes/Lobby.unity` | `Scenes/Lobby.tscn` (main scene; `Boot.tscn` removed) | done | Built from the builder values and checked against the scene YAML. The Unity Lobby has no parallax, 2D lights or post Volume, so none here; the camera's black clear is a `CameraClear` ColorRect. Components on objects that already have a script are child nodes named after the component (`LobbyCaseFileView`, `LobbyStatsPanel`, `DifficultySelector`, `LobbyLoadoutPanel`). Envelope AspectRatioFitter → TextureRect keep-aspect-covered; RectMask2D → `clip_contents`; TMP character spacing → FontVariation `spacing_glyph`. Not 1:1: TMP auto size only where text varies (briefing, synergy line); the stretch is `expand` from 1920x1080, not Unity's match-height scaler (same at 16:9); ButtonColorTint has no 0.1 s fade. `EmptyLabel` is a sibling of `ShardList` because a ScrollContainer takes one child. Above_The_Rain import set to loop (both Unity sources loop). |
| `Assets/Gemma/Scenes/Prototype/SampleScene.unity` |  | todo |  |
| `Assets/Gemma/Scenes/Prototype/algo.unity` |  | todo |  |
| `Assets/Gemma/Scenes/Test/Case01Room404.unity` |  | todo | Pieces ready: `Scenes/UI/Room404UI.tscn` (canvas + controller) and `Scenes/UI/PrototypeUI/InterrogationUI.tscn` with the Eidolon-404 profile. World (room sprite, characters, Vesper traces) still to do. |
| `Assets/Gemma/Scenes/Test/Case01Test.unity` |  | todo |  |
| `Assets/Gemma/Scenes/Test/Case02Test.unity` |  | todo |  |
| `Assets/Gemma/Scenes/Test/InterrogationTest.unity` | `Scenes/Test/InterrogationTest.tscn` | done | Plays against live Ollama. `Scenes/Test/InterrogationLiveCheck.tscn` sends two turns through the SEND button and exits 0 when both parse and move the bar (`-- --stay` keeps it open). |
| `Assets/Gemma/Scenes/Test/TranslationTest.unity` | `godot/Scenes/Test/TranslationTest.tscn` | done | Camera + PrototypeUI/TranslationUI (EventSystem n/a). Live check: `Scenes/Test/TranslationLiveCheck.tscn` generates and solves an EN→ES and an ES→EN puzzle, exit 0. |
| (no Unity scene) Cases/Detective systems test | `Scenes/Test/CaseSystemsTest.tscn` + `Game/Cases/Diagnostics/CaseSystemsTestDriver.cs` | done | Case01 data, two interest objects, inspection card, HUD, communicator, decision and debug panels. `-- --quit-when-done` scripts briefing → acknowledge → scan WINE → streamed Marius comment and exits 0 on success; `--shot=` / `--shot-briefing=` save screenshots. |
| (no Unity scene) Lobby round trip test | `Scenes/Test/LobbyRoundTripTest.tscn` + `Game/Lobby/Diagnostics/LobbyRoundTripTestDriver.cs` | done | Fake case scene (CaseController + LobbyReturnBridge). `-- --quit-when-done` runs Lobby → case → Lobby on save slot 90 and exits 0 on success; `--shots-dir=` saves the Lobby views. |

## Prefabs

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/Gemma/Prefabs/BaseScene.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/Characters/G3MM4.prefab` | `godot/Scenes/Characters/G3MM4.tscn` | done | Root scale 2.397 lives on a `Rig` child (physics bodies must not be scaled); capsule baked at that scale. Unity's `m_Interpolate: 1` is project-wide `physics/common/physics_interpolation`; `CameraFollow2D` blends the target's last two tick positions (Godot 2D has no interpolated getter), and nodes moved in `_Process` (camera, parallax, UI helpers) turn interpolation off. |
| `Assets/Gemma/Prefabs/Lobby/CaseSelectionButton.prefab` | `Scenes/UI/Lobby/CaseSelectionButton.tscn` | done |  |
| `Assets/Gemma/Prefabs/Lobby/ShardLoadoutRow.prefab` | `Scenes/UI/Lobby/ShardLoadoutRow.tscn` | done | Root Image colour → `Background` ColorRect. |
| `Assets/Gemma/Prefabs/PrototypeUI/InterrogationUI.prefab` | `Scenes/UI/PrototypeUI/InterrogationUI.tscn` | done | The InterrogationTest/Room 404 look, with assist panel and HACK button. |
| `Assets/Gemma/Prefabs/PrototypeUI/TranslationUI.prefab` | `godot/Scenes/UI/PrototypeUI/TranslationUI.tscn` | done | Layout, colours, fonts and texts from the prefab YAML. Slider → ProgressBar (Background/Fill Area become styleboxes); Outline → StyleBoxFlat border; letter spacing/italic → FontVariation. Inactive `WordTile_Template` dropped (the UI references `WordTile.tscn`). Layer 1; case scenes set 60 as Unity did. |
| `Assets/Gemma/Prefabs/System/EventSystem.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/System/InferenceEngine.prefab` | `Scenes/System/InferenceEngine.tscn` | done | GemmaEngine + styled InterrogationUI (Aegis-7, 3 tokens) + CaseInterrogationBinder. |
| `Assets/Gemma/Prefabs/System/InterrogationUI.prefab` | `Scenes/UI/InterrogationUI.tscn` | done | Sprite buttons tint through `Game/Shared/UI/ButtonColorTint.cs` (uGUI ColorTint over a SlicedImage). |
| `Assets/Gemma/Prefabs/System/UIAudioBus.prefab` | `godot/Scenes/UI/UIAudioBus.tscn` | done |  |
| `Assets/Gemma/Prefabs/UI/CaseInterestInspectionUI.prefab` | `Scenes/UI/CaseInterestInspectionUI.tscn` | done | Layout groups → VBox/HBox with the same paddings, spacings and heights; sliced sprites via `SlicedImage` with the prefab's multipliers; TMP auto size via `AutoSizeLabel`; italic is a FontVariation slant (0.35, TMP's italicStyle 35). Info and DetectiveComment do not clip (TMP overflow mode Overflow). Close button tints like its ColorTint (0.96 highlighted, 0.78 pressed) through `ButtonColorTint`. |
| `Assets/Gemma/Prefabs/UI/ChatBubble.prefab` | `Scenes/UI/ChatBubble.tscn` | done |  |
| `Assets/Gemma/Prefabs/UI/HelpTokenTile.prefab` | `Scenes/UI/HelpTokenTile.tscn` | done | Auto-size word via `AutoSizeLabel`. |
| `Assets/Gemma/Prefabs/UI/TranslationUI.prefab` | `godot/Scenes/UI/TranslationUI.tscn` | done | Same mapping as the prototype one. |
| `Assets/Gemma/Prefabs/UI/WordSlot.prefab` | `godot/Scenes/UI/WordSlot.tscn` | done |  |
| `Assets/Gemma/Prefabs/UI/WordTile.prefab` | `godot/Scenes/UI/WordTile.tscn` | done | Root ColorRect is the border, as the root Image was. |

## Data assets

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/Gemma/Data/Cases/Case01_VotosDeCristal.asset` | `godot/Data/Cases/Case01_VotosDeCristal.tres` | done |  |
| `Assets/Gemma/Data/Cases/Case02_EcosEnLaCarne.asset` | `godot/Data/Cases/Case02_EcosEnLaCarne.tres` | done | Asset fields, except `Objectives`, which come from the Case02 seeder: seven, with `obj_reconstruct_extraction` (ReconstructScene → `Case02_Extraction.tres`) sixth, per `documentacion/Case02/design.md`. The Case02 scene port (from `Case02TestSceneBuilder`, not the stub `.unity`) must include the reconstruction UI and `CaseReconstructionBinder`, or the case stops before the decision. |
| `Assets/Gemma/Data/HelpTokens/could.asset` | `godot/Data/HelpTokens/could.tres` | done |  |
| `Assets/Gemma/Data/HelpTokens/explain.asset` | `godot/Data/HelpTokens/explain.tres` | done |  |
| `Assets/Gemma/Data/HelpTokens/hidden.asset` | `godot/Data/HelpTokens/hidden.tres` | done |  |
| `Assets/Gemma/Data/HelpTokens/however.asset` | `godot/Data/HelpTokens/however.tres` | done |  |
| `Assets/Gemma/Data/HelpTokens/information.asset` | `godot/Data/HelpTokens/information.tres` | done |  |
| `Assets/Gemma/Data/HelpTokens/location.asset` | `godot/Data/HelpTokens/location.tres` | done |  |
| `Assets/Gemma/Data/HelpTokens/negotiate.asset` | `godot/Data/HelpTokens/negotiate.tres` | done |  |
| `Assets/Gemma/Data/HelpTokens/perhaps.asset` | `godot/Data/HelpTokens/perhaps.tres` | done |  |
| `Assets/Gemma/Data/HelpTokens/please.asset` | `godot/Data/HelpTokens/please.tres` | done |  |
| `Assets/Gemma/Data/HelpTokens/provide.asset` | `godot/Data/HelpTokens/provide.tres` | done |  |
| `Assets/Gemma/Data/HelpTokens/secure.asset` | `godot/Data/HelpTokens/secure.tres` | done |  |
| `Assets/Gemma/Data/HelpTokens/server.asset` | `godot/Data/HelpTokens/server.tres` | done |  |
| `Assets/Gemma/Data/HelpTokens/therefore.asset` | `godot/Data/HelpTokens/therefore.tres` | done |  |
| `Assets/Gemma/Data/Lobby/LobbyCaseRegistry.asset` | `godot/Data/Lobby/LobbyCaseRegistry.tres` | todo | 1:1 with the asset (no Case03 entry) until the Case03 scene is ported; see the `LobbyRegistrySeeder` row. |
| `Assets/Gemma/Data/Lobby/MariusLobbyLines.asset` | `godot/Data/Lobby/MariusLobbyLines.tres` | done |  |
| `Assets/Gemma/Data/NPCs/Aegis-7.asset` | `godot/Data/NPCs/Aegis-7.tres` | done | `LegacySystemPrompt` is cut mid-sentence in the Unity asset too; unused because the prompt asset wins. |
| `Assets/Gemma/Data/NPCs/Case02/Dr_Solace_Verrin.asset` | `godot/Data/NPCs/Case02/Dr_Solace_Verrin.tres` | done |  |
| `Assets/Gemma/Data/NPCs/Case02/Kade_Filament.asset` | `godot/Data/NPCs/Case02/Kade_Filament.tres` | done |  |
| `Assets/Gemma/Data/NPCs/Case02/Ori-8.asset` | `godot/Data/NPCs/Case02/Ori-8.tres` | done |  |
| `Assets/Gemma/Data/NPCs/Eidolon-404.asset` | `godot/Data/NPCs/Eidolon-404.tres` | done |  |
| `Assets/Gemma/Data/NPCs/Marius.asset` | `godot/Data/NPCs/Marius.tres` | done |  |
| `Assets/Gemma/Data/Prompts/Cases/marius_detective_default.asset` | `godot/Data/Prompts/Cases/marius_detective_default.tres` | done |  |
| `Assets/Gemma/Data/Prompts/Interrogation/Case02/npc_kade_default.asset` | `godot/Data/Prompts/Interrogation/Case02/npc_kade_default.tres` | done |  |
| `Assets/Gemma/Data/Prompts/Interrogation/Case02/npc_ori8_default.asset` | `godot/Data/Prompts/Interrogation/Case02/npc_ori8_default.tres` | done |  |
| `Assets/Gemma/Data/Prompts/Interrogation/Case02/npc_solace_default.asset` | `godot/Data/Prompts/Interrogation/Case02/npc_solace_default.tres` | done |  |
| `Assets/Gemma/Data/Prompts/Interrogation/npc_aegis_default.asset` | `godot/Data/Prompts/Interrogation/npc_aegis_default.tres` | done |  |
| `Assets/Gemma/Data/Prompts/Interrogation/npc_eidolon_default.asset` | `godot/Data/Prompts/Interrogation/npc_eidolon_default.tres` | done |  |
| `Assets/Gemma/Data/Prompts/Interrogation/npc_kaito_default.asset` | `godot/Data/Prompts/Interrogation/npc_kaito_default.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case01/BOOKED.asset` | `godot/Data/RuneShards/Case01/BOOKED.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case01/CLEAN.asset` | `godot/Data/RuneShards/Case01/CLEAN.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case01/ILLEGAL.asset` | `godot/Data/RuneShards/Case01/ILLEGAL.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case01/ROOM.asset` | `godot/Data/RuneShards/Case01/ROOM.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case01/SERVICE.asset` | `godot/Data/RuneShards/Case01/SERVICE.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case01/SURGERY.asset` | `godot/Data/RuneShards/Case01/SURGERY.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case01/TWO GLASSES.asset` | `godot/Data/RuneShards/Case01/TWO GLASSES.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case01/WINE.asset` | `godot/Data/RuneShards/Case01/WINE.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_be_advised.asset` | `godot/Data/RuneShards/Case02/case02_be_advised.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_biometric_lock.asset` | `godot/Data/RuneShards/Case02/case02_biometric_lock.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_blackout.asset` | `godot/Data/RuneShards/Case02/case02_blackout.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_cold_storage.asset` | `godot/Data/RuneShards/Case02/case02_cold_storage.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_consent.asset` | `godot/Data/RuneShards/Case02/case02_consent.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_hereby.asset` | `godot/Data/RuneShards/Case02/case02_hereby.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_numb.asset` | `godot/Data/RuneShards/Case02/case02_numb.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_protocol_delta.asset` | `godot/Data/RuneShards/Case02/case02_protocol_delta.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_scalpel.asset` | `godot/Data/RuneShards/Case02/case02_scalpel.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_side_effect.asset` | `godot/Data/RuneShards/Case02/case02_side_effect.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_undergo.asset` | `godot/Data/RuneShards/Case02/case02_undergo.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_vitals.asset` | `godot/Data/RuneShards/Case02/case02_vitals.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_waiver.asset` | `godot/Data/RuneShards/Case02/case02_waiver.tres` | done |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_whereas.asset` | `godot/Data/RuneShards/Case02/case02_whereas.tres` | done |  |
| `Assets/Gemma/Data/Shards/RuneShardCatalog.asset` | `godot/Data/Shards/RuneShardCatalog.tres` | todo | 1:1 with the asset (22 shards, no Case03) until the Case03 scene is ported; see the `ShardLoadoutSeeder` row. |
| `Assets/Gemma/Data/Shards/ShardLoadoutConfig.asset` | `godot/Data/Shards/ShardLoadoutConfig.tres` | done |  |
| (no .asset) `Assets/Gemma/Data/Cases/Case03_RoboDistritoVapor.asset` and Case03 shards/NPCs/prompts | `godot/Data/Cases/Case03_RoboDistritoVapor.tres`, `godot/Data/{RuneShards,NPCs,Prompts/Interrogation}/Case03/*.tres` | done | Built from `Editor/Case03/Case03Seeder*Data.cs`. |
| (no .asset) `Assets/Gemma/Data/Detective/DetectiveCommunicatorConfig.asset` | `godot/Data/Detective/DetectiveCommunicatorConfig.tres` | done | Built from `DetectiveCommunicatorSeeder.cs`. |
| (no .asset) `Assets/Gemma/Data/Reconstruction/{Tutorial_BrokenWindow,Case02_Extraction}.asset` | `godot/Data/Reconstruction/*.tres` | done | Built from `ReconstructionPuzzleSeeder.cs`. |

## Animations

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/Gemma/Graphics/Characters/Aegis/Animations/A7Idle.anim` | `godot/Art/Characters/Aegis/Animations/AegisIdle_0.tres` | done | State `A7Idle`; sprite scene `Scenes/Characters/Aegis.tscn`. |
| `Assets/Gemma/Graphics/Characters/Aegis/Animations/AegisIdle_0.controller` | `godot/Art/Characters/Aegis/Animations/AegisIdle_0.tres` | done | SpriteFrames, PPU 200, linear. |
| `Assets/Gemma/Graphics/Characters/Eidolon/EidolonIdle.anim` | `godot/Art/Characters/Eidolon/EidolonIdle_0.tres` | done | State `EidolonIdle`; sprite scene `Scenes/Characters/Eidolon.tscn`. |
| `Assets/Gemma/Graphics/Characters/Eidolon/EidolonIdle_0.controller` | `godot/Art/Characters/Eidolon/EidolonIdle_0.tres` | done | SpriteFrames, PPU 100, nearest. |
| `Assets/Gemma/Graphics/Characters/G3MM4/Animations/G3MM4.controller` | `godot/Art/Characters/G3MM4/Animations/G3MM4.tres` | done | Idle/Walk/Dance; Walk speed ×2.142857 baked (30 fps), cycle offset 0.26 in metadata. Logic in CharacterAnimator. |
| `Assets/Gemma/Graphics/Characters/G3MM4/Animations/G3MM4_Dance.anim` | `godot/Art/Characters/G3MM4/Animations/G3MM4.tres` | done | Animation `Dance`. |
| `Assets/Gemma/Graphics/Characters/G3MM4/Animations/G3MM4_Idle0.anim` | `godot/Art/Characters/G3MM4/Animations/G3MM4.tres` | done | Animation `Idle`. |
| `Assets/Gemma/Graphics/Characters/G3MM4/Animations/G3MM4_Idle1.anim` | `godot/Art/Characters/G3MM4/Animations/G3MM4_Idle1.tres` | done | Unused by the controller; own SpriteFrames (PPU 100, unlike Idle0). |
| `Assets/Gemma/Graphics/Characters/G3MM4/Animations/G3MM4_Idle2.anim` | `godot/Art/Characters/G3MM4/Animations/G3MM4_Idle2.tres` | done | Unused by the controller; own SpriteFrames (PPU 100). |
| `Assets/Gemma/Graphics/Characters/G3MM4/Animations/G3MM4_Walk.anim` | `godot/Art/Characters/G3MM4/Animations/G3MM4.tres` | done | Animation `Walk`; pivot (0.573, 0.5) kept via AtlasTexture margins. |
| `Assets/Gemma/Graphics/Scenarios/Anim/BG.anim` | `godot/Art/Scenarios/Anim/BG.tres` | done | Animation with bezier `position:x/y` tracks (Unity Hermite tangents → handles), px, Y flipped. |
| `Assets/Gemma/Graphics/Scenarios/Anim/LHBG_0.controller` | `godot/Art/Scenarios/Anim/LHBG_0.tres` | done | AnimationLibrary {BG}; play `LHBG_0/BG` on an AnimationPlayer (autoplay). |

## Other assets

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/Gemma/Physics/CharacterNoFriction.physicsMaterial2D` | `godot/Scenes/Characters/G3MM4.tscn` | done | PhysicsMaterial sub-resource (friction 0, bounce 0) on the body. |
| `Assets/Gemma/Rendering/Case01HotelVolume.asset` |  | todo |  |
| `Assets/Plugins/Android/LiteRtLmBridge.java` | `android/plugins/litertlm/src/main/java/com/g3mm4/inference/litertlm/LiteRtLmPlugin.kt` | done | Same Engine/Conversation calls, async on a worker with signals. |
| `Assets/Plugins/Android/README.txt` | — | n/a | Build steps are in `android/plugins/settings.gradle` and PORTING-STATUS. |
| `Assets/Plugins/Android/gradleTemplate.properties` | `android/plugins/gradle.properties` | done |  |
| `Assets/Plugins/Android/mainTemplate.gradle` | `android/plugins/*/build.gradle` + `addons/g3mm4_android_llm/AndroidLlmEditorPlugin.cs` | done | Dependencies declared by the export plugin; needs Use Gradle Build. |
