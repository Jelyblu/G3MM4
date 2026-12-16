using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>Room404UnlockGate.MatchesRequiredNpc</c>.
    /// Full IsUnlocked coverage requires a live CaseController (MonoBehaviour)
    /// which is only sensible under PlayMode, so we cover the pure-function
    /// piece here and defer the MonoBehaviour-dependent path.
    /// </summary>
    public class Room404UnlockGateTests
    {
        [Test]
        public void MatchesRequiredNpc_TrueWhenIdsMatchCaseInsensitive()
        {
            object gate = NewGate("aegis_7");
            Assert.IsTrue(MatchesRequiredNpc(gate, npcId: "aegis_7"));
            Assert.IsTrue(MatchesRequiredNpc(gate, npcId: "AEGIS_7"));
            Assert.IsTrue(MatchesRequiredNpc(gate, npcId: "Aegis_7"));
        }

        [Test]
        public void MatchesRequiredNpc_FalseWhenIdsDiffer()
        {
            object gate = NewGate("aegis_7");
            Assert.IsFalse(MatchesRequiredNpc(gate, npcId: "kaito"));
            Assert.IsFalse(MatchesRequiredNpc(gate, npcId: "eidolon_404"));
        }

        [Test]
        public void MatchesRequiredNpc_FalseWhenNpcIsNull()
        {
            object gate = NewGate("aegis_7");
            MethodInfo m = gate.GetType().GetMethod("MatchesRequiredNpc",
                BindingFlags.Public | BindingFlags.Instance);
            bool result = (bool)m.Invoke(gate, new object[] { null });
            Assert.IsFalse(result);
        }

        [Test]
        public void MatchesRequiredNpc_TrueWhenGateHasEmptyRequiredId()
        {
            // Convention: empty _requiredNpcId means "any NPC counts as
            // a match" — for cases without a specific gatekeeper.
            object gate = NewGate("");
            Assert.IsTrue(MatchesRequiredNpc(gate, npcId: "kaito"));
            Assert.IsTrue(MatchesRequiredNpc(gate, npcId: "anyone"));
        }

        // ── Reflection helpers ───────────────────────────────────────────

        private static Type GateType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Cases.Runtime.UI.Room404UnlockGate");

        private static Type NpcProfileType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Interrogation.Data.NPCProfile");

        private static object NewGate(string requiredNpcId)
        {
            // Constructor signature: (string requiredNpcId, string completedObjectiveId)
            var ctor = GateType().GetConstructor(new[] { typeof(string), typeof(string) });
            Assert.NotNull(ctor);
            return ctor.Invoke(new object[] { requiredNpcId, "interrogate_aegis" });
        }

        private static bool MatchesRequiredNpc(object gate, string npcId)
        {
            var npc = UnityEngine.ScriptableObject.CreateInstance(NpcProfileType());
            try
            {
                // Set the NpcId string via SerializedObject-free reflection.
                var so = new UnityEditor.SerializedObject(npc);
                so.FindProperty("_npcId").stringValue = npcId ?? "";
                so.ApplyModifiedPropertiesWithoutUndo();

                MethodInfo m = gate.GetType().GetMethod("MatchesRequiredNpc",
                    BindingFlags.Public | BindingFlags.Instance);
                return (bool)m.Invoke(gate, new object[] { npc });
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(npc);
            }
        }
    }
}
