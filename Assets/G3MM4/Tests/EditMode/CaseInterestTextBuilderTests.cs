using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>CaseInterestTextBuilder.BuildInspection</c>
    /// and <c>BuildDetectivePrompt</c>. Verifies that the Marius prompt
    /// contains every required substitution and that the RELEVANT vs
    /// IRRELEVANT branch behaves as designed.
    /// </summary>
    public class CaseInterestTextBuilderTests
    {
        [Test]
        public void BuildInspection_UsefulReturnsCaseInformationWhenPresent()
        {
            string result = BuildInspection(
                isUseful: true,
                caseInformation: "Custom inspection copy.",
                irrelevantInformation: "",
                rewardShardName: null);
            Assert.AreEqual("Custom inspection copy.", result);
        }

        [Test]
        public void BuildInspection_UsefulFallbackWhenShardNull()
        {
            string result = BuildInspection(
                isUseful: true,
                caseInformation: "",
                irrelevantInformation: "",
                rewardShardName: null);
            Assert.AreEqual("Object marked as relevant, but no shard is configured.", result);
        }

        [Test]
        public void BuildInspection_UselessFallbackWhenNoOverride()
        {
            string result = BuildInspection(
                isUseful: false,
                caseInformation: "",
                irrelevantInformation: "",
                rewardShardName: null);
            StringAssert.StartsWith("There is no clear connection", result);
        }

        [Test]
        public void BuildDetectivePrompt_ContainsClassificationRelevant()
        {
            string result = BuildDetectivePrompt(
                displayName: "Wine Bottle",
                isUseful: true,
                shardWasNew: true,
                inspectionInfo: "A luxury drink trace.");

            StringAssert.Contains("Inspected object: Wine Bottle", result);
            StringAssert.Contains("Classification: relevant to the case", result);
            StringAssert.Contains("New shard in inventory: yes", result);
            StringAssert.Contains("Scan information: A luxury drink trace.", result);
        }

        [Test]
        public void BuildDetectivePrompt_ContainsClassificationIrrelevant()
        {
            string result = BuildDetectivePrompt(
                displayName: "Broken Clock",
                isUseful: false,
                shardWasNew: false,
                inspectionInfo: "Scene dressing only.");

            StringAssert.Contains("Classification: trash or false lead", result);
            StringAssert.Contains("New shard in inventory: no", result);
            StringAssert.Contains("does not grant a language shard", result);
        }

        [Test]
        public void BuildDetectivePrompt_InvokesMariusPersona()
        {
            // The prompt must instruct the model to act as Marius —
            // that's the whole point of the Detective narrator.
            string result = BuildDetectivePrompt(
                displayName: "Any",
                isUseful: false,
                shardWasNew: false,
                inspectionInfo: "");
            StringAssert.Contains("Act as Marius", result);
            StringAssert.Contains("cyberpunk noir", result);
        }

        // ── Reflection helpers ───────────────────────────────────────────

        private static Type BuilderType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Cases.Runtime.CaseInterestTextBuilder");

        private static string BuildInspection(
            bool isUseful, string caseInformation, string irrelevantInformation, string rewardShardName)
        {
            MethodInfo m = BuilderType().GetMethod("BuildInspection",
                BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(m);
            // rewardShard is a RuneShard ScriptableObject — we pass null to
            // exercise the "no shard configured" path, which is all these
            // tests need. Rich shard rendering is exercised at PlayMode.
            return (string)m.Invoke(null,
                new object[] { isUseful, caseInformation, irrelevantInformation, null });
        }

        private static string BuildDetectivePrompt(
            string displayName, bool isUseful, bool shardWasNew, string inspectionInfo)
        {
            MethodInfo m = null;
            foreach (var candidate in BuilderType().GetMethods(BindingFlags.Static | BindingFlags.Public))
            {
                if (candidate.Name != "BuildDetectivePrompt") continue;
                m = candidate; break;
            }
            Assert.NotNull(m, "CaseInterestTextBuilder.BuildDetectivePrompt should exist.");

            // Signature: (displayName, isUseful, rewardShard, shardWasNew,
            //             inspectionInfo, optionalPromptOverride)
            return (string)m.Invoke(null,
                new object[] { displayName, isUseful, null, shardWasNew, inspectionInfo, null });
        }
    }
}
