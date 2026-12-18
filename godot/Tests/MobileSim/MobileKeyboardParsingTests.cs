using System;
using G3MM4.MobileSim;
using NUnit.Framework;

namespace G3MM4.Tests.MobileSim
{
    public class MobileKeyboardLayoutParserTests
    {
        [Test]
        public void ParseRow_ReadsCharactersAndSpecialKeysWithWidths()
        {
            var keys = MobileKeyboardLayoutParser.ParseRow("{shift:1.5} z ñ , {backspace:1.5} {space:5}");
            Assert.AreEqual(6, keys.Count);
            Assert.AreEqual(MobileKeyKind.Shift, keys[0].Kind);
            Assert.AreEqual(1.5f, keys[0].Width);
            Assert.AreEqual("ñ", keys[2].Text);
            Assert.AreEqual(",", keys[3].Text);
            Assert.AreEqual(MobileKeyKind.Space, keys[5].Kind);
            Assert.AreEqual(5f, keys[5].Width);
        }

        [Test]
        public void ParseRow_EmptyRowHasNoKeys()
        {
            Assert.AreEqual(0, MobileKeyboardLayoutParser.ParseRow("   ").Count);
        }

        [Test]
        public void ParseToken_LiteralBracesAreCharacters()
        {
            Assert.AreEqual("{", MobileKeyboardLayoutParser.ParseToken("{").Text);
            Assert.AreEqual(MobileKeyKind.Character, MobileKeyboardLayoutParser.ParseToken("{}").Kind);
        }

        [Test]
        public void ParseToken_UnknownSpecialKeyIsAnError()
        {
            Assert.Throws<FormatException>(() => MobileKeyboardLayoutParser.ParseToken("{tab}"));
        }

        [Test]
        public void ParseToken_BadWidthFallsBackToOne()
        {
            Assert.AreEqual(1f, MobileKeyboardLayoutParser.ParseToken("{enter:x}").Width);
            Assert.AreEqual(1f, MobileKeyboardLayoutParser.ParseToken("{enter:-2}").Width);
        }
    }

    public class MobileSimGateTests
    {
        [TestCase(false, false, false, false, true, null, false)]
        [TestCase(true, false, false, false, true, "res://Scenes/Lobby.tscn", true)]
        [TestCase(true, false, false, false, false, "res://Scenes/Lobby.tscn", false)]
        [TestCase(true, false, false, false, true, "res://Scenes/Test/Case01FlowTest.tscn", false)]
        [TestCase(true, false, false, false, true, "res://Tools/Screenshot.tscn", false)]
        [TestCase(false, true, false, false, false, "res://Tools/Screenshot.tscn", true)]
        [TestCase(true, true, true, false, true, null, false)]
        [TestCase(true, true, false, true, true, null, false)]
        public void ShouldRun_SettingOnlyInEditorRunsOfGameScenes_FlagAnywhereWithAScreen(
            bool setting, bool flag, bool mobile, bool headless, bool editor, string scene, bool expected)
        {
            Assert.AreEqual(expected, MobileSimGate.ShouldRun(setting, flag, mobile, headless, editor, scene));
        }

        [Test]
        public void LaunchedScene_ResolvesUidAndRelativePathsBeforeTheTestSceneCheck()
        {
            string Resolve(string p) => p == "uid://flowtest" ? "res://Scenes/Test/Case01FlowTest.tscn"
                : p.StartsWith("res://") ? p : "res://" + p;
            string fromUid = MobileSimGate.LaunchedScene(new[] { "uid://flowtest" }, "res://Scenes/Lobby.tscn", Resolve);
            string fromRelative = MobileSimGate.LaunchedScene(new[] { "Tools/Screenshot.tscn" }, "res://Scenes/Lobby.tscn", Resolve);
            string mainAsUid = MobileSimGate.LaunchedScene(new string[0], "uid://flowtest", Resolve);
            Assert.IsTrue(MobileSimGate.IsTestOrToolScene(fromUid));
            Assert.IsTrue(MobileSimGate.IsTestOrToolScene(fromRelative));
            Assert.IsTrue(MobileSimGate.IsTestOrToolScene(mainAsUid));
            Assert.IsFalse(MobileSimGate.ShouldRun(true, false, false, false, true, fromUid));
        }

        [Test]
        public void LaunchedScene_IsTheSceneArgumentBeforeUserArgs()
        {
            Assert.AreEqual("res://Tools/Screenshot.tscn", MobileSimGate.LaunchedScene(
                new[] { "--path", "godot", "res://Tools/Screenshot.tscn", "--", "--scene=res://Scenes/Lobby.tscn" }, "res://Scenes/Lobby.tscn"));
            Assert.AreEqual("res://Scenes/Lobby.tscn", MobileSimGate.LaunchedScene(
                new[] { "--", "--scene=res://x.tscn" }, "res://Scenes/Lobby.tscn"));
        }
    }

    public class MobileKeyCodesTests
    {
        [Test]
        public void ForCharacter_MapsAsciiAndLeavesTheRestToUnicode()
        {
            Assert.AreEqual((long)'A', MobileKeyCodes.ForCharacter('a'));
            Assert.AreEqual((long)'A', MobileKeyCodes.ForCharacter('A'));
            Assert.AreEqual((long)'7', MobileKeyCodes.ForCharacter('7'));
            Assert.AreEqual((long)'@', MobileKeyCodes.ForCharacter('@'));
            Assert.AreEqual(0L, MobileKeyCodes.ForCharacter('ñ'));
            Assert.AreEqual(0L, MobileKeyCodes.ForCharacter('¿'));
        }
    }
}
