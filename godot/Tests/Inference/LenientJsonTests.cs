using System.Text.Json;
using G3MM4.Inference;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Inference
{
    /// <summary>
    /// Locks the JsonUtility semantics the structured-output DTOs rely on: Unity-style public
    /// fields, missing members keep defaults, unknown members and enum values pass through.
    /// </summary>
    public class LenientJsonTests
    {
        public enum Mood { Calm, Angry }

        public class FieldDto
        {
            public string npc_dialogue;
            public float tension_level;
            public string grammar_feedback = "unset";
            public string[] words;
            public Mood mood;
        }

        [Test]
        public void FromJson_ReadsPublicFieldsBySnakeCaseName()
        {
            var dto = LenientJson.FromJson<FieldDto>("{\"npc_dialogue\":\"Get lost.\",\"tension_level\":-0.4}");
            Assert.AreEqual("Get lost.", dto.npc_dialogue);
            Assert.AreEqual(-0.4f, dto.tension_level, 1e-6);
        }

        [Test]
        public void FromJson_MissingFieldKeepsInitializer()
        {
            var dto = LenientJson.FromJson<FieldDto>("{\"npc_dialogue\":\"x\"}");
            Assert.AreEqual("unset", dto.grammar_feedback);
            Assert.IsNull(dto.words);
        }

        [Test]
        public void FromJson_IgnoresUnknownMembers()
        {
            var dto = LenientJson.FromJson<FieldDto>("{\"extra\":{\"a\":[1,2]},\"npc_dialogue\":\"ok\"}");
            Assert.AreEqual("ok", dto.npc_dialogue);
        }

        [Test]
        public void FromJson_IsCaseSensitiveLikeJsonUtility()
        {
            var dto = LenientJson.FromJson<FieldDto>("{\"NPC_DIALOGUE\":\"ignored\"}");
            Assert.IsNull(dto.npc_dialogue);
        }

        [Test]
        public void FromJson_AcceptsEnumAsIntegerWithoutValidation()
        {
            Assert.AreEqual(Mood.Angry, LenientJson.FromJson<FieldDto>("{\"mood\":1}").mood);
            Assert.AreEqual((Mood)7, LenientJson.FromJson<FieldDto>("{\"mood\":7}").mood);
        }

        [Test]
        public void FromJson_ReadsArrays()
        {
            var dto = LenientJson.FromJson<FieldDto>("{\"words\":[\"Este\",\"es\"]}");
            CollectionAssert.AreEqual(new[] { "Este", "es" }, dto.words);
        }

        [Test]
        public void FromJson_ThrowsOnMalformedJson()
        {
            Assert.Throws<JsonException>(() => LenientJson.FromJson<FieldDto>("{\"npc_dialogue\": "));
        }
    }
}
