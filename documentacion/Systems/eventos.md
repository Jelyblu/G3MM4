---
type: reference
project: G3MM4
status: maintained
summary: Mapa generado de los eventos de C# y las señales de Godot conectadas desde código y en el editor — quién los declara, quién los lanza y quién se suscribe.
---

# Mapa de eventos

> [!warning] Archivo generado
> Lo escribe `python3 godot/Tools/event_map.py`; no se edita a mano. Hay que regenerarlo al
> añadir, quitar o cambiar un `event`, un `[Signal]`, un `?.Invoke(` o una suscripción
> (`+=`/`-=`, `Connect`, conexiones del editor). `python3 godot/Tools/event_map.py --check` sale
> con 1 si la estructura cambió; los números de línea pueden quedar corridos sin que falle.

Los sistemas hablan entre sí con eventos de C# (`event Action<T>`), y la UI con señales de
Godot (`Pressed += …`). Esta página responde a «cuando pasa X, ¿quién reacciona?».

El escáner es heurístico (expresiones regulares, no un compilador), así que es una ayuda para
revisar, no una garantía:

- Resuelve la clase del emisor por el tipo declarado de la variable en la misma clase; `?` es un
  evento del proyecto que no pudo atribuir y `—` un emisor del motor de tipo desconocido.
- Solo ve lanzamientos con `Nombre?.Invoke(` / `Nombre.Invoke(` y `EmitSignal(SignalName.Nombre`.
  Los ganchos estáticos que no son `event` (`InferenceLog.Warning`/`Error`, asignados en
  `InferenceEngineBase`) no salen.
- Escanea `godot/Game`, `godot/Core` y `godot/addons`; quedan fuera los conductores de prueba de
  `Diagnostics/` y `Scenes/Test/` (`--include-diagnostics --out <archivo>` los incluye).

Estado de cada suscripción:

- **ok**: hay un `-=` del mismo manejador sobre el mismo emisor, en la misma clase.
- **ok ≈**: hay un `-=` que coincide solo en el manejador o solo en el emisor. Suele ser el mismo
  objeto con otro nombre (`_bound` y `_subscribedUi`), pero hay que mirarlo.
- **propio**: no hay `-=`, pero el emisor lo instancia el propio suscriptor y muere con él.
- **lambda**: se suscribe una lambda, que no se puede quitar. Solo es aceptable si el emisor muere antes o a la vez que el suscriptor.
- **sin -=**: falta el `-=`. Si el emisor vive más que el suscriptor (un autoload, un `CaseController` persistente), es una fuga y el manejador corre sobre un nodo liberado.
- **BUG -= lambda**: `x -= (…) => …` crea un delegado nuevo y no quita nada.

Un aviso ya revisado lleva el motivo al lado (tabla `KNOWN` de `godot/Tools/event_render.py`).
Las reglas de ciclo de vida (conectar en `_EnterTree`, desconectar en `_ExitTree`) están en
[[CONTRIBUTING]] y en `CLAUDE.md`.

## Avisos

- **emisor sin resolver**: InterrogationChatView → `_scroll.GetVScrollBar().Changed` en `godot/Game/Interrogation/UI/InterrogationChatView.cs:34` — revisado: la barra es hija de la UI que crea y conserva esta vista; mueren juntas
- **emisor sin resolver**: KeyboardAvoider → `OnScreenKeyboard.Changed` en `godot/Game/Shared/UI/KeyboardAvoider.cs:28` — revisado: evento estático de la clase `OnScreenKeyboard`; el `-=` está en `_ExitTree`
- **lambda**: ButtonClickAudioBus → `(expr).Timeout` en `godot/Game/Shared/UI/ButtonClickAudioBus.cs:67` — revisado: `SceneTreeTimer` de un solo uso: el motor lo libera después de emitir
- **lambda**: CaseDebugPanel → `button.Pressed` en `godot/Game/Cases/UI/CaseDebugPanel.Rows.cs:31` — revisado: botón de una fila que el panel instancia y libera al redibujar
- **ok ≈**: CameraFollow2D → `GetViewport().SizeChanged` en `godot/Game/Shared/CameraFollow2D.cs:40` — revisado: el `-=` usa el mismo `GetViewport()` guardado en una variable
- **ok ≈**: InterrogationAssistController → `PhraseButtons[i].Pressed` en `godot/Game/Interrogation/UI/InterrogationAssistController.cs:81` — revisado: el manejador se guarda en `_phraseHandlers[i]` y ese es el que se quita
- **ok ≈**: InterrogationHackButton → `Decoder.PuzzleChecked` en `godot/Game/Interrogation/UI/InterrogationHackButton.cs:55` — revisado: `_subscribedDecoder` guarda el `Decoder` suscrito
- **ok ≈**: LobbyUI → `button.SelectionRequested` en `godot/Game/Lobby/UI/LobbyUI.cs:110` — revisado: cada botón va a `_spawned`, y el `-=` recorre esa lista
- **ok ≈**: MobileKeyboard → `button.Tapped` en `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.cs:102` — revisado: cada tecla va a `_keys`, y el `-=` recorre esa lista
- **ok ≈**: Room404EntranceButton → `InterrogationUI.InterrogationClosed` en `godot/Game/Cases/UI/Room404EntranceButton.cs:84` — revisado: `_subscribedUi` guarda la UI suscrita
- **ok ≈**: Room404EntranceButton → `InterrogationUI.InterrogationSucceeded` en `godot/Game/Cases/UI/Room404EntranceButton.cs:83` — revisado: `_subscribedUi` guarda la UI suscrita
- **sin -=**: AndroidSetupChecker → `dialog.Canceled` en `godot/addons/g3mm4_android_llm/AndroidSetupChecker.cs:26` — revisado: el diálogo se libera a sí mismo con ese manejador
- **sin -=**: AndroidSetupChecker → `dialog.Confirmed` en `godot/addons/g3mm4_android_llm/AndroidSetupChecker.cs:25` — revisado: el diálogo se libera a sí mismo con ese manejador
- **sin -=**: InterrogationChatView → `_scroll.GetVScrollBar().Changed` en `godot/Game/Interrogation/UI/InterrogationChatView.cs:34` — revisado: la barra es hija de la UI que crea y conserva esta vista; mueren juntas

## Eventos del proyecto

Eventos de C# y señales `[Signal]` declarados en el código del juego.

### `AudioPlayerOutput.Finished`

Declarado en `godot/Game/Speech/AudioPlayerOutput.cs:23` · sistema —

Se lanza en: `godot/Game/Speech/AudioPlayerOutput.cs:32`, `godot/Game/Speech/AudioPlayerOutput.cs:66`

Sin suscriptores desde código.

### `CaseController.CaseCompleted`

Declarado en `godot/Game/Cases/CaseController.cs:32` · sistema [[cases]]

