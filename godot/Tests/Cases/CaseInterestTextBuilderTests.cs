using G3MM4.Cases;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Cases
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
            string result = CaseInterestTextBuilder.BuildInspection(
                isUseful: true,
                caseInformation: "Custom inspection copy.",
                irrelevantInformation: "",
                rewardShard: null);
            Assert.AreEqual("Custom inspection copy.", result);
        }

        [Test]
        public void BuildInspection_UsefulFallbackWhenShardNull()
        {
            string result = CaseInterestTextBuilder.BuildInspection(
                isUseful: true,
                caseInformation: "",
                irrelevantInformation: "",
                rewardShard: null);
            Assert.AreEqual("Object marked as relevant, but no shard is configured.", result);
        }

        [Test]
        public void BuildInspection_UselessFallbackWhenNoOverride()
        {
            string result = CaseInterestTextBuilder.BuildInspection(
                isUseful: false,
                caseInformation: "",
                irrelevantInformation: "",
                rewardShard: null);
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

        // ── Beyond the Unity suite: shard rendering and the prompt override ──

        [Test]
        public void BuildInspection_UsefulWithShardListsItsFields()
        {
            var shard = new FakeRuneShard
            {
                DisplayName = "WINE", AncestralWord = "WINE", BajoDialecto = "vino",
                Category = G3MM4.Shards.RuneShardCategory.Noun, Description = "A drink."
            };
            string result = CaseInterestTextBuilder.BuildInspection(true, "", "", shard);
            Assert.AreEqual(
                "Shard: WINE\nWorld term: WINE\nInternal meaning: vino\nCategory: Noun\nNote: A drink.", result);
        }

        [Test]
        public void BuildDetectivePrompt_OverrideAssetReplacesTheDefaultTemplate()
        {
            var shard = new FakeRuneShard { DisplayName = "WINE", AncestralWord = "WINE", BajoDialecto = "vino" };
            var asset = new FakePromptAsset { Template = "Look at {DisplayName}. {ShardLine} New={NewShard}" };
            string result = CaseInterestTextBuilder.BuildDetectivePrompt("Glass", true, shard, true, "info", asset);
            Assert.AreEqual("Look at Glass. It grants shard WINE: WINE maps to vino. New=yes", result);
        }

        private static string BuildDetectivePrompt(
            string displayName, bool isUseful, bool shardWasNew, string inspectionInfo) =>
            CaseInterestTextBuilder.BuildDetectivePrompt(
                displayName, isUseful, null, shardWasNew, inspectionInfo, null);
    }
}
