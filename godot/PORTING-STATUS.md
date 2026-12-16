# Porting status

One row per Unity item. Fill `Godot` with the path that replaces it, or `—` plus the reason in `Notes`. Status: `todo`, `done`, `n/a`.

## Runtime scripts

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/G3MM4/Gameplay/Cases/Data/CaseData.cs` | `godot/Game/Cases/Data/CaseData.cs`, `CaseObjectiveData.cs`, `CaseEndingData.cs`; Core `Cases/ICaseData.cs`, `CaseObjective.cs`, `CaseEnding.cs`, `CaseDifficulty.cs`, `CaseObjectiveType.cs`, `CaseBriefing.cs` | done | Nested structs are Core value structs, stored as sub-resources. `Prerequisites` has no default array on purpose (a self-typed default leaks the script at exit). |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseController.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseDecisionRunner.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseGuardInterrogationTarget2D.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseInterestInput2D.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseInterestObject2D.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseInterestSpriteHighlighter.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseInterestTextBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseInterrogationBinder.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseReconstructionBinder.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseRelevantObjectGate.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/CaseRuntimeState.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/RuneShardInventory.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/CaseDebugPanel.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/CaseDecisionPanelVisibility.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/CaseInterestInspectionUI.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/CaseObjectiveBannerUpdater.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/DetectiveNarratorRequest.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/Room404DecisionFlow.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/Room404EidolonSession.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/Room404EntranceButton.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/Room404SceneController.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/Room404TextBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/Room404UnlockGate.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Cases/Runtime/UI/TypingAudioLoop.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Chat/Runtime/GemmaChatBootstrap.cs` | `Game/Chat/GemmaChatBootstrap.cs` + `Scenes/Test/GemmaChatTest.tscn` | done | Instances `Scenes/UI/GemmaChat.tscn` and sets typed properties instead of `SetPrivateField`. |
| `Assets/G3MM4/Gameplay/Chat/Runtime/GemmaChatManager.cs` | `Game/Chat/GemmaChatManager.cs` | done | Verified a send → streamed answer round trip with a screenshot. |
| `Assets/G3MM4/Gameplay/Chat/Runtime/GemmaChatUI.cs` | `Game/Chat/GemmaChatUI.cs` + `Scenes/UI/GemmaChat.tscn` + `Scenes/UI/ChatMessageBubble.tscn` | done | UI built in the scene instead of from code; same colors, texts and sizes (no bold button font). |
| `Assets/G3MM4/Gameplay/Detective/Data/DetectiveCommunicatorConfig.cs` | `godot/Game/Detective/Data/DetectiveCommunicatorConfig.cs`; Core `Detective/IDetectiveCommunicatorConfig.cs`, `DetectiveCommunicatorDefaults.cs` | done | Stored fields are `HintsPerCaseRaw`/`PersonaRaw`; `HintsPerCase`/`Persona` apply the Unity clamp and fallback. |
| `Assets/G3MM4/Gameplay/Detective/Data/DetectiveQuestionKind.cs` | `godot/Core/Detective/DetectiveQuestionKind.cs` | done |  |
| `Assets/G3MM4/Gameplay/Detective/Data/DetectiveQuickQuestion.cs` | `godot/Core/Detective/DetectiveQuickQuestion.cs`, `godot/Game/Detective/Data/DetectiveQuickQuestionData.cs` | done | Core value struct; the resource stores one. |
| `Assets/G3MM4/Gameplay/Detective/Runtime/DetectiveContextCollector.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Detective/Runtime/DetectiveHintBudget.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Detective/Runtime/DetectivePromptBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Detective/Runtime/DetectivePromptContext.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Detective/Runtime/UI/DetectiveCommunicatorUI.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Inference/Runtime/Diagnostics/AndroidApiProbe.cs` | `Game/Inference/Diagnostics/AndroidApiProbe.cs` | done | Reflection runs in the G3MM4LiteRtLm plugin (`classExists`/`classMethods`). Not device-tested. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/Diagnostics/InferenceProbeReport.cs` | `Core/Inference/Diagnostics/InferenceProbeReport.cs` | done |  |
| `Assets/G3MM4/Gameplay/Inference/Runtime/Diagnostics/InferenceSmokeTest.cs` | `Game/Inference/Diagnostics/InferenceSmokeTest.cs` + `Scenes/Test/AndroidInferenceTest.tscn` | done | OnGUI replaced by real Control nodes. Desktop run verified against Ollama (3/3); not device-tested. Memory via the plugin's `processPssKb`. Headless live check: `Game/Inference/Diagnostics/InferenceSmokeRunner.cs` + `Scenes/Test/InferenceSmoke.tscn`. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/GemmaEngine.cs` | `Game/Inference/GemmaEngine.cs` + `Scenes/System/GemmaEngine.tscn` | done | Ollama off-device; on Android (`OS.HasFeature("android")`) an `OnDeviceEngineCore` over the G3MM4LiteRtLm plugin. Android path compiles but is not device-tested. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/IInferenceEngine.cs` | `Core/Inference/IInferenceEngine.cs` | done | Same members and signatures. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/InferenceConfig.cs` | `Core/Inference/InferenceConfig.cs` | done | Struct + enums unchanged. Nodes export its fields one by one (Godot cannot export a struct). |
| `Assets/G3MM4/Gameplay/Inference/Runtime/InferenceEngineBase.cs` | `Core/Inference/InferenceEngineCore.cs` + `Game/Inference/InferenceEngineBase.cs` | done | Logic in the engine-free core (tested); the node holds the exports, forwards `IInferenceEngine` and adds `Active`/`Find`. Unloads on free, not on exit tree, so reparenting keeps the model. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/LiteRtLmClient.cs` | `Game/Inference/AndroidLlmPluginClient.cs` + `android/plugins/litertlm/…/LiteRtLmPlugin.kt` | done | Godot v2 Android plugin; compiles with Gradle 8.11 against litertlm-android 0.18.0 and godot 4.8.0. Not device-tested. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/MediaPipeEngine.cs` | `Game/Inference/MediaPipeEngine.cs` + `android/plugins/mediapipe/…/MediaPipePlugin.kt` | done | Optional plugin, packed only when its AAR is built. Pins tasks-genai 0.10.24 at compile time instead of Unity's by-name JNI fallbacks. Not device-tested. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/MediaPipeJni.cs` | `Game/Inference/AndroidLlmPluginClient.cs`, `Core/Inference/AndroidRuntime.cs` | done | JNI helpers are unneeded with a Kotlin plugin; class names and settings moved to `AndroidRuntime`. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/OllamaEngine.cs` | `Core/Inference/OllamaEngineCore.cs` + `Game/Inference/OllamaEngine.cs` | done | HTTP, NDJSON streaming, `format` schema and fallback ported as-is; verified live (InferenceSmoke). |
| `Assets/G3MM4/Gameplay/Inference/Runtime/OllamaErrors.cs` | `Core/Inference/OllamaErrors.cs` | done |  |
| `Assets/G3MM4/Gameplay/Inference/Runtime/OllamaJson.cs` | `Core/Inference/OllamaJson.cs` | done | Byte-identical logic. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/OllamaRequestBuilder.cs` | `Core/Inference/OllamaRequestBuilder.cs` | done | Body locked by `OllamaRequestBuilderTests`. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/StreamingAssetsResolver.cs` | `Game/Inference/ModelPathResolver.cs` | done | user:// first, then res:// on disk in the editor, else copies res:// (APK/PCK) to user://. Export filter must include `*.task, *.litertlm` if a model is bundled. Godot's user:// on Android is internal storage: `adb push` needs `run-as`. |
| `Assets/G3MM4/Gameplay/Inference/Runtime/StreamingCallbackCoordinator.cs` | `Core/Inference/StreamingCallbackCoordinator.cs` | done | Posts to the captured Godot SynchronizationContext; runs inline when there is none (tests). |
| `Assets/G3MM4/Gameplay/Inference/Runtime/StructuredOutputRetryLoop.cs` | `Core/Inference/StructuredOutputRetryLoop.cs` | done | JsonUtility → `LenientJson` (see PORTING.md, Inference access). |
| `Assets/G3MM4/Gameplay/Inference/Runtime/StubEngine.cs` | `Core/Inference/StubEngineCore.cs` + `Game/Inference/StubEngine.cs` | done | Same canned texts and delays; dev logs dropped. |
| `Assets/G3MM4/Gameplay/Interrogation/Data/HelpToken.cs` | `godot/Game/Interrogation/Data/HelpToken.cs`; Core `Interrogation/IHelpToken.cs`, `HelpTokenType.cs` | done |  |
| `Assets/G3MM4/Gameplay/Interrogation/Data/InterrogationDifficulty.cs` | `godot/Core/Interrogation/InterrogationDifficulty.cs` | done |  |
| `Assets/G3MM4/Gameplay/Interrogation/Data/NPCProfile.cs` | `godot/Game/Interrogation/Data/NPCProfile.cs`; Core `Interrogation/INpcProfile.cs`, `NPCRole.cs`, `NPCDisposition.cs`, `NpcSystemPrompt.cs` | done | `_systemPrompt` is stored as `LegacySystemPrompt`, so `SystemPrompt` keeps Unity's meaning (resolved prompt). Portrait is a `Texture2D` on the resource only. |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/EidolonNarrativeDirectives.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationAssistParser.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationAssistPromptBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationAssistRequester.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationDifficultySession.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationGrammarFilter.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationLoadoutContext.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationLoadoutEffects.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationPromptBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationResponse.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationSessionResetter.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationTest.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationTurnContext.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/InterrogationWordBankText.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/ChatBubble.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/HelpTokenTile.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/InterrogationAssistController.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/InterrogationChatView.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/InterrogationCooperationBar.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/InterrogationGameUI.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/InterrogationHackButton.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Runtime/UI/InterrogationStatusPresenter.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Data/CaseAvailability.cs` | `godot/Core/Lobby/CaseAvailability.cs` | done |  |
| `Assets/G3MM4/Gameplay/Lobby/Data/LobbyCaseRegistry.cs` | `godot/Game/Lobby/Data/LobbyCaseRegistry.cs`, `LobbyCaseEntryData.cs`; Core `Lobby/ILobbyCaseRegistry.cs`, `LobbyCaseEntry.cs`, `LobbyCaseRules.cs` | done | Logic in `LobbyCaseRules` (extension methods); the resource keeps the Unity instance methods. A null prerequisite still fails the gate. |
| `Assets/G3MM4/Gameplay/Lobby/Data/LobbyState.cs` | `godot/Core/Lobby/LobbyState.cs`, `LobbyStateJson.cs` | done | Same field names and JSON schema. `LobbyStateJson` also holds `MigrateIfNeeded` from `LobbySaveService` (the file IO stays with the Lobby port). |
| `Assets/G3MM4/Gameplay/Lobby/Data/MariusLineSet.cs` | `godot/Game/Lobby/Data/MariusLineSet.cs`; Core `Lobby/IMariusLineSet.cs` | done |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/LobbyController.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/LobbyLoadoutController.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/LobbyReturnBridge.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/LobbySaveService.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/MariusGreetingPicker.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/CaseSelectionButton.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/DifficultySelector.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/LobbyCaseFileView.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/LobbyEnterTransition.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/LobbyLoadoutPanel.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/LobbyStatsPanel.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/LobbyUI.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/MariusGreeting.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Runtime/UI/ShardLoadoutRow.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Player/Runtime/ClickToMoveCharacterController.cs` | `godot/Game/Player/ClickToMoveCharacterController.cs` | done | RigidBody2D; motion in `_IntegrateForces`. Ground = physics layer 9 (same bit 256). `_camera`/`_maxRayDistance` dropped: a point query under the canvas transform replaces the ray. `_isMovingParameter` string → `CharacterAnimator.IsMoving`. Debug target drawn with Debug > Visible Collision Shapes. Unwired `Sprite`/`Animator`/`FootstepAudio` fall back to the first `AnimatedSprite2D`/`CharacterAnimator` below and the first child `AudioStreamPlayer` (Unity's `GetComponentInChildren`). Free2D's `MovePosition` is a velocity that covers the step, so the solver sweeps it. |
| `Assets/G3MM4/Gameplay/Player/Runtime/ClickToMoveMotion.cs` | `godot/Core/Player/ClickToMoveMotion.cs` | done | Engine-free; returns a `MotionStep` the node applies. Tests in `Tests/Player/ClickToMoveMotionTests.cs`. |
| `Assets/G3MM4/Gameplay/Player/Runtime/PointerInputReader.cs` | `godot/Game/Player/PointerInputReader.cs` | done | `pointer_press` InputMap action (left mouse; touch via mouse emulation). Event-based: callers pass their `InputEvent`. `TryGetPointerWithPress(event, …)` is the hover + click read (motion or button events), `GetPointerPosition(viewport)` the per-frame hover position. Over-UI = `_UnhandledInput` or `IsPointerOverUi(viewport)`. Unity counted any raycast-target graphic as UI; `_UnhandledInput` is blocked only by Controls with `mouse_filter` Stop, so ported panels that blocked world clicks need Stop. |
| `Assets/G3MM4/Gameplay/Player/Runtime/SpriteReflection.cs` | `godot/Game/Player/SpriteReflection.cs` | done | Sprite2D copying the source AnimatedSprite2D frame texture and flip, process priority 100 (LateUpdate). |
| `Assets/G3MM4/Gameplay/Prompts/Data/PromptAsset.cs` | `godot/Game/Prompts/Data/PromptAsset.cs`; Core `Prompts/IPromptAsset.cs`, `PromptRawBuilder.cs` | done | `BuildRaw` writes `\n` line ends on every platform (Unity used the OS newline, `\n` on Linux/Android). |
| `Assets/G3MM4/Gameplay/Prompts/Runtime/PromptTemplateRenderer.cs` | `godot/Core/Prompts/PromptTemplateRenderer.cs` | done | Both overloads; the asset one takes `IPromptAsset` (null renders empty). |
| `Assets/G3MM4/Gameplay/Reconstruction/Data/ReconstructionPuzzle.cs` | `godot/Game/Reconstruction/Data/ReconstructionPuzzle.cs`; Core `Reconstruction/IReconstructionPuzzle.cs`, `ReconstructionSentences.cs` | done |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionBankBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionEvaluator.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionFeedbackText.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionResult.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionTokenizer.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/UI/ReconstructionGameUI.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/UI/ReconstructionTileBoard.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Data/RuneShard.cs` | `godot/Game/Shards/Data/RuneShard.cs`; Core `Shards/IRuneShard.cs`, `RuneShardCategory.cs`, `RuneShardRarity.cs`, `RuneShardState.cs` | done |  |
| `Assets/G3MM4/Gameplay/Shards/Data/RuneShardCatalog.cs` | `godot/Game/Shards/Data/RuneShardCatalog.cs`; Core `Shards/IRuneShardCatalog.cs`, `RuneShardLookup.cs` | done |  |
| `Assets/G3MM4/Gameplay/Shards/Data/ShardLoadoutConfig.cs` | `godot/Game/Shards/Data/ShardLoadoutConfig.cs`; Core `Shards/IShardLoadoutConfig.cs` | done | `CreateLoadout()` is not ported yet: it needs `ShardLoadout` (Shards runtime). The interface exposes the four costs so that port can build it. |
| `Assets/G3MM4/Gameplay/Shards/Data/ShardSynergy.cs` | `godot/Core/Shards/ShardSynergy.cs`, `godot/Game/Shards/Data/ShardSynergyData.cs` | done | Core value struct with the same constructors and clamps; the resource stores one. |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardLoadout.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardLoadoutSession.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardLoadoutSnapshot.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardSynergyEffectText.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardSynergyResolver.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shared/Runtime/CameraFollow2D.cs` | `godot/Game/Shared/CameraFollow2D.cs` | done | Extends Camera2D. Limits in px (-250/100). Adds `OrthographicSize` (Unity camera size) → zoom. SmoothDamp ported to Core. Works in global space. |
| `Assets/G3MM4/Gameplay/Shared/Runtime/ParallaxLayer2D.cs` | `godot/Game/Shared/ParallaxLayer2D.cs` | done | Extends Sprite2D; adds `PixelsPerUnit` export since scale carries PPU. Math in `Core/Shared/ParallaxMath.cs`. Works in global space. |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/ButtonClickAudio.cs` | `godot/Game/Shared/UI/ButtonClickAudio.cs` | done | Child node of a BaseButton; ready-made `Scenes/UI/ButtonClickAudio.tscn` with the pop clip, 0.8 volume, 0.94–1.06 pitch. |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/ButtonClickAudioBus.cs` | `godot/Game/Shared/UI/ButtonClickAudioBus.cs` | done | AudioStreamPlayer + AudioStreamPolyphonic (PlayOneShot with per-voice volume/pitch); found via static or group `button_click_audio_bus`. |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/CanvasFadeIn.cs` | `godot/Game/Shared/UI/CanvasFadeIn.cs` | done | Full-rect last child of the screen root: fades the parent Modulate and blocks clicks until done (no CanvasGroup in Godot). |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/SpriteTintCache.cs` | `godot/Game/Shared/UI/SpriteTintCache.cs` | done | SpriteRenderer.color → SelfModulate on Sprite2D/AnimatedSprite2D under the host (host included). |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/UIAmbientMotes.cs` | `godot/Game/Shared/UI/UIAmbientMotes.cs` | done | Control drawing motes in `_Draw` instead of spawning Images; Y flipped (rise = -Y). |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/UIHoverScale.cs` | `godot/Game/Shared/UI/UIHoverScale.cs` | done | Child node of the Control; pivot centred. OnDisable → hidden resets. |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/UIKenBurns.cs` | `godot/Game/Shared/UI/UIKenBurns.cs` | done | Child node of the Control; drift default (14, -6) because Y is down. Pivot and base position are re-read when the layout moves or resizes the image (and when a parent container sorts), as Unity's pivot and anchoredPosition followed the layout. |
| `Assets/G3MM4/Gameplay/Translation/Runtime/TranslationDirection.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/TranslationPromptBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/TranslationPuzzle.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/TranslationPuzzleRequester.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/TranslationPuzzleTest.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslatableTextBinder.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslatableTextButton.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslationAnswerEvaluator.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslationCanvasVisibility.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslationGameUI.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslationPuzzleTextParser.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/TranslationTracerTimer.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/WordDropZone.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Translation/Runtime/UI/WordTile.cs` |  | todo |  |

