using System.Collections.Generic;
using System.Linq;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>
    /// Keeps the Case03 data consistent with itself: unique shard ids,
    /// required shards drawn from the available set, one red-thread Epic
    /// shard, and every NPC wired to an existing prompt. Unity checked the
    /// seeder's C# tables; in Godot that content is the converted .tres
    /// files, so these tests read them.
    /// </summary>
    public sealed class Case03DesignDataTests
    {
        private const string CasePath = "Cases/Case03_RoboDistritoVapor.tres";
        private const int Epic = 2;

        [Test]
        public void Shards_HaveUniqueCase03Ids_AndMatchTheCaseList()
        {
            var ids = Shards().Select(s => s.String("RuneId")).ToList();
            Assert.AreEqual(14, ids.Count);
            Assert.AreEqual(ids.Count, new HashSet<string>(ids).Count, "Duplicate shard id.");
            foreach (var id in ids)
                StringAssert.StartsWith("case03_", id);

            CollectionAssert.AreEquivalent(ids, Case().RefStems("AvailableShards"));
        }

        [Test]
        public void RequiredShards_AreAvailable_AndIncludeTheRedThread()
        {
            var available = Case().RefStems("AvailableShards");
            var required = Case().RefStems("RequiredShards");

            CollectionAssert.IsSubsetOf(required, available);
            CollectionAssert.Contains(required, "case03_shatter_manifest");
        }

        [Test]
        public void OnlyTheRedThreadShard_IsEpic()
        {
            var epics = Shards().Where(s => s.Int("Rarity") == Epic).Select(s => s.String("RuneId")).ToArray();
            CollectionAssert.AreEqual(new[] { "case03_shatter_manifest" }, epics);
        }

        [Test]
        public void Npcs_PointAtExistingPrompts_ThatUseTheNpcPlaceholder()
        {
            var prompts = TresFile.All("Prompts/Interrogation/Case03");
            var promptPaths = new HashSet<string>();
            foreach (var p in prompts)
            {
                promptPaths.Add("Data/Prompts/Interrogation/Case03/" + p.Stem + ".tres");
                StringAssert.Contains("{NPC}", p.String("Template"));
            }

            var npcs = TresFile.All("NPCs/Case03");
            foreach (var n in npcs)
            {
                Assert.IsTrue(promptPaths.Contains(n.Ref("SystemPromptAsset")),
                    $"NPC {n.String("NpcId")} points at a missing prompt.");
                StringAssert.StartsWith("case03_", n.String("NpcId"));
            }

            CollectionAssert.AreEquivalent(npcs.Select(n => n.Stem), Case().RefStems("Npcs"));
        }

        private static List<TresFile> Shards() => TresFile.All("RuneShards/Case03");
        private static TresFile Case() => TresFile.Load(CasePath);
    }
}