Se lanza en: `godot/Game/Cases/CaseController.cs:161`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| CaseDebugPanel | `OnCase` | `godot/Game/Cases/UI/CaseDebugPanel.cs:92` | `godot/Game/Cases/UI/CaseDebugPanel.cs:72` | ok |
| CaseDecisionPanelVisibility | `HandleCaseCompleted` | `godot/Game/Cases/UI/CaseDecisionPanelVisibility.cs:28` | `godot/Game/Cases/UI/CaseDecisionPanelVisibility.cs:37` | ok |
| CaseObjectiveBannerUpdater | `HandleCaseCompleted` | `godot/Game/Cases/UI/CaseObjectiveBannerUpdater.cs:38` | `godot/Game/Cases/UI/CaseObjectiveBannerUpdater.cs:47` | ok |
| LobbyReturnBridge | `HandleCaseCompleted` | `godot/Game/Lobby/LobbyReturnBridge.cs:43` | `godot/Game/Lobby/LobbyReturnBridge.cs:53` | ok |

### `CaseController.CaseStarted`

Declarado en `godot/Game/Cases/CaseController.cs:26` · sistema [[cases]]

Se lanza en: `godot/Game/Cases/CaseController.cs:101`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| CaseDebugPanel | `OnCase` | `godot/Game/Cases/UI/CaseDebugPanel.cs:86` | `godot/Game/Cases/UI/CaseDebugPanel.cs:66` | ok |
| CaseDecisionButton | `HandleCaseStarted` | `godot/Game/Cases/UI/CaseDecisionButton.cs:26` | `godot/Game/Cases/UI/CaseDecisionButton.cs:34` | ok |
| CaseDecisionPanelVisibility | `HandleCaseStarted` | `godot/Game/Cases/UI/CaseDecisionPanelVisibility.cs:26` | `godot/Game/Cases/UI/CaseDecisionPanelVisibility.cs:35` | ok |
| CaseObjectiveBannerUpdater | `HandleCaseStarted` | `godot/Game/Cases/UI/CaseObjectiveBannerUpdater.cs:36` | `godot/Game/Cases/UI/CaseObjectiveBannerUpdater.cs:45` | ok |
| DetectiveCommunicatorUI | `HandleCaseStarted` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:17` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:33` | ok |

### `CaseController.EndingSelected`

Declarado en `godot/Game/Cases/CaseController.cs:31` · sistema [[cases]]

Se lanza en: `godot/Game/Cases/CaseController.cs:176`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| CaseDebugPanel | `OnEnding` | `godot/Game/Cases/UI/CaseDebugPanel.cs:91` | `godot/Game/Cases/UI/CaseDebugPanel.cs:71` | ok |

### `CaseController.NpcInterrogated`

Declarado en `godot/Game/Cases/CaseController.cs:30` · sistema [[cases]]

Se lanza en: `godot/Game/Cases/CaseController.cs:137`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| CaseDebugPanel | `OnAny` | `godot/Game/Cases/UI/CaseDebugPanel.cs:90` | `godot/Game/Cases/UI/CaseDebugPanel.cs:70` | ok |
| LobbyReturnBridge | `HandleNpcInterrogated` | `godot/Game/Lobby/LobbyReturnBridge.cs:45` | `godot/Game/Lobby/LobbyReturnBridge.cs:55` | ok |

### `CaseController.ObjectiveChanged`

Declarado en `godot/Game/Cases/CaseController.cs:27` · sistema [[cases]]

Se lanza en: `godot/Game/Cases/CaseController.cs:102`, `godot/Game/Cases/CaseController.cs:163`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| CaseReconstructionBinder | `HandleObjectiveChanged` | `godot/Game/Cases/CaseReconstructionBinder.cs:41` | `godot/Game/Cases/CaseReconstructionBinder.cs:53` | ok |
| CaseDebugPanel | `OnObjective` | `godot/Game/Cases/UI/CaseDebugPanel.cs:87` | `godot/Game/Cases/UI/CaseDebugPanel.cs:67` | ok |
| CaseDecisionPanelVisibility | `HandleObjectiveChanged` | `godot/Game/Cases/UI/CaseDecisionPanelVisibility.cs:27` | `godot/Game/Cases/UI/CaseDecisionPanelVisibility.cs:36` | ok |
| CaseObjectiveBannerUpdater | `HandleObjectiveChanged` | `godot/Game/Cases/UI/CaseObjectiveBannerUpdater.cs:37` | `godot/Game/Cases/UI/CaseObjectiveBannerUpdater.cs:46` | ok |
| DetectiveCommunicatorUI | `HandleObjectiveChanged` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:18` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:34` | ok |

### `CaseController.ObjectiveCompleted`

Declarado en `godot/Game/Cases/CaseController.cs:28` · sistema [[cases]]

Se lanza en: `godot/Game/Cases/CaseController.cs:158`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| CaseDebugPanel | `OnObjective` | `godot/Game/Cases/UI/CaseDebugPanel.cs:88` | `godot/Game/Cases/UI/CaseDebugPanel.cs:68` | ok |

### `CaseController.ShardDiscovered`

Declarado en `godot/Game/Cases/CaseController.cs:29` · sistema [[cases]]

Se lanza en: `godot/Game/Cases/CaseController.cs:115`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| CaseDebugPanel | `OnAny` | `godot/Game/Cases/UI/CaseDebugPanel.cs:89` | `godot/Game/Cases/UI/CaseDebugPanel.cs:69` | ok |
| LobbyReturnBridge | `HandleShardDiscovered` | `godot/Game/Lobby/LobbyReturnBridge.cs:44` | `godot/Game/Lobby/LobbyReturnBridge.cs:54` | ok |

### `CaseInterestObject2D.Scanned`

Declarado en `godot/Game/Cases/CaseInterestObject2D.cs:29` · sistema [[cases]]

Se lanza en: `godot/Game/Cases/CaseInterestObject2D.cs:156`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| CaseRelevantObjectGate | `HandleInterestObjectScanned` | `godot/Game/Cases/CaseRelevantObjectGate.cs:75` | `godot/Game/Cases/CaseRelevantObjectGate.cs:82` | ok |

### `CaseRelevantObjectGate.Unlocked`

Declarado en `godot/Game/Cases/CaseRelevantObjectGate.cs:31` · sistema [[cases]]

Se lanza en: `godot/Game/Cases/CaseRelevantObjectGate.cs:125`

Sin suscriptores desde código.

### `CaseSelectionButton.SelectionRequested`

Declarado en `godot/Game/Lobby/UI/CaseSelectionButton.cs:39` · sistema [[lobby]]

