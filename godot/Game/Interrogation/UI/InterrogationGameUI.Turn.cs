using System;
using System.Collections.Generic;
using System.Threading;
using G3MM4.Game.Interrogation;
using G3MM4.Inference;
using G3MM4.Interrogation;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>Send / receive loop, result signaling and stop / exit.</summary>
    public partial class InterrogationGameUI
    {
        private async void OnSend()
        {
            if (InputField == null)
            {
                ReportSendBlocked("Cannot send: input field is not configured.");
                return;
            }
            string playerText = InputField.Text.Trim();
            if (string.IsNullOrEmpty(playerText)) return;

            if (!ValidateEngineCanRespond(out string blockedReason))
            {
                ReportSendBlocked(blockedReason);
                RefreshInteraction();
                return;
            }
            if (!_sessionResetter.EnsureReset(_engine, ReportSendBlocked))
            {
                RefreshInteraction();
                return;
            }

            InputField.Text = "";
            _chatView.Add(ChatBubble.Role.Player, playerText);
            _conversationHistory.Add($"G3MM4: \"{playerText}\"");

            _isGenerating = true;
            _statusPresenter.UpdateSendStopButtons(true, _canExit);

            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            try
            {
                var ctx = BuildTurnContext(playerText);
                string prompt = InterrogationPromptBuilder.Build(ctx);

                var response = await _engine.GenerateStructuredAsync<InterrogationResponse>(
                    prompt, InterrogationResponse.JsonSchema, _cts.Token);
                if (!IsInstanceValid(this)) return;

                ProcessResponse(response, ctx.IsEidolonActive, playerText);
            }
            catch (OperationCanceledException)
            {
                if (!IsInstanceValid(this)) return;
                _chatView.Add(ChatBubble.Role.Grammar, "Response interrupted.");
            }
            catch (Exception ex)
            {
                if (!IsInstanceValid(this)) return;
                GD.PushError($"[InterrogationGameUI] Inference failed: {ex}");
                _chatView.Add(ChatBubble.Role.Grammar, $"The inference channel failed: {ex.Message}");
            }

            _isGenerating = false;
            _statusPresenter.UpdateSendStopButtons(false, _canExit);
            RefreshInteraction();
            TurnFinished?.Invoke();
        }

        /// <summary>Sends a line chosen outside the input field (Easy-mode options).</summary>
        public void SubmitPlayerLine(string text)
        {
            if (InputField == null || string.IsNullOrWhiteSpace(text)) return;
            InputField.Text = text;
            OnSend();
        }

        private void OnInputSubmitted(string _) => OnSend();

        private bool ValidateEngineCanRespond(out string blockedReason)
        {
            blockedReason = null;
            if (_isGenerating) { blockedReason = $"{ActiveNpcName} is still responding."; return false; }
            ResolveEngine();
            if (_engine == null) { blockedReason = "Inference engine is not configured."; return false; }
            if (_engine.State != ModelLoadState.Ready)
            {
                blockedReason = _engine.State == ModelLoadState.Failed && !string.IsNullOrWhiteSpace(_engine.LastError)
                    ? $"Inference engine failed: {_engine.LastError}"
                    : $"Inference engine is {_engine.State}. Wait for it to finish loading.";
                return false;
            }
            if (_engine.IsGenerating) { blockedReason = $"{ActiveNpcName} is still responding."; return false; }
            return true;
        }

        private InterrogationTurnContext BuildTurnContext(string playerText)
        {
            var caseController = CaseController != null && IsInstanceValid(CaseController) ? CaseController : null;
            return new InterrogationTurnContext(
                NpcProfile, NpcName, SystemPrompt,
                _conversationHistory,
                caseController != null ? (caseController.CaseData ?? caseController.State.Case) : null,
                caseController?.State, caseController?.Inventory,
                _cooperationLevel, _interrogationSucceeded,
                RevealCaseTruthAtMaxCooperation, playerText,
                ShardLoadoutSession.Current);
        }

        private void ProcessResponse(InterrogationResponse response, bool eidolonActive, string playerText)
        {
            string npcDialogue = response != null ? response.npc_dialogue : "";
            if (!string.IsNullOrWhiteSpace(npcDialogue))
            {
                _chatView.Add(ChatBubble.Role.Npc, npcDialogue);
                _conversationHistory.Add($"NPC: \"{npcDialogue}\"");
                RegisterNpcResponse();
            }
            else
            {
                GD.PushWarning("[InterrogationGameUI] Inference returned an empty npc_dialogue.");
                _chatView.Add(ChatBubble.Role.Grammar, "The model returned an empty NPC response. Try asking again.");
            }

            string feedback = InterrogationGrammarFilter.ForDisplay(
                response != null ? response.grammar_feedback : "", eidolonActive);
            if (!string.IsNullOrWhiteSpace(feedback))
                _chatView.Add(ChatBubble.Role.Grammar, feedback);

            float tension = response != null ? Math.Clamp(response.tension_level, -1f, 1f) : 0f;
            _cooperationLevel = Math.Clamp(_cooperationLevel
                + _loadoutEffects.AdjustCooperationDelta(tension * 0.15f)
                + CreditShardUsage(playerText, tension), 0f, 1f);
            _coopBar.SetLevel(_cooperationLevel);

            if (!_interrogationSucceeded && _cooperationLevel >= 1f)
            {
                _chatView.Add(ChatBubble.Role.Grammar,
                    $"-- COOPERATION MAXED -- {ActiveNpcName} will now answer directly. You may continue or exit.");
                EmitResult(success: true);
            }
            else if (!_interrogationFailed && _cooperationLevel <= 0f)
            {
                _chatView.Add(ChatBubble.Role.Grammar,
                    "-- TRUST BROKEN -- NPC refuses to talk. Exit and try again later.");
                EmitResult(success: false);
            }
        }

        private float CreditShardUsage(string playerText, float tension)
        {
            var credited = new List<IRuneShard>();
            float bonus = _loadoutEffects.CreditShardUsage(playerText, tension, credited);
            string line = InterrogationLoadoutEffects.UsageMessage(credited, bonus);
            if (!string.IsNullOrEmpty(line)) _chatView.Add(ChatBubble.Role.Grammar, line);
            return bonus;
        }

        private void RegisterNpcResponse()
        {
            _npcResponseCount++;
            if (AllowExitAfterFirstResponse && !_canExit && !_interrogationFailed)
                _canExit = true;
        }

        private void EmitResult(bool success)
        {
            if (_resultEmitted) return;
            _resultEmitted = true;
            _interrogationSucceeded = success;
            _interrogationFailed = !success;
            _canExit = true;

            if (success) InterrogationSucceeded?.Invoke(NpcProfile);
            else InterrogationFailed?.Invoke(NpcProfile);
            _statusPresenter.UpdateSendStopButtons(false, _canExit);
        }

        // ── Stop / exit ──────────────────────────────────────────────────

        private void OnStopOrExit()
        {
            if (_canExit && !_isGenerating) { CloseInterrogation(); return; }
            OnStop();
        }

        private void OnStop()
        {
            _cts?.Cancel();
            _isGenerating = false;
            _statusPresenter.UpdateSendStopButtons(false, _canExit);
        }

        private void CloseInterrogation()
        {
            bool succeeded = _interrogationSucceeded;
            NPCProfile profile = NpcProfile;
            _cts?.Cancel();
            _isGenerating = false;
            SetUiVisible(false);
            InterrogationClosed?.Invoke(profile, succeeded);
        }
    }
}
