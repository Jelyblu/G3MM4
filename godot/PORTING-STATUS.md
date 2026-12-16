# Porting status

One row per Unity item. Fill `Godot` with the path that replaces it, or `—` plus the reason in `Notes`. Status: `todo`, `done`, `n/a`.

## Runtime scripts

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/G3MM4/Gameplay/Cases/Data/CaseData.cs` |  | todo |  |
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
| `Assets/G3MM4/Gameplay/Detective/Data/DetectiveCommunicatorConfig.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Detective/Data/DetectiveQuestionKind.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Detective/Data/DetectiveQuickQuestion.cs` |  | todo |  |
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
| `Assets/G3MM4/Gameplay/Interrogation/Data/HelpToken.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Data/InterrogationDifficulty.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Interrogation/Data/NPCProfile.cs` |  | todo |  |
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
| `Assets/G3MM4/Gameplay/Lobby/Data/CaseAvailability.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Data/LobbyCaseRegistry.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Data/LobbyState.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Lobby/Data/MariusLineSet.cs` |  | todo |  |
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
| `Assets/G3MM4/Gameplay/Player/Runtime/ClickToMoveCharacterController.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Player/Runtime/ClickToMoveMotion.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Player/Runtime/PointerInputReader.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Player/Runtime/SpriteReflection.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Prompts/Data/PromptAsset.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Prompts/Runtime/PromptTemplateRenderer.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Data/ReconstructionPuzzle.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionBankBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionEvaluator.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionFeedbackText.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionResult.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/ReconstructionTokenizer.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/UI/ReconstructionGameUI.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Reconstruction/Runtime/UI/ReconstructionTileBoard.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Data/RuneShard.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Data/RuneShardCatalog.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Data/ShardLoadoutConfig.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Data/ShardSynergy.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardLoadout.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardLoadoutSession.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardLoadoutSnapshot.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardSynergyEffectText.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shards/Runtime/ShardSynergyResolver.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shared/Runtime/CameraFollow2D.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shared/Runtime/ParallaxLayer2D.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/ButtonClickAudio.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/ButtonClickAudioBus.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/CanvasFadeIn.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/SpriteTintCache.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/UIAmbientMotes.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/UIHoverScale.cs` |  | todo |  |
| `Assets/G3MM4/Gameplay/Shared/Runtime/UI/UIKenBurns.cs` |  | todo |  |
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
| `Assets/G3MM4/Editor/Case02/Case02Seeder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02SeederCaseData.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02SeederNpcData.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02SeederShardData.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02TestSceneBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02TestSceneSystems.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02TestSceneUI.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case02/Case02TestSceneWorld.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03Seeder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03SeederCaseData.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03SeederNpcData.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03SeederShardData.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03TestSceneBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03TestSceneSystems.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03TestSceneUI.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Case03/Case03TestSceneWorld.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Detective/DetectiveCommunicatorPrefabBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Detective/DetectiveCommunicatorSceneInstaller.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Detective/DetectiveCommunicatorSeeder.cs` |  | todo |  |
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
| `Assets/G3MM4/Editor/Lobby/LobbyRegistrySeeder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Lobby/LobbySceneBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Lobby/LobbyStyle.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Lobby/LobbyUIBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Reconstruction/ReconstructionPuzzleSeeder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Reconstruction/ReconstructionTestSceneBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Reconstruction/ReconstructionUIPrefabBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Shards/ShardLoadoutSeeder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/EditorUIFactory.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/G3MM4AnimationClipFactory.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/G3MM4AnimatorControllerBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/G3MM4PrefabCreator.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/GameFontApplier.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/GameFonts.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/InferenceDefaultsApplier.cs` | — | n/a | Defaults are the exported property defaults and `Scenes/System/GemmaEngine.tscn`. Note: the applier wrote MaxTokens 512 but was never re-run; scenes and prefab hold 2048, which is what was ported. |
| `Assets/G3MM4/Editor/Utilities/InitialDataAssetCreator.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/PromptAssetSeeder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/Room404FlowSetup.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/Room404SceneBuilder.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/Room404UIFactory.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/Room404VesperVisuals.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/SceneDebug.cs` |  | todo |  |
| `Assets/G3MM4/Editor/Utilities/TranslationUISetup.cs` |  | todo |  |

## Tests

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/G3MM4/Tests/EditMode/Case03DesignDataTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/CaseDataBriefingTests.cs` |  | todo |  |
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
| `Assets/G3MM4/Tests/EditMode/LobbyCaseRegistryNullPrereqTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/LobbyCaseRegistryTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/LobbyStateMarkCompletedTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/LobbyStateTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/MariusGreetingPickerTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/OllamaEngineResponseParserTests.cs` | `Tests/Inference/OllamaEngineResponseParserTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/OllamaJsonEscapeTests.cs` | `Tests/Inference/OllamaJsonEscapeTests.cs` | done |  |
| `Assets/G3MM4/Tests/EditMode/PromptTemplateRendererTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ReconstructionBankBuilderTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ReconstructionEvaluatorTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ReconstructionFeedbackTextTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ReconstructionTokenizerTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/Room404UnlockGateTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ShardLoadoutTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ShardSynergyResolverTests.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/ShardTestFactory.cs` |  | todo |  |
| `Assets/G3MM4/Tests/EditMode/StructuredOutputExtractJsonTests.cs` | `Tests/Inference/StructuredOutputExtractJsonTests.cs` | done | New Core tests too: `LenientJsonTests`, `OllamaRequestBuilderTests`, `InferenceEngineCoreTests`. |
| `Assets/G3MM4/Tests/EditMode/TestTypeLookup.cs` |  | todo |  |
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
| `Assets/Gemma/Prefabs/Characters/G3MM4.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/Lobby/CaseSelectionButton.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/Lobby/ShardLoadoutRow.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/PrototypeUI/InterrogationUI.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/PrototypeUI/TranslationUI.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/System/EventSystem.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/System/InferenceEngine.prefab` |  | todo | Engine part ported as `Scenes/System/GemmaEngine.tscn` (same settings); the InterrogationGameUI part belongs to the Interrogation port. |
| `Assets/Gemma/Prefabs/System/InterrogationUI.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/System/UIAudioBus.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/UI/CaseInterestInspectionUI.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/UI/ChatBubble.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/UI/HelpTokenTile.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/UI/TranslationUI.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/UI/WordSlot.prefab` |  | todo |  |
| `Assets/Gemma/Prefabs/UI/WordTile.prefab` |  | todo |  |