Se lanza en: `godot/Game/Lobby/UI/CaseSelectionButton.cs:73`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| LobbyUI | `HandleCaseSelected` | `godot/Game/Lobby/UI/LobbyUI.cs:84` | `godot/Game/Lobby/UI/LobbyUI.cs:73` | ok |
| LobbyUI | `HandleCaseSelected` | `godot/Game/Lobby/UI/LobbyUI.cs:110` | `godot/Game/Lobby/UI/LobbyUI.cs:73` | ok ≈ |

### `DisplayServerSpeech.UtteranceEnded`

Declarado en `godot/Game/Speech/DisplayServerSpeech.cs:16` · sistema —

Se lanza en: `godot/Game/Speech/DisplayServerSpeech.cs:84`

Sin suscriptores desde código.

### `GemmaChatUI.OnStopRequested`

Declarado en `godot/Game/Chat/GemmaChatUI.cs:18` · sistema —

Se lanza en: `godot/Game/Chat/GemmaChatUI.cs:114`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| GemmaChatManager | `HandleStop` | `godot/Game/Chat/GemmaChatManager.cs:31` | `godot/Game/Chat/GemmaChatManager.cs:55` | ok |

### `GemmaChatUI.OnUserSubmit`

Declarado en `godot/Game/Chat/GemmaChatUI.cs:15` · sistema —

Se lanza en: `godot/Game/Chat/GemmaChatUI.cs:111`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| GemmaChatManager | `HandleUserSubmit` | `godot/Game/Chat/GemmaChatManager.cs:30` | `godot/Game/Chat/GemmaChatManager.cs:54` | ok |

### `HelpTokenTile.OnTokenClicked`

Declarado en `godot/Game/Interrogation/UI/HelpTokenTile.cs:28` · sistema [[interrogation]]

Se lanza en: `godot/Game/Interrogation/UI/HelpTokenTile.cs:87`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| InterrogationAssistController | `AppendWord` | `godot/Game/Interrogation/UI/InterrogationAssistController.Fetch.cs:96` | — | propio |
| InterrogationGameUI | `OnTokenInsert` | `godot/Game/Interrogation/UI/InterrogationGameUI.Wiring.cs:41` | — | propio |

### `IPcmOutput.Finished`

Declarado en `godot/Core/Speech/ISpeechSynthesizer.cs:29` · sistema —

Se lanza en: **ningún sitio**

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| SynthesizedSpeech | `OnFinished` | `godot/Core/Speech/SynthesizedSpeech.cs:38` | `godot/Core/Speech/SynthesizedSpeech.cs:77` | ok |

### `ITextToSpeech.UtteranceEnded`

Declarado en `godot/Core/Speech/ITextToSpeech.cs:22` · sistema —

Se lanza en: **ningún sitio**

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| SpeechController | `OnUtteranceEnded` | `godot/Core/Speech/SpeechController.cs:22` | `godot/Core/Speech/SpeechController.cs:103` | ok |

### `InterrogationGameUI.EncounterStarted`

Declarado en `godot/Game/Interrogation/UI/InterrogationGameUI.Settings.cs:75` · sistema [[interrogation]]

Se lanza en: `godot/Game/Interrogation/UI/InterrogationGameUI.cs:159`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| InterrogationAssistController | `RequestAssist` | `godot/Game/Interrogation/UI/InterrogationAssistController.cs:72` | `godot/Game/Interrogation/UI/InterrogationAssistController.cs:94` | ok |

### `InterrogationGameUI.InterrogationClosed`

Declarado en `godot/Game/Interrogation/UI/InterrogationGameUI.Settings.cs:73` · sistema [[interrogation]]

Se lanza en: `godot/Game/Interrogation/UI/InterrogationGameUI.Controls.cs:45`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| Room404EidolonSession | `_cachedCloseHandler` | `godot/Game/Cases/UI/Room404EidolonSession.cs:54` | `godot/Game/Cases/UI/Room404EidolonSession.cs:60` | ok |
| Room404EntranceButton | `HandleInterrogationClosed` | `godot/Game/Cases/UI/Room404EntranceButton.cs:84` | `godot/Game/Cases/UI/Room404EntranceButton.cs:93` | ok ≈ |

### `InterrogationGameUI.InterrogationFailed`

Declarado en `godot/Game/Interrogation/UI/InterrogationGameUI.Settings.cs:72` · sistema [[interrogation]]

Se lanza en: `godot/Game/Interrogation/UI/InterrogationGameUI.Turn.cs:190`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| CaseInterrogationBinder | `HandleFailure` | `godot/Game/Cases/CaseInterrogationBinder.cs:25` | `godot/Game/Cases/CaseInterrogationBinder.cs:32` | ok |

### `InterrogationGameUI.InterrogationSucceeded`

Declarado en `godot/Game/Interrogation/UI/InterrogationGameUI.Settings.cs:71` · sistema [[interrogation]]

Se lanza en: `godot/Game/Interrogation/UI/InterrogationGameUI.Turn.cs:189`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| CaseInterrogationBinder | `HandleSuccess` | `godot/Game/Cases/CaseInterrogationBinder.cs:24` | `godot/Game/Cases/CaseInterrogationBinder.cs:31` | ok |
| Room404EntranceButton | `HandleInterrogationSucceeded` | `godot/Game/Cases/UI/Room404EntranceButton.cs:83` | `godot/Game/Cases/UI/Room404EntranceButton.cs:92` | ok ≈ |

### `InterrogationGameUI.TurnFinished`

Declarado en `godot/Game/Interrogation/UI/InterrogationGameUI.Settings.cs:77` · sistema [[interrogation]]

Se lanza en: `godot/Game/Interrogation/UI/InterrogationGameUI.Turn.cs:79`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| InterrogationAssistController | `RequestAssist` | `godot/Game/Interrogation/UI/InterrogationAssistController.cs:73` | `godot/Game/Interrogation/UI/InterrogationAssistController.cs:95` | ok |

### `LobbyController.CaseEntered`

Declarado en `godot/Game/Lobby/LobbyController.cs:34` · sistema [[lobby]]

Se lanza en: `godot/Game/Lobby/LobbyController.cs:97`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| LobbyLoadoutController | `HandleCaseEntered` | `godot/Game/Lobby/LobbyLoadoutController.cs:76` | `godot/Game/Lobby/LobbyLoadoutController.cs:61` | ok |

### `LobbyController.StateChanged`

Declarado en `godot/Game/Lobby/LobbyController.cs:33` · sistema [[lobby]]

