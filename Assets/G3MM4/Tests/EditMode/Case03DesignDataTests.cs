using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Keeps the Case03 seeder data consistent with itself: unique shard
    /// ids, required shards drawn from the available set, one red-thread
    /// Epic shard, and every NPC wired to an existing prompt.
    /// </summary>
    public sealed class Case03DesignDataTests
    {
        private const BindingFlags StaticAny = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void Shards_HaveUniqueCase03Ids_AndMatchTheCaseList()
        {
            var ids = ShardIds();
            Assert.AreEqual(14, ids.Count);
            Assert.AreEqual(ids.Count, new HashSet<string>(ids).Count, "Duplicate shard id.");
            foreach (var id in ids)
                StringAssert.StartsWith("case03_", id);

            CollectionAssert.AreEquivalent(ids, CaseStems("AllShardStems"));
        }

        [Test]
        public void RequiredShards_AreAvailable_AndIncludeTheRedThread()
        {
            var available = CaseStems("AllShardStems");
            var required = CaseStems("RequiredShardStems");

            CollectionAssert.IsSubsetOf(required, available);
            CollectionAssert.Contains(required, "case03_shatter_manifest");
        }

        [Test]
        public void OnlyTheRedThreadShard_IsEpic()
        {
            var epics = new List<string>();
            foreach (var def in ShardDefs())
            {
                if (Field(def, "Rarity").ToString() == "Epic")
                    epics.Add((string)Field(def, "ShardId"));
            }

            CollectionAssert.AreEqual(new[] { "case03_shatter_manifest" }, epics);
        }

        [Test]
        public void Npcs_PointAtExistingPrompts_ThatUseTheNpcPlaceholder()
        {
            var npcData = TestTypeLookup.Find("G3MM4.Editor.Case03.Case03SeederNpcData");
            var prompts = (IEnumerable)npcData.GetMethod("PromptDefs", StaticAny).Invoke(null, null);
            var npcs = (IEnumerable)npcData.GetMethod("NpcDefs", StaticAny).Invoke(null, null);

            var promptStems = new HashSet<string>();
            foreach (var p in prompts)
            {
                promptStems.Add((string)Field(p, "FileStem"));
                StringAssert.Contains("{NPC}", (string)Field(p, "Template"));
            }

            var npcStems = new List<string>();
            foreach (var n in npcs)
            {
                npcStems.Add((string)Field(n, "FileStem"));
                Assert.IsTrue(promptStems.Contains((string)Field(n, "PromptFileStem")),
                    $"NPC {Field(n, "NpcId")} points at a missing prompt.");
                StringAssert.StartsWith("case03_", (string)Field(n, "NpcId"));
            }

            CollectionAssert.AreEquivalent(npcStems, CaseStems("NpcStems"));
        }

        private static List<object> ShardDefs()
        {
            var shardData = TestTypeLookup.Find("G3MM4.Editor.Case03.Case03SeederShardData");
            var all = (IEnumerable)shardData.GetMethod("All", StaticAny).Invoke(null, null);
            var list = new List<object>();
            foreach (var d in all) list.Add(d);
            return list;
        }

        private static List<string> ShardIds()
        {
            var ids = new List<string>();
            foreach (var d in ShardDefs()) ids.Add((string)Field(d, "ShardId"));
            return ids;
        }

        private static string[] CaseStems(string method)
        {
            var caseData = TestTypeLookup.Find("G3MM4.Editor.Case03.Case03SeederCaseData");
            return (string[])caseData.GetMethod(method, StaticAny).Invoke(null, null);
        }

        private static object Field(object instance, string name)
        {
            var field = instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing field {name}.");
            return field.GetValue(instance);
        }
    }
}