## Data assets

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/Gemma/Data/Cases/Case01_VotosDeCristal.asset` |  | todo |  |
| `Assets/Gemma/Data/Cases/Case02_EcosEnLaCarne.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/could.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/explain.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/hidden.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/however.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/information.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/location.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/negotiate.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/perhaps.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/please.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/provide.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/secure.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/server.asset` |  | todo |  |
| `Assets/Gemma/Data/HelpTokens/therefore.asset` |  | todo |  |
| `Assets/Gemma/Data/Lobby/LobbyCaseRegistry.asset` |  | todo |  |
| `Assets/Gemma/Data/Lobby/MariusLobbyLines.asset` |  | todo |  |
| `Assets/Gemma/Data/NPCs/Aegis-7.asset` |  | todo |  |
| `Assets/Gemma/Data/NPCs/Case02/Dr_Solace_Verrin.asset` |  | todo |  |
| `Assets/Gemma/Data/NPCs/Case02/Kade_Filament.asset` |  | todo |  |
| `Assets/Gemma/Data/NPCs/Case02/Ori-8.asset` |  | todo |  |
| `Assets/Gemma/Data/NPCs/Eidolon-404.asset` |  | todo |  |
| `Assets/Gemma/Data/NPCs/Marius.asset` |  | todo |  |
| `Assets/Gemma/Data/Prompts/Cases/marius_detective_default.asset` |  | todo |  |
| `Assets/Gemma/Data/Prompts/Interrogation/Case02/npc_kade_default.asset` |  | todo |  |
| `Assets/Gemma/Data/Prompts/Interrogation/Case02/npc_ori8_default.asset` |  | todo |  |
| `Assets/Gemma/Data/Prompts/Interrogation/Case02/npc_solace_default.asset` |  | todo |  |
| `Assets/Gemma/Data/Prompts/Interrogation/npc_aegis_default.asset` |  | todo |  |
| `Assets/Gemma/Data/Prompts/Interrogation/npc_eidolon_default.asset` |  | todo |  |
| `Assets/Gemma/Data/Prompts/Interrogation/npc_kaito_default.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case01/BOOKED.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case01/CLEAN.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case01/ILLEGAL.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case01/ROOM.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case01/SERVICE.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case01/SURGERY.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case01/TWO GLASSES.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case01/WINE.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_be_advised.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_biometric_lock.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_blackout.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_cold_storage.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_consent.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_hereby.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_numb.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_protocol_delta.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_scalpel.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_side_effect.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_undergo.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_vitals.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_waiver.asset` |  | todo |  |
| `Assets/Gemma/Data/RuneShards/Case02/case02_whereas.asset` |  | todo |  |
| `Assets/Gemma/Data/Shards/RuneShardCatalog.asset` |  | todo |  |
| `Assets/Gemma/Data/Shards/ShardLoadoutConfig.asset` |  | todo |  |

## Animations

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/Gemma/Graphics/Characters/Aegis/Animations/A7Idle.anim` |  | todo |  |
| `Assets/Gemma/Graphics/Characters/Aegis/Animations/AegisIdle_0.controller` |  | todo |  |
| `Assets/Gemma/Graphics/Characters/Eidolon/EidolonIdle.anim` |  | todo |  |
| `Assets/Gemma/Graphics/Characters/Eidolon/EidolonIdle_0.controller` |  | todo |  |
| `Assets/Gemma/Graphics/Characters/G3MM4/Animations/G3MM4.controller` |  | todo |  |
| `Assets/Gemma/Graphics/Characters/G3MM4/Animations/G3MM4_Dance.anim` |  | todo |  |
| `Assets/Gemma/Graphics/Characters/G3MM4/Animations/G3MM4_Idle0.anim` |  | todo |  |
| `Assets/Gemma/Graphics/Characters/G3MM4/Animations/G3MM4_Idle1.anim` |  | todo |  |
| `Assets/Gemma/Graphics/Characters/G3MM4/Animations/G3MM4_Idle2.anim` |  | todo |  |
| `Assets/Gemma/Graphics/Characters/G3MM4/Animations/G3MM4_Walk.anim` |  | todo |  |
| `Assets/Gemma/Graphics/Scenarios/Anim/BG.anim` |  | todo |  |
| `Assets/Gemma/Graphics/Scenarios/Anim/LHBG_0.controller` |  | todo |  |

## Other assets

| Unity | Godot | Status | Notes |
|---|---|---|---|
| `Assets/Gemma/Physics/CharacterNoFriction.physicsMaterial2D` |  | todo |  |
| `Assets/Gemma/Rendering/Case01HotelVolume.asset` |  | todo |  |
| `Assets/Plugins/Android/LiteRtLmBridge.java` | `android/plugins/litertlm/src/main/java/com/g3mm4/inference/litertlm/LiteRtLmPlugin.kt` | done | Same Engine/Conversation calls, async on a worker with signals. |
| `Assets/Plugins/Android/README.txt` | — | n/a | Build steps are in `android/plugins/settings.gradle` and PORTING-STATUS. |
| `Assets/Plugins/Android/gradleTemplate.properties` | `android/plugins/gradle.properties` | done |  |
| `Assets/Plugins/Android/mainTemplate.gradle` | `android/plugins/*/build.gradle` + `addons/g3mm4_android_llm/AndroidLlmEditorPlugin.cs` | done | Dependencies declared by the export plugin; needs Use Gradle Build. |