Se lanza en: `godot/Game/Lobby/LobbyController.cs:154`, `godot/Game/Lobby/LobbyController.cs:165`, `godot/Game/Lobby/LobbyController.cs:173`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| LobbyLoadoutController | `HandleStateChanged` | `godot/Game/Lobby/LobbyLoadoutController.cs:77` | `godot/Game/Lobby/LobbyLoadoutController.cs:62` | ok |
| DifficultySelector | `OnStateChanged` | `godot/Game/Lobby/UI/DifficultySelector.cs:64` | `godot/Game/Lobby/UI/DifficultySelector.cs:53` | ok |
| LobbyUI | `HandleStateChanged` | `godot/Game/Lobby/UI/LobbyUI.cs:83` | `godot/Game/Lobby/UI/LobbyUI.cs:72` | ok |

### `LobbyLoadoutController.LoadoutChanged`

Declarado en `godot/Game/Lobby/LobbyLoadoutController.cs:27` · sistema [[lobby]]

Se lanza en: `godot/Game/Lobby/LobbyLoadoutController.cs:128`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| LobbyLoadoutPanel | `Render` | `godot/Game/Lobby/UI/LobbyLoadoutPanel.cs:38` | `godot/Game/Lobby/UI/LobbyLoadoutPanel.cs:47` | ok |

### `MobileKeyButton.Tapped`

Declarado en `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyButton.cs:16` · sistema [[mobile-sim]]

Se lanza en: `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyButton.cs:43`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| MobileKeyboard | `OnKeyTapped` | `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.cs:40` | `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.cs:61` | ok |
| MobileKeyboard | `OnKeyTapped` | `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.cs:102` | `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.cs:61` | ok ≈ |

### `MobileKeyboard.CoveredHeightChanged`

Declarado en `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.cs:28` · sistema [[mobile-sim]]

Se lanza en: `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.cs:71`, `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.cs:76`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| MobileSim | `SetKeyboardHeight` | `godot/addons/g3mm4_mobile_sim/MobileSim.cs:86` | `godot/addons/g3mm4_mobile_sim/MobileSim.cs:98` | ok |

### `MobileKeyboard.HideRequested`

Declarado en `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.cs:26` · sistema [[mobile-sim]]

Se lanza en: `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.cs:112`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| MobileSim | `OnHideRequested` | `godot/addons/g3mm4_mobile_sim/MobileSim.cs:85` | `godot/addons/g3mm4_mobile_sim/MobileSim.cs:97` | ok |

### `MobileSim.KeyboardHeightChanged`

Declarado en `godot/addons/g3mm4_mobile_sim/MobileSim.cs:26` · sistema [[mobile-sim]]

Se lanza en: `godot/addons/g3mm4_mobile_sim/MobileSim.cs:119`

Sin suscriptores desde código.

### `OnScreenKeyboard.Changed`

Declarado en `godot/Game/Shared/UI/OnScreenKeyboard.cs:18` · sistema —

Se lanza en: `godot/Game/Shared/UI/OnScreenKeyboard.cs:33`

Sin suscriptores desde código.

### `ReconstructionGameUI.ReconstructionFailed`

Declarado en `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:19` · sistema [[reconstruction]]

Se lanza en: `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:119`, `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:174`

Sin suscriptores desde código.

### `ReconstructionGameUI.ReconstructionSucceeded`

Declarado en `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:18` · sistema [[reconstruction]]

Se lanza en: `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:108`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| CaseReconstructionBinder | `HandleSuccess` | `godot/Game/Cases/CaseReconstructionBinder.cs:46` | `godot/Game/Cases/CaseReconstructionBinder.cs:55` | ok |

### `Room404EidolonSession.ConversationCompleted`

Declarado en `godot/Game/Cases/UI/Room404EidolonSession.cs:24` · sistema [[cases]]

Se lanza en: `godot/Game/Cases/UI/Room404EidolonSession.cs:84`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| Room404SceneController | `Refresh` | `godot/Game/Cases/UI/Room404SceneController.cs:57` | `godot/Game/Cases/UI/Room404SceneController.cs:76` | ok |

### `RuneShardInventory.ShardDiscovered`

Declarado en `godot/Core/Cases/RuneShardInventory.cs:13` · sistema [[cases]]

Se lanza en: `godot/Core/Cases/RuneShardInventory.cs:30`

Sin suscriptores desde código.

### `ShardLoadoutRow.Clicked`

Declarado en `godot/Game/Lobby/UI/ShardLoadoutRow.cs:18` · sistema [[lobby]]

Se lanza en: `godot/Game/Lobby/UI/ShardLoadoutRow.cs:31`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| LobbyLoadoutPanel | `HandleRowClicked` | `godot/Game/Lobby/UI/LobbyLoadoutPanel.cs:113` | — | propio |

### `SpeechController.Changed`

Declarado en `godot/Core/Speech/SpeechController.cs:45` · sistema —

Se lanza en: `godot/Core/Speech/SpeechController.cs:54`, `godot/Core/Speech/SpeechController.cs:82`, `godot/Core/Speech/SpeechController.cs:92`, `godot/Core/Speech/SpeechController.cs:110`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| SpeechService | `OnControllerChanged` | `godot/Game/Speech/SpeechService.cs:161` | `godot/Game/Speech/SpeechService.cs:169` | ok |

### `SpeechService.Changed`

Declarado en `godot/Game/Speech/SpeechService.cs:69` · sistema —

Se lanza en: `godot/Game/Speech/SpeechService.cs:35`, `godot/Game/Speech/SpeechService.cs:178`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| SpeakTextButton | `Refresh` | `godot/Game/Speech/UI/SpeakTextButton.cs:57` | `godot/Game/Speech/UI/SpeakTextButton.cs:75` | ok |

### `SynthesizedSpeech.UtteranceEnded`

Declarado en `godot/Core/Speech/SynthesizedSpeech.cs:43` · sistema —

Se lanza en: `godot/Core/Speech/SynthesizedSpeech.cs:86`, `godot/Core/Speech/SynthesizedSpeech.cs:96`, `godot/Core/Speech/SynthesizedSpeech.cs:105`

Sin suscriptores desde código.

### `TranslationGameUI.PuzzleChecked`

Declarado en `godot/Game/Translation/UI/TranslationGameUI.cs:34` · sistema [[translation]]

Se lanza en: `godot/Game/Translation/UI/TranslationGameUI.cs:151`, `godot/Game/Translation/UI/TranslationGameUI.cs:161`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| InterrogationHackButton | `OnPuzzleChecked` | `godot/Game/Interrogation/UI/InterrogationHackButton.cs:55` | `godot/Game/Interrogation/UI/InterrogationHackButton.cs:41` | ok ≈ |

### `TranslationTracerTimer.TimeExpired`

Declarado en `godot/Game/Translation/UI/TranslationTracerTimer.cs:22` · sistema [[translation]]

Se lanza en: `godot/Game/Translation/UI/TranslationTracerTimer.cs:64`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| ReconstructionGameUI | `HandleTimeExpired` | `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:33` | `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:65` | ok |
| TranslationGameUI | `OnTimeUp` | `godot/Game/Translation/UI/TranslationGameUI.cs:52` | `godot/Game/Translation/UI/TranslationGameUI.cs:79` | ok |