## Editor scripts

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/G3MM4/Editor/Case01/Case01HotelAtmosphere.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case01/Case01HotelHudBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case01/Case01HotelLookBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case01/Case01HotelProps.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02Seeder.cs` | `godot/Tools/convert_unity_data.py` | n/a | Replaced by converting the committed Case02 assets. `convert_unity_data.py --check-seeders` compares: everything matches except `_objectives`, where the seeder adds `obj_reconstruct_extraction` (ReconstructScene → `Case02_Extraction`) that the stale committed asset lacks. The converter takes `_objectives` from the seeder (`SEEDER_OVER_ASSET`), as a Unity build after `Seed Case02 (full)` has them. |
| `Assets/G3MM4/Editor/Case02/Case02SeederCaseData.cs` | `godot/Tools/convert_unity_data.py` | n/a | Replaced by converting the committed Case02 assets. `convert_unity_data.py --check-seeders` compares: everything matches except `_objectives`, where the seeder adds `obj_reconstruct_extraction` (ReconstructScene → `Case02_Extraction`) that the stale committed asset lacks. The converter takes `_objectives` from the seeder (`SEEDER_OVER_ASSET`), as a Unity build after `Seed Case02 (full)` has them. |
| `Assets/G3MM4/Editor/Case02/Case02SeederNpcData.cs` | `godot/Tools/convert_unity_data.py` | n/a | Replaced by converting the committed Case02 assets. `convert_unity_data.py --check-seeders` compares: everything matches except `_objectives`, where the seeder adds `obj_reconstruct_extraction` (ReconstructScene → `Case02_Extraction`) that the stale committed asset lacks. The converter takes `_objectives` from the seeder (`SEEDER_OVER_ASSET`), as a Unity build after `Seed Case02 (full)` has them. |
| `Assets/G3MM4/Editor/Case02/Case02SeederShardData.cs` | `godot/Tools/convert_unity_data.py` | n/a | Replaced by converting the committed Case02 assets. `convert_unity_data.py --check-seeders` compares: everything matches except `_objectives`, where the seeder adds `obj_reconstruct_extraction` (ReconstructScene → `Case02_Extraction`) that the stale committed asset lacks. The converter takes `_objectives` from the seeder (`SEEDER_OVER_ASSET`), as a Unity build after `Seed Case02 (full)` has them. |
| `Assets/G3MM4/Editor/Case02/Case02TestSceneBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02TestSceneSystems.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02TestSceneUI.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02TestSceneWorld.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03Seeder.cs` | `godot/Tools/unity_data/seeders.py` → `godot/Data/{RuneShards,NPCs,Prompts/Interrogation}/Case03/`, `godot/Data/Cases/Case03_RoboDistritoVapor.tres` | done | No Case03 .asset exists in Unity; the converter evaluates the seeder literals and writes what `Seed Case03 (full)` would. Not added to the registry or catalog (their committed assets predate Case03). |
| `Assets/G3MM4/Editor/Case03/Case03SeederCaseData.cs` | `godot/Tools/unity_data/seeders.py` → `godot/Data/{RuneShards,NPCs,Prompts/Interrogation}/Case03/`, `godot/Data/Cases/Case03_RoboDistritoVapor.tres` | done | No Case03 .asset exists in Unity; the converter evaluates the seeder literals and writes what `Seed Case03 (full)` would. Not added to the registry or catalog (their committed assets predate Case03). |
| `Assets/G3MM4/Editor/Case03/Case03SeederNpcData.cs` | `godot/Tools/unity_data/seeders.py` → `godot/Data/{RuneShards,NPCs,Prompts/Interrogation}/Case03/`, `godot/Data/Cases/Case03_RoboDistritoVapor.tres` | done | No Case03 .asset exists in Unity; the converter evaluates the seeder literals and writes what `Seed Case03 (full)` would. Not added to the registry or catalog (their committed assets predate Case03). |
| `Assets/G3MM4/Editor/Case03/Case03SeederShardData.cs` | `godot/Tools/unity_data/seeders.py` → `godot/Data/{RuneShards,NPCs,Prompts/Interrogation}/Case03/`, `godot/Data/Cases/Case03_RoboDistritoVapor.tres` | done | No Case03 .asset exists in Unity; the converter evaluates the seeder literals and writes what `Seed Case03 (full)` would. Not added to the registry or catalog (their committed assets predate Case03). |
| `Assets/G3MM4/Editor/Case03/Case03TestSceneBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03TestSceneSystems.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03TestSceneUI.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03TestSceneWorld.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Detective/DetectiveCommunicatorPrefabBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Detective/DetectiveCommunicatorSceneInstaller.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Detective/DetectiveCommunicatorSeeder.cs` | `godot/Tools/unity_data/seeders.py` → `godot/Data/Detective/DetectiveCommunicatorConfig.tres` | done | No .asset in Unity; built from the seeder. |
| `Assets/G3MM4/Editor/GemmaSetupWindow.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Inference/AndroidInferenceTestSceneBuilder.cs` | `Scenes/Test/AndroidInferenceTest.tscn` | n/a | Scene builder replaced by the `.tscn`. |
| `Assets/G3MM4/Editor/Inference/AndroidSetupChecker.cs` | `addons/g3mm4_android_llm/AndroidSetupChecker.cs` | done | Tool menu "G3MM4: Check Android Setup". Checks model, built AAR, Android export preset (Gradle build, arm64, min SDK) and test scene; IL2CPP has no Godot counterpart. |
| `Assets/G3MM4/Editor/Interrogation/InterrogationAssistStyle.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Interrogation/InterrogationAssistUIBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Interrogation/InterrogationHeaderBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Interrogation/InterrogationLayoutBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Interrogation/InterrogationUISetup.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Lobby/LobbyAmbienceBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Lobby/LobbyCaseButtonPrefabBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Lobby/LobbyCaseFileBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Lobby/LobbyDifficultyUIBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Lobby/LobbyLoadoutUIBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Lobby/LobbyRegistrySeeder.cs` | `godot/Data/Lobby/LobbyCaseRegistry.tres` (converted) | todo | Converted from the committed asset (Case01 always available, Case02 gated). Pending the Case03 scene port (`Case03TestSceneBuilder` row): then run `convert_unity_data.py --register-case03`, which adds Case03 as a third, gated entry like the seeder. Until then a registry entry would offer a case whose scene (`Case03Test`) exists in neither engine. |
| `Assets/G3MM4/Editor/Lobby/LobbySceneBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Lobby/LobbyStyle.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Lobby/LobbyUIBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Reconstruction/ReconstructionPuzzleSeeder.cs` | `godot/Tools/unity_data/seeders.py` → `godot/Data/Reconstruction/*.tres` | done | No .asset in Unity; both puzzles built from the seeder. |
| `Assets/G3MM4/Editor/Reconstruction/ReconstructionTestSceneBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Reconstruction/ReconstructionUIPrefabBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Shards/ShardLoadoutSeeder.cs` | `godot/Data/Shards/*.tres` (converted) | todo | Converted from the committed assets: the catalog lists the 22 Case01/Case02 shards. Pending the Case03 scene port (`Case03TestSceneBuilder` row): then run `convert_unity_data.py --register-case03`, which rebuilds it from every RuneShard by `RuneId` ordinal, as `SeedCatalog` does (36 shards). `ValidateData` fails if a registered case offers a shard the catalog lacks. |
| `Assets/G3MM4/Editor/Utilities/EditorUIFactory.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/G3MM4AnimationClipFactory.cs` | `godot/Tools/convert_unity_anims.py` | n/a | Editor tool; its clips are converted to SpriteFrames by the script. |
| `Assets/G3MM4/Editor/Utilities/G3MM4AnimatorControllerBuilder.cs` | `godot/Core/Player/CharacterAnimatorStateMachine.cs` | n/a | Editor tool; the controller it builds runs as CharacterAnimatorStateMachine + CharacterAnimator. |
| `Assets/G3MM4/Editor/Utilities/G3MM4PrefabCreator.cs` | `godot/Scenes/Characters/G3MM4.tscn` | n/a | Editor tool; replaced by the hand-written scene. |
| `Assets/G3MM4/Editor/Utilities/GameFontApplier.cs` | `godot/UI/G3MM4Theme.tres` | n/a | Editor tool; the Theme gives Rajdhani by default and Cinzel via `TitleLabel`/`HeaderLabel`/`DisplayButton` variations. |
| `Assets/G3MM4/Editor/Utilities/GameFonts.cs` | `godot/UI/G3MM4Theme.tres` | n/a | TMP SDF assets are unnecessary: Godot renders the TTFs in `godot/Fonts` directly. TMP's `<i>` slant (`italicStyle: 35`) is the theme's RichTextLabel `italics_font`/`bold_italics_font`, FontVariations slanted 0.35. |
| `Assets/G3MM4/Editor/Utilities/InferenceDefaultsApplier.cs` | — | n/a | Creates no data asset: it writes MaxTokens 512, Temperature 0.8, TopK 40, seed 0, backend Auto into engine components of scenes/prefabs. Those defaults belong in the Inference engine port. |
| `Assets/G3MM4/Editor/Utilities/InitialDataAssetCreator.cs` | `godot/Tools/convert_unity_data.py` | n/a | Replaced by the conversion: everything it creates is in the committed Case01 assets. |
| `Assets/G3MM4/Editor/Utilities/PromptAssetSeeder.cs` | `godot/Tools/convert_unity_data.py` | n/a | Replaced by the conversion: the four prompts and their NPC wiring are in the committed assets. |
| `Assets/G3MM4/Editor/Utilities/Room404FlowSetup.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/Room404SceneBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/Room404UIFactory.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/Room404VesperVisuals.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/SceneDebug.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/TranslationUISetup.cs` |  | todo |  |

## Tests

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/G3MM4/Tests/EditMode/Case03DesignDataTests.cs` | `godot/Tests/Cases/Case03DesignDataTests.cs` | done | Reads the converted Case03 .tres (via `Tests/Support/TresFile.cs`) instead of the seeder tables, which no longer exist in Godot. |
| `Assets/G3MM4/Tests/EditMode/CaseDataBriefingTests.cs` | `godot/Tests/Cases/CaseDataBriefingTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/CaseInterestTextBuilderTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/DetectiveHintBudgetTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/DetectivePromptBuilderTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/EidolonQuestionClassifierTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/InferenceProbeReportTests.cs` | `Tests/Inference/InferenceProbeReportTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/InterrogationAssistParserTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/InterrogationGrammarFilterTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/InterrogationLoadoutContextTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/InterrogationLoadoutEffectsTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/InterrogationPromptBuilderTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/InterrogationWordBankTextTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/LobbyCaseRegistryNullPrereqTests.cs` | `godot/Tests/Lobby/LobbyCaseRegistryNullPrereqTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/LobbyCaseRegistryTests.cs` | `godot/Tests/Lobby/LobbyCaseRegistryTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/LobbyStateMarkCompletedTests.cs` | `godot/Tests/Lobby/LobbyStateMarkCompletedTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/LobbyStateTests.cs` | `godot/Tests/Lobby/LobbyStateTests.cs` | done | Migration tests parse with `LobbyStateJson` instead of `JsonUtility`. |
| `Assets/G3MM4/Tests/EditMode/MariusGreetingPickerTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/OllamaEngineResponseParserTests.cs` | `Tests/Inference/OllamaEngineResponseParserTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/OllamaJsonEscapeTests.cs` | `Tests/Inference/OllamaJsonEscapeTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/PromptTemplateRendererTests.cs` | `godot/Tests/Prompts/PromptTemplateRendererTests.cs` | done | The nine Unity tests, plus two for the `IPromptAsset` overload. |
| `Assets/G3MM4/Tests/EditMode/ReconstructionBankBuilderTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ReconstructionEvaluatorTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ReconstructionFeedbackTextTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ReconstructionTokenizerTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/Room404UnlockGateTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ShardLoadoutTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ShardSynergyResolverTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ShardTestFactory.cs` | `godot/Tests/Shards/ShardTestFactory.cs` | done | Builds `FakeRuneShard`s (`Tests/Support/Fakes.cs`); `DestroyAll` is a no-op. |
| `Assets/G3MM4/Tests/EditMode/StructuredOutputExtractJsonTests.cs` | `Tests/Inference/StructuredOutputExtractJsonTests.cs` | done | New Core tests too: `LenientJsonTests`, `OllamaRequestBuilderTests`, `InferenceEngineCoreTests`. |
| `Assets/G3MM4/Tests/EditMode/TestTypeLookup.cs` | — | n/a | Tests call Core directly; no reflection lookup needed. |
| `Assets/G3MM4/Tests/EditMode/TranslationDirectionPromptTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/TranslationPromptBuilderTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/TranslationPuzzleTextParserTests.cs` |  | todo |  |

## Scenes

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/Gemma/Scenes/Lobby.unity` |  | todo |  |
| `Assets/Gemma/Scenes/Prototype/SampleScene.unity` |  | todo |  |
| `Assets/Gemma/Scenes/Prototype/algo.unity` |  | todo |  |
| `Assets/Gemma/Scenes/Test/Case01Room404.unity` |  | todo |  |
| `Assets/Gemma/Scenes/Test/Case01Test.unity` |  | todo |  |
| `Assets/Gemma/Scenes/Test/Case02Test.unity` |  | todo |  |
| `Assets/Gemma/Scenes/Test/InterrogationTest.unity` |  | todo |  |
| `Assets/Gemma/Scenes/Test/TranslationTest.unity` |  | todo |  |

## Prefabs

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/Gemma/Prefabs/BaseScene.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/Characters/G3MM4.prefab` | `godot/Scenes/Characters/G3MM4.tscn` | done | Root scale 2.397 lives on a `Rig` child (physics bodies must not be scaled); capsule baked at that scale. Unity's `m_Interpolate: 1` is project-wide `physics/common/physics_interpolation`; `CameraFollow2D` blends the target's last two tick positions (Godot 2D has no interpolated getter), and nodes moved in `_Process` (camera, parallax, UI helpers) turn interpolation off. |
| `Assets/Gemma/Prefabs/Lobby/CaseSelectionButton.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/Lobby/ShardLoadoutRow.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/PrototypeUI/InterrogationUI.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/PrototypeUI/TranslationUI.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/System/EventSystem.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/System/InferenceEngine.prefab` |  | todo | Engine part ported as `Scenes/System/GemmaEngine.tscn` (same settings); the InterrogationGameUI part belongs to the Interrogation port. |
| `Assets/Gemma/Prefabs/System/InterrogationUI.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/System/UIAudioBus.prefab` | `godot/Scenes/UI/UIAudioBus.tscn` | done |  |
| `Assets/Gemma/Prefabs/UI/CaseInterestInspectionUI.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/UI/ChatBubble.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/UI/HelpTokenTile.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/UI/TranslationUI.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/UI/WordSlot.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/UI/WordTile.prefab` |  | todo |  |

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
