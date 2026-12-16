using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace G3MM4.Tests
{
    /// <summary>
    /// Builds throwaway RuneShard instances for loadout tests through
    /// reflection, so the test assembly keeps no compile-time reference to
    /// runtime code. Call <see cref="DestroyAll"/> in TearDown.
    /// </summary>
    internal sealed class ShardTestFactory
    {
        private readonly List<Object> _created = new List<Object>();

        public static Type ShardType() => TestTypeLookup.Find("G3MM4.Gameplay.Shards.Data.RuneShard");

        public object Shard(string id, string rarity = "Common", string topic = "", string faction = "", string word = null)
        {
            var shard = UnityEngine.ScriptableObject.CreateInstance(ShardType());
            Assert.NotNull(shard, "RuneShard should be creatable.");
            Set(shard, "_runeId", id);
            Set(shard, "_displayName", id);
            Set(shard, "_ancestralWord", word ?? id.ToUpperInvariant());
            Set(shard, "_topicTag", topic);
            Set(shard, "_factionTag", faction);
            var rarityField = Field("_rarity");
            rarityField.SetValue(shard, Enum.Parse(rarityField.FieldType, rarity));
            _created.Add(shard);
            return shard;
        }

        public void DestroyAll()
        {
            foreach (var o in _created) if (o != null) Object.DestroyImmediate(o);
            _created.Clear();
        }

        /// <summary>Typed RuneShard[] (or List) so reflection calls bind to IEnumerable&lt;RuneShard&gt;.</summary>
        public static Array TypedArray(params object[] shards)
        {
            var arr = Array.CreateInstance(ShardType(), shards.Length);
            for (int i = 0; i < shards.Length; i++) arr.SetValue(shards[i], i);
            return arr;
        }

        private static void Set(object shard, string field, string value) => Field(field).SetValue(shard, value);

        private static FieldInfo Field(string name)
        {
            var f = ShardType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(f, $"RuneShard should have field {name}.");
            return f;
        }
    }
}