### `WordSlot.TileDropped`

Declarado en `godot/Game/Translation/UI/WordSlot.cs:19` · sistema [[translation]]

Se lanza en: `godot/Game/Translation/UI/WordSlot.cs:42`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| TranslationPuzzleBoard | `OnTileDropped` | `godot/Game/Translation/UI/TranslationPuzzleBoard.cs:84` | `godot/Game/Translation/UI/TranslationPuzzleBoard.cs:45` | ok |

### `WordTile.Tapped`

Declarado en `godot/Game/Translation/UI/WordTile.cs:24` · sistema [[translation]]

Se lanza en: `godot/Game/Translation/UI/WordTile.Drag.cs:81`

| Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|
| ReconstructionTileBoard | `OnTileTapped` | `godot/Game/Reconstruction/UI/ReconstructionTileBoard.cs:42` | `godot/Game/Reconstruction/UI/ReconstructionTileBoard.cs:71` | ok |
| TranslationPuzzleBoard | `OnTileTapped` | `godot/Game/Translation/UI/TranslationPuzzleBoard.cs:109` | `godot/Game/Translation/UI/TranslationPuzzleBoard.cs:39` | ok |

## Suscripciones sin emisor resuelto

| Señal | Emisor | Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|---|---|
| `Changed` | ? | InterrogationChatView | `OnScrollRangeChanged` | `godot/Game/Interrogation/UI/InterrogationChatView.cs:34` | — | sin -= |
| `Changed` | ? | KeyboardAvoider | `OnKeyboardChanged` | `godot/Game/Shared/UI/KeyboardAvoider.cs:28` | `godot/Game/Shared/UI/KeyboardAvoider.cs:39` | ok |

## Señales del motor conectadas desde código

Señales de clases de Godot (`Pressed`, `Resized`…) y señales por nombre de plugins (`Connect("…")`).

