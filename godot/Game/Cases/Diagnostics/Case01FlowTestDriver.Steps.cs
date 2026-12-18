using System;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Cases;
using G3MM4.Game.Cases.UI;
using G3MM4.Game.Detective.UI;
using G3MM4.Game.Inference;
using G3MM4.Game.Interrogation.UI;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Cases.Diagnostics
{
    public partial class Case01FlowTestDriver
    {
        private CaseController _controller;

        private async Task<bool> PlayCase01()
        {
            if (!await WaitUntil(() => CaseController.RunningForDiagnostics != null)) return false;
            _controller = CaseController.RunningForDiagnostics;
            var inspection = FindInScene<CaseInterestInspectionUI>();
            var engine = InferenceEngineBase.Find(inspection, inspection.InferenceEngine);
            if (!await WaitUntil(() => engine.State is ModelLoadState.Ready or ModelLoadState.Failed)) return false;
            if (!Check(engine.State == ModelLoadState.Ready, $"Ollama is ready ({engine.LastError})")) return false;
            await Frames(60);
            await Shot("case01_start.png");

            var objects = FindAllInScene<CaseInterestObject2D>().OrderByDescending(o => o.IsUseful).ToArray();
            Check(objects.Length == 10 && objects.Count(o => o.IsUseful) == 8, $"10 interest objects, 8 useful ({objects.Length})");
            // The case starts on load and Marius' briefing blocks the scene until ENTENDIDO.
            var communicator = FindInScene<DetectiveCommunicatorUI>();
            if (!await WaitUntil(() => !engine.IsGenerating)) return false;
            if (!Check(communicator.AcknowledgeButton.Visible && communicator.BriefingBlocker.Visible,
                       "loading the case opens Marius' briefing and blocks the scene")) return false;
            Check(communicator.AnswerLabel.Text.Trim().Length > 0, $"briefing: {communicator.AnswerLabel.Text.Trim()}");
            Check(!communicator.AnswerWaiting.Visible, "the communicator's waiting line is gone once Marius answered");
            if (!Check(!await ClickToScan(objects[0]), $"a click on '{objects[0].DisplayName}' before ENTENDIDO does nothing"))
                return false;
            communicator.AcknowledgeButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(2);
            if (!Check(!communicator.BriefingBlocker.Visible, "ENTENDIDO unblocks the scene")) return false;
            for (int i = 0; i < objects.Length; i++)
            {
                if (i == 0)
                {
                    if (!Check(await ClickToScan(objects[0]), $"a click on '{objects[0].DisplayName}' scans it")) return false;
                }
                else
                {
                    bool discovered = objects[i].Scan();
                    Check(discovered == objects[i].IsUseful, $"scan '{objects[i].DisplayName}' (shard new: {discovered})");
                }
                await Frames(2);
                if (!await WaitUntil(() => !engine.IsGenerating)) return false;
                if (i != 0) continue;
                if (!await WaitUntil(() => inspection.DetectiveLabel.Text.Trim().Length > 0 && !engine.IsGenerating))
                    return false;
                Check(inspection.Root.Visible && inspection.DetectiveLabel.Text.Trim().Length > 0,
                      $"the first inspection card shows Marius' comment: {inspection.DetectiveLabel.Text.Trim()}");
                Check(!inspection.MariusWaiting.Visible, "the card's waiting line is gone once Marius commented");
                await Shot("case01_inspection_card.png");
            }
            Check(_controller.Inventory.DiscoveredShards.Count == 8, "all 8 Case 01 shards are in the inventory");
            var gate = FindInScene<CaseRelevantObjectGate>() ?? _controller.GetNodeOrNull<CaseRelevantObjectGate>("CaseRelevantObjectGate");
            Check(gate != null && gate.IsUnlocked, "the relevant-object gate unlocks");
            Check(_controller.State.CurrentObjective.Type == CaseObjectiveType.InterrogateNpc,
                  $"objective is now '{_controller.State.CurrentObjective.ObjectiveId}'");
            inspection.Hide();

            var guard = FindInScene<CaseGuardInterrogationTarget2D>();
            if (!Check(guard.CanStartInterrogation(), "Aegis-7 accepts the interrogation")) return false;
            var ui = guard.InterrogationUI;
            if (!await ClickToInterrogate(guard, inspection)) return false;
            await Shot("case01_interrogation_open.png");
            if (!await InterrogateAegis(ui)) return false;

            var entrance = FindInScene<Room404EntranceButton>();
            await Frames(20);
            if (!Check(entrance.Button.Visible && !entrance.Button.Disabled, "the Room 404 entrance appears")) return false;
            await Shot("case01_room404_entrance.png");
            entrance.Button.EmitSignal(BaseButton.SignalName.Pressed);
            return await WaitUntil(() => GetTree().CurrentScene?.Name == "Case01Room404");
        }

        private async Task<bool> InterrogateAegis(InterrogationGameUI ui)
        {
            bool forced = OS.GetCmdlineUserArgs().Contains("--force-interrogation");
            for (int turn = 0; !forced && turn < Math.Min(MaxAegisTurns, AegisLines.Length) && !ui.HasResult; turn++)
                if (!await SendLine(ui, AegisLines[turn])) return false;
            if (!forced) await CheckBubbleVoices(ui, "Aegis-7");

            if (ui.HasSuccessfulResult)
            {
                Check(true, $"Aegis-7 cooperated live ({ui.CooperationLevel:0.00})");
                ui.StopButton.EmitSignal(BaseButton.SignalName.Pressed);
            }
            else
            {
                // The LLM did not max the bar: take CaseInterrogationBinder's success path instead, then
                // close the panel the way the player would after any result.
                GD.Print($"{Tag} FORCED: Aegis-7 stayed at {ui.CooperationLevel:0.00}; using the binder's success path");
                _controller.MarkNpcInterrogated(ui.NpcProfile);
                if (_controller.State.CurrentObjective.Type == CaseObjectiveType.InterrogateNpc)
                    _controller.CompleteCurrentObjective();
                ui.UiRoot.Visible = false;
            }
            await Frames(5);
            return Check(_controller.State.HasInterrogated(ui.NpcProfile) && !ui.IsInterrogationVisible,
                         "Aegis-7 counts as interrogated and the panel is closed");
        }

        private async Task<bool> SendLine(InterrogationGameUI ui, string line)
        {
            bool finished = false;
            Action onFinished = () => finished = true;
            ui.TurnFinished += onFinished;
            ui.InputField.Text = line;
            ui.SendButton.EmitSignal(BaseButton.SignalName.Pressed);
            bool done = await WaitUntil(() => finished);
            ui.TurnFinished -= onFinished;
            GD.Print($"{Tag} G3MM4: {line}\n{Tag}   {ui.ConversationHistory.LastOrDefault()} (cooperation {ui.CooperationLevel:0.00})");
            return done;
        }

        private async Task<bool> PlayRoom404()
        {
            Check(CaseController.RunningForDiagnostics == _controller, "the same CaseController reaches Room 404");
            Check(_controller.Inventory.DiscoveredShards.Count == 8, "its shards survive the scene change");
            var room = FindInScene<Room404SceneController>();
            if (!Check(room != null, "Room 404 has its controller")) return false;
            if (!await ReturnFromRoom404AndReenter(room)) return false;
            room = FindInScene<Room404SceneController>();
            await Frames(60);
            await Shot("room404.png");

            room.TalkToEidolonButton.EmitSignal(BaseButton.SignalName.Pressed);
            var ui = room.EidolonInterrogationUI;
            await Frames(10);
            if (!Check(ui.IsInterrogationVisible && ui.NpcProfile.NpcId == "eidolon_404", "the Eidolon-404 session opens")) return false;
            if (!await SendLine(ui, "Eidolon, what happened to Vesper in this room?")) return false;
            await CheckBubbleVoices(ui, "Eidolon-404");
            await Shot("room404_eidolon.png");
            if (!Check(ui.CanExit, "one answer lets G3MM4 leave the session")) return false;
            ui.StopButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(10);
            if (!Check(room.DecisionPanel.Visible, "the decision panel unlocks after the session")) return false;
            await Shot("room404_decision.png");

            room.ProtectButton.EmitSignal(BaseButton.SignalName.Pressed);
            _endingId = _controller.State.SelectedEndingId;
            Check(_endingId == room.ProtectEndingId, $"protecting Vesper selects '{_endingId}'");
            Check(_controller.State.IsCompleted, "the decision completes the case");
            await Frames(20);
            await Shot("room404_ending.png");
            return true;
        }
    }
}