| Señal | Emisor | Suscriptor | Manejador | `+=` | `-=` | Estado |
|---|---|---|---|---|---|---|
| `Pressed` | Button | CaseDebugPanel | `() => onPressed()` | `godot/Game/Cases/UI/CaseDebugPanel.Rows.cs:31` | — | lambda |
| `Pressed` | Button | CaseDebugPanel | `StartCase` | `godot/Game/Cases/UI/CaseDebugPanel.cs:49` | `godot/Game/Cases/UI/CaseDebugPanel.cs:62` | ok |
| `Pressed` | Button | CaseDebugPanel | `CompleteObjective` | `godot/Game/Cases/UI/CaseDebugPanel.cs:50` | `godot/Game/Cases/UI/CaseDebugPanel.cs:64` | ok |
| `Pressed` | BaseButton | CaseDecisionButton | `Pick` | `godot/Game/Cases/UI/CaseDecisionButton.cs:23` | `godot/Game/Cases/UI/CaseDecisionButton.cs:33` | ok |
| `Pressed` | BaseButton | CaseInterestInspectionUI | `Hide` | `godot/Game/Cases/UI/CaseInterestInspectionUI.cs:57` | `godot/Game/Cases/UI/CaseInterestInspectionUI.cs:73` | ok |
| `Pressed` | BaseButton | CaseReturnToLobbyButton | `ReturnToLobby` | `godot/Game/Cases/UI/CaseReturnToLobbyButton.cs:19` | `godot/Game/Cases/UI/CaseReturnToLobbyButton.cs:24` | ok |
| `Pressed` | BaseButton | Room404EntranceButton | `LoadRoom404` | `godot/Game/Cases/UI/Room404EntranceButton.cs:42` | `godot/Game/Cases/UI/Room404EntranceButton.cs:54` | ok |
| `Pressed` | BaseButton | Room404SceneController | `ReturnToInvestigation` | `godot/Game/Cases/UI/Room404SceneController.cs:53` | `godot/Game/Cases/UI/Room404SceneController.cs:71` | ok |
| `Pressed` | BaseButton | Room404SceneController | `BeginEidolonConversation` | `godot/Game/Cases/UI/Room404SceneController.cs:54` | `godot/Game/Cases/UI/Room404SceneController.cs:72` | ok |
| `Pressed` | BaseButton | Room404SceneController | `ChooseExpose` | `godot/Game/Cases/UI/Room404SceneController.cs:55` | `godot/Game/Cases/UI/Room404SceneController.cs:73` | ok |
| `Pressed` | BaseButton | Room404SceneController | `ChooseProtect` | `godot/Game/Cases/UI/Room404SceneController.cs:56` | `godot/Game/Cases/UI/Room404SceneController.cs:74` | ok |
| `SizeChanged` | Viewport | ChatCanvasScaler | `Fit` | `godot/Game/Chat/ChatCanvasScaler.cs:14` | `godot/Game/Chat/ChatCanvasScaler.cs:16` | ok |
| `Pressed` | Button | GemmaChatUI | `OnSendClicked` | `godot/Game/Chat/GemmaChatUI.cs:38` | `godot/Game/Chat/GemmaChatUI.cs:44` | ok |
| `Pressed` | Button | GemmaChatUI | `OnStopClicked` | `godot/Game/Chat/GemmaChatUI.cs:39` | `godot/Game/Chat/GemmaChatUI.cs:45` | ok |
| `Pressed` | BaseButton | DetectiveCommunicatorUI | `Open` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:79` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:101` | ok |
| `Pressed` | BaseButton | DetectiveCommunicatorUI | `Close` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:80` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:102` | ok |
| `Pressed` | BaseButton | DetectiveCommunicatorUI | `SubmitTyped` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:81` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:103` | ok |
| `Pressed` | BaseButton | DetectiveCommunicatorUI | `Acknowledge` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:82` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:104` | ok |
| `TextSubmitted` | LineEdit | DetectiveCommunicatorUI | `HandleSubmitted` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:83` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:105` | ok |
| `Pressed` | — | DetectiveCommunicatorUI | `handler` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:94` | `godot/Game/Detective/UI/DetectiveCommunicatorUI.Wiring.cs:107` | ok |
| `load_finished` | GodotObject | AndroidLlmPluginClient | `_onLoadFinished` | `godot/Game/Inference/AndroidLlmPluginClient.Signals.cs:25` | `godot/Game/Inference/AndroidLlmPluginClient.cs:138` | ok |
| `generation_token` | GodotObject | AndroidLlmPluginClient | `_onToken` | `godot/Game/Inference/AndroidLlmPluginClient.Signals.cs:26` | `godot/Game/Inference/AndroidLlmPluginClient.cs:139` | ok |
| `generation_done` | GodotObject | AndroidLlmPluginClient | `_onDone` | `godot/Game/Inference/AndroidLlmPluginClient.Signals.cs:27` | `godot/Game/Inference/AndroidLlmPluginClient.cs:140` | ok |
| `generation_failed` | GodotObject | AndroidLlmPluginClient | `_onFailed` | `godot/Game/Inference/AndroidLlmPluginClient.Signals.cs:28` | `godot/Game/Inference/AndroidLlmPluginClient.cs:141` | ok |
| `load_stage` | GodotObject | AndroidLlmPluginClient | `_onStage` | `godot/Game/Inference/AndroidLlmPluginClient.Signals.cs:30` | `godot/Game/Inference/AndroidLlmPluginClient.cs:144` | ok |
| `native_log` | GodotObject | AndroidLlmPluginClient | `_onNativeLog` | `godot/Game/Inference/AndroidLlmPluginClient.Signals.cs:31` | `godot/Game/Inference/AndroidLlmPluginClient.cs:145` | ok |
| `Pressed` | BaseButton | ModelLoadStatus | `OnRetry` | `godot/Game/Inference/UI/ModelLoadStatus.cs:25` | `godot/Game/Inference/UI/ModelLoadStatus.cs:33` | ok |
| `Pressed` | BaseButton | ModelLoadStatus | `OnBackend` | `godot/Game/Inference/UI/ModelLoadStatus.cs:26` | `godot/Game/Inference/UI/ModelLoadStatus.cs:34` | ok |
| `Pressed` | BaseButton | ModelLoadStatus | `OnShare` | `godot/Game/Inference/UI/ModelLoadStatus.cs:27` | `godot/Game/Inference/UI/ModelLoadStatus.cs:35` | ok |
| `Pressed` | BaseButton | ModelLoadStatus | `OnCopy` | `godot/Game/Inference/UI/ModelLoadStatus.cs:28` | `godot/Game/Inference/UI/ModelLoadStatus.cs:36` | ok |
| `ValueChanged` | Range | CooperationSlider | `OnValueChanged` | `godot/Game/Interrogation/UI/CooperationSlider.cs:16` | `godot/Game/Interrogation/UI/CooperationSlider.cs:18` | ok |
| `Pressed` | Button | HelpTokenTile | `HandleClick` | `godot/Game/Interrogation/UI/HelpTokenTile.cs:34` | `godot/Game/Interrogation/UI/HelpTokenTile.cs:36` | ok |
| `Pressed` | BaseButton | InterrogationAssistController | `DeleteLastWord` | `godot/Game/Interrogation/UI/InterrogationAssistController.cs:75` | `godot/Game/Interrogation/UI/InterrogationAssistController.cs:97` | ok |
| `Pressed` | BaseButton | InterrogationAssistController | `handler` | `godot/Game/Interrogation/UI/InterrogationAssistController.cs:81` | `godot/Game/Interrogation/UI/InterrogationAssistController.cs:99` | ok ≈ |
| `VisibilityChanged` | Control | InterrogationAssistController | `SyncEnabled` | `godot/Game/Interrogation/UI/InterrogationAssistController.cs:83` | `godot/Game/Interrogation/UI/InterrogationAssistController.cs:91` | ok |
| `Pressed` | BaseButton | InterrogationGameUI | `OnSend` | `godot/Game/Interrogation/UI/InterrogationGameUI.cs:64` | `godot/Game/Interrogation/UI/InterrogationGameUI.cs:70` | ok |
| `Pressed` | BaseButton | InterrogationGameUI | `OnStopOrExit` | `godot/Game/Interrogation/UI/InterrogationGameUI.cs:65` | `godot/Game/Interrogation/UI/InterrogationGameUI.cs:71` | ok |
| `Pressed` | Button | InterrogationHackButton | `OnHack` | `godot/Game/Interrogation/UI/InterrogationHackButton.cs:29` | `godot/Game/Interrogation/UI/InterrogationHackButton.cs:38` | ok |
| `VisibilityChanged` | Button | InterrogationHackButton | `OnVisibilityChanged` | `godot/Game/Interrogation/UI/InterrogationHackButton.cs:30` | `godot/Game/Interrogation/UI/InterrogationHackButton.cs:39` | ok |
| `Pressed` | Button | CaseSelectionButton | `OnClick` | `godot/Game/Lobby/UI/CaseSelectionButton.cs:43` | `godot/Game/Lobby/UI/CaseSelectionButton.cs:44` | ok |
| `Pressed` | BaseButton | DifficultySelector | `SelectEasy` | `godot/Game/Lobby/UI/DifficultySelector.cs:42` | `godot/Game/Lobby/UI/DifficultySelector.cs:50` | ok |
| `Pressed` | BaseButton | DifficultySelector | `SelectMedium` | `godot/Game/Lobby/UI/DifficultySelector.cs:43` | `godot/Game/Lobby/UI/DifficultySelector.cs:51` | ok |
| `Pressed` | BaseButton | DifficultySelector | `SelectHard` | `godot/Game/Lobby/UI/DifficultySelector.cs:44` | `godot/Game/Lobby/UI/DifficultySelector.cs:52` | ok |
| `Pressed` | BaseButton | LobbyLoadoutPanel | `Open` | `godot/Game/Lobby/UI/LobbyLoadoutPanel.cs:35` | `godot/Game/Lobby/UI/LobbyLoadoutPanel.cs:44` | ok |
| `Pressed` | BaseButton | LobbyLoadoutPanel | `Close` | `godot/Game/Lobby/UI/LobbyLoadoutPanel.cs:36` | `godot/Game/Lobby/UI/LobbyLoadoutPanel.cs:45` | ok |
| `Pressed` | BaseButton | LobbyLoadoutPanel | `HandleClear` | `godot/Game/Lobby/UI/LobbyLoadoutPanel.cs:37` | `godot/Game/Lobby/UI/LobbyLoadoutPanel.cs:46` | ok |
| `Pressed` | BaseButton | LobbyUI | `OnEnterCaseClicked` | `godot/Game/Lobby/UI/LobbyUI.cs:82` | `godot/Game/Lobby/UI/LobbyUI.cs:71` | ok |
| `Pressed` | BaseButton | ShardLoadoutRow | `OnPressed` | `godot/Game/Lobby/UI/ShardLoadoutRow.cs:23` | `godot/Game/Lobby/UI/ShardLoadoutRow.cs:28` | ok |
| `Pressed` | BaseButton | ModelDownloadPanel | `OnPrimary` | `godot/Game/ModelDownload/UI/ModelDownloadPanel.cs:42` | `godot/Game/ModelDownload/UI/ModelDownloadPanel.cs:48` | ok |
| `Pressed` | BaseButton | ModelDownloadPanel | `OnSecondary` | `godot/Game/ModelDownload/UI/ModelDownloadPanel.cs:43` | `godot/Game/ModelDownload/UI/ModelDownloadPanel.cs:49` | ok |
| `AnimationLooped` | AnimatedSprite2D | CharacterAnimator | `OnLooped` | `godot/Game/Player/CharacterAnimator.cs:32` | `godot/Game/Player/CharacterAnimator.cs:46` | ok |
| `AnimationFinished` | AnimatedSprite2D | CharacterAnimator | `OnLooped` | `godot/Game/Player/CharacterAnimator.cs:33` | `godot/Game/Player/CharacterAnimator.cs:47` | ok |
| `Finished` | AudioStreamPlayer | ClickToMoveCharacterController | `OnFootstepFinished` | `godot/Game/Player/ClickToMoveCharacterController.cs:49` | `godot/Game/Player/ClickToMoveCharacterController.cs:61` | ok |
| `Pressed` | Button | ReconstructionGameUI | `Check` | `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:34` | `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:66` | ok |
| `Pressed` | Button | ReconstructionGameUI | `Retry` | `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:35` | `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:67` | ok |
| `Pressed` | Button | ReconstructionGameUI | `Close` | `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:36` | `godot/Game/Reconstruction/UI/ReconstructionGameUI.cs:68` | ok |
| `SizeChanged` | Viewport | CameraFollow2D | `ApplyOrthographicSize` | `godot/Game/Shared/CameraFollow2D.cs:40` | `godot/Game/Shared/CameraFollow2D.cs:45` | ok ≈ |
| `Resized` | Label | AutoSizeLabel | `OnResized` | `godot/Game/Shared/UI/AutoSizeLabel.cs:25` | `godot/Game/Shared/UI/AutoSizeLabel.cs:27` | ok |
| `Resized` | RichTextLabel | AutoSizeRichText | `Refit` | `godot/Game/Shared/UI/AutoSizeRichText.cs:25` | `godot/Game/Shared/UI/AutoSizeRichText.cs:27` | ok |
| `Pressed` | BaseButton | ButtonClickAudio | `PlayClickSound` | `godot/Game/Shared/UI/ButtonClickAudio.cs:24` | `godot/Game/Shared/UI/ButtonClickAudio.cs:29` | ok |
| `Timeout` | — | ButtonClickAudioBus | `() =>` | `godot/Game/Shared/UI/ButtonClickAudioBus.cs:67` | — | lambda |
| `Draw` | BaseButton | ButtonColorTint | `OnButtonDraw` | `godot/Game/Shared/UI/ButtonColorTint.cs:77` | `godot/Game/Shared/UI/ButtonColorTint.cs:87` | ok |
| `VisibilityChanged` | BaseButton | ButtonColorTint | `OnButtonVisibilityChanged` | `godot/Game/Shared/UI/ButtonColorTint.cs:80` | `godot/Game/Shared/UI/ButtonColorTint.cs:88` | ok |
| `FocusEntered` | Control | KeyboardAvoider | `OnKeyboardChanged` | `godot/Game/Shared/UI/KeyboardAvoider.cs:31` | `godot/Game/Shared/UI/KeyboardAvoider.cs:42` | ok |
| `FocusExited` | Control | KeyboardAvoider | `OnKeyboardChanged` | `godot/Game/Shared/UI/KeyboardAvoider.cs:32` | `godot/Game/Shared/UI/KeyboardAvoider.cs:43` | ok |
| `SizeChanged` | Viewport | ReferenceCanvasScaler | `Fit` | `godot/Game/Shared/UI/ReferenceCanvasScaler.cs:18` | `godot/Game/Shared/UI/ReferenceCanvasScaler.cs:20` | ok |
| `Resized` | HBoxContainer | ThinkingIndicator | `FitCaption` | `godot/Game/Shared/UI/ThinkingIndicator.cs:27` | `godot/Game/Shared/UI/ThinkingIndicator.cs:29` | ok |
| `MouseEntered` | Control | UIHoverScale | `OnEnter` | `godot/Game/Shared/UI/UIHoverScale.cs:30` | `godot/Game/Shared/UI/UIHoverScale.cs:52` | ok |
| `MouseExited` | Control | UIHoverScale | `OnExit` | `godot/Game/Shared/UI/UIHoverScale.cs:31` | `godot/Game/Shared/UI/UIHoverScale.cs:53` | ok |
| `GuiInput` | Control | UIHoverScale | `OnGuiInput` | `godot/Game/Shared/UI/UIHoverScale.cs:32` | `godot/Game/Shared/UI/UIHoverScale.cs:54` | ok |
| `Resized` | Control | UIHoverScale | `CentrePivot` | `godot/Game/Shared/UI/UIHoverScale.cs:33` | `godot/Game/Shared/UI/UIHoverScale.cs:55` | ok |
| `VisibilityChanged` | Control | UIHoverScale | `OnVisibilityChanged` | `godot/Game/Shared/UI/UIHoverScale.cs:34` | `godot/Game/Shared/UI/UIHoverScale.cs:56` | ok |
| `VisibilityChanged` | Control | UIKenBurns | `Restart` | `godot/Game/Shared/UI/UIKenBurns.cs:31` | `godot/Game/Shared/UI/UIKenBurns.cs:52` | ok |
| `ItemRectChanged` | Control | UIKenBurns | `OnLayoutChanged` | `godot/Game/Shared/UI/UIKenBurns.cs:32` | `godot/Game/Shared/UI/UIKenBurns.cs:53` | ok |
| `SortChildren` | Container | UIKenBurns | `OnParentSorted` | `godot/Game/Shared/UI/UIKenBurns.cs:35` | `godot/Game/Shared/UI/UIKenBurns.cs:55` | ok |
| `Finished` | AudioStreamPlayer | AudioPlayerOutput | `OnFinished` | `godot/Game/Speech/AudioPlayerOutput.cs:20` | `godot/Game/Speech/AudioPlayerOutput.cs:59` | ok |
| `Pressed` | Button | SpeakTextButton | `OnPressed` | `godot/Game/Speech/UI/SpeakTextButton.cs:55` | `godot/Game/Speech/UI/SpeakTextButton.cs:71` | ok |
| `MouseExited` | Button | SpeakTextButton | `OnPointerExit` | `godot/Game/Speech/UI/SpeakTextButton.cs:56` | `godot/Game/Speech/UI/SpeakTextButton.cs:72` | ok |
| `VisibilityChanged` | Control | SpeakTextButton | `OnSourceVisibilityChanged` | `godot/Game/Speech/UI/SpeakTextButton.cs:58` | `godot/Game/Speech/UI/SpeakTextButton.cs:79` | ok |
| `MouseEntered` | Control | SpeakTextButton | `OnPointerEnter` | `godot/Game/Speech/UI/SpeakTextButton.cs:63` | `godot/Game/Speech/UI/SpeakTextButton.cs:82` | ok |
| `MouseExited` | Control | SpeakTextButton | `OnPointerExit` | `godot/Game/Speech/UI/SpeakTextButton.cs:64` | `godot/Game/Speech/UI/SpeakTextButton.cs:83` | ok |
| `Resized` | Control | DecoderLayoutFrame | `Refit` | `godot/Game/Translation/UI/DecoderLayoutFrame.cs:28` | `godot/Game/Translation/UI/DecoderLayoutFrame.cs:36` | ok |
| `MinimumSizeChanged` | BoxContainer | DecoderLayoutFrame | `QueueShrink` | `godot/Game/Translation/UI/DecoderLayoutFrame.cs:29` | `godot/Game/Translation/UI/DecoderLayoutFrame.cs:37` | ok |
| `Pressed` | Button | TranslatableTextButton | `OnTranslateClicked` | `godot/Game/Translation/UI/TranslatableTextButton.cs:33` | `godot/Game/Translation/UI/TranslatableTextButton.cs:46` | ok |
| `MouseExited` | Button | TranslatableTextButton | `OnPointerExit` | `godot/Game/Translation/UI/TranslatableTextButton.cs:34` | `godot/Game/Translation/UI/TranslatableTextButton.cs:47` | ok |
| `MouseEntered` | Control | TranslatableTextButton | `OnPointerEnter` | `godot/Game/Translation/UI/TranslatableTextButton.cs:39` | `godot/Game/Translation/UI/TranslatableTextButton.cs:50` | ok |
| `MouseExited` | Control | TranslatableTextButton | `OnPointerExit` | `godot/Game/Translation/UI/TranslatableTextButton.cs:40` | `godot/Game/Translation/UI/TranslatableTextButton.cs:51` | ok |
| `Pressed` | Button | TranslationGameUI | `OnCheck` | `godot/Game/Translation/UI/TranslationGameUI.Wiring.cs:32` | `godot/Game/Translation/UI/TranslationGameUI.Wiring.cs:42` | ok |
| `Pressed` | Button | TranslationGameUI | `OnNewPuzzle` | `godot/Game/Translation/UI/TranslationGameUI.Wiring.cs:33` | `godot/Game/Translation/UI/TranslationGameUI.Wiring.cs:43` | ok |
| `Pressed` | Button | TranslationGameUI | `OnNewPuzzle` | `godot/Game/Translation/UI/TranslationGameUI.Wiring.cs:34` | `godot/Game/Translation/UI/TranslationGameUI.Wiring.cs:44` | ok |
| `Pressed` | Button | TranslationGameUI | `OnRetry` | `godot/Game/Translation/UI/TranslationGameUI.Wiring.cs:35` | `godot/Game/Translation/UI/TranslationGameUI.Wiring.cs:45` | ok |
| `Pressed` | Button | TranslationGameUI | `Close` | `godot/Game/Translation/UI/TranslationGameUI.Wiring.cs:36` | `godot/Game/Translation/UI/TranslationGameUI.Wiring.cs:46` | ok |
| `Pressed` | Button | TranslationGameUI | `Close` | `godot/Game/Translation/UI/TranslationGameUI.Wiring.cs:37` | `godot/Game/Translation/UI/TranslationGameUI.Wiring.cs:47` | ok |
| `MouseEntered` | ColorRect | WordTile | `OnPointerEnter` | `godot/Game/Translation/UI/WordTile.cs:58` | `godot/Game/Translation/UI/WordTile.cs:65` | ok |
| `MouseExited` | ColorRect | WordTile | `OnPointerExit` | `godot/Game/Translation/UI/WordTile.cs:59` | `godot/Game/Translation/UI/WordTile.cs:66` | ok |
| `Resized` | ColorRect | WordTile | `FitFont` | `godot/Game/Translation/UI/WordTile.cs:60` | `godot/Game/Translation/UI/WordTile.cs:67` | ok |
| `Confirmed` | AcceptDialog | AndroidSetupChecker | `dialog.QueueFree` | `godot/addons/g3mm4_android_llm/AndroidSetupChecker.cs:25` | — | sin -= |
| `Canceled` | AcceptDialog | AndroidSetupChecker | `dialog.QueueFree` | `godot/addons/g3mm4_android_llm/AndroidSetupChecker.cs:26` | — | sin -= |
| `Pressed` | Button | MobileKeyButton | `OnPressed` | `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyButton.cs:22` | `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyButton.cs:24` | ok |
| `Resized` | Control | MobileKeyboard | `OnPanelResized` | `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.cs:41` | `godot/addons/g3mm4_mobile_sim/Keyboard/MobileKeyboard.cs:62` | ok |
| `FocusExited` | Control | MobileSim | `OnTargetFocusExited` | `godot/addons/g3mm4_mobile_sim/MobileSim.Target.cs:21` | `godot/addons/g3mm4_mobile_sim/MobileSim.Target.cs:34` | ok |
| `TreeExiting` | Control | MobileSim | `OnTargetFocusExited` | `godot/addons/g3mm4_mobile_sim/MobileSim.Target.cs:22` | `godot/addons/g3mm4_mobile_sim/MobileSim.Target.cs:35` | ok |
| `GuiInput` | Control | MobileSim | `OnTargetGuiInput` | `godot/addons/g3mm4_mobile_sim/MobileSim.Target.cs:23` | `godot/addons/g3mm4_mobile_sim/MobileSim.Target.cs:36` | ok |
| `EditingToggled` | LineEdit | MobileSim | `OnTargetEditingToggled` | `godot/addons/g3mm4_mobile_sim/MobileSim.Target.cs:24` | `godot/addons/g3mm4_mobile_sim/MobileSim.Target.cs:37` | ok |
| `GuiFocusChanged` | Viewport | MobileSim | `OnGuiFocusChanged` | `godot/addons/g3mm4_mobile_sim/MobileSim.cs:87` | `godot/addons/g3mm4_mobile_sim/MobileSim.cs:96` | ok |
| `IdPressed` | PopupMenu | MobileSimEditorPlugin | `OnMenuIdPressed` | `godot/addons/g3mm4_mobile_sim/MobileSimEditorPlugin.cs:31` | `godot/addons/g3mm4_mobile_sim/MobileSimEditorPlugin.cs:40` | ok |

## Conexiones hechas en el editor

Entradas `[connection]` de los `.tscn`: no hay `+=` en el código y el editor las desconecta solo.

| Escena | Señal | Desde | Hacia | Método |
|---|---|---|---|---|
| `godot/Scenes/Cases/Case02Test.tscn` | `pressed` | `Case02_Canvas/Canvas/ReopenReconstructionButton` | `Case02_ReconstructionBinder` | `OpenCurrentPuzzle` |
