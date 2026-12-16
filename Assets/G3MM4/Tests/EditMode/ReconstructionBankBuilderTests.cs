using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    public class ReconstructionBankBuilderTests
    {
        [Test]
        public void Build_ContainsEveryWordAndTrap()
        {
            List<string> bank = Build("The suspect broke the window.", new[] { "breaked" }, false, 7);
            CollectionAssert.AreEquivalent(
                new[] { "the", "suspect", "broke", "the", "window", "breaked" }, bank);
        }

        [Test]
        public void Build_LowercasesFirstWordByDefault()
        {
            List<string> bank = Build("The guard lied.", null, false, 3);
            Assert.IsFalse(bank.Contains("The"));
            Assert.IsTrue(bank.Contains("the"));
        }

        [Test]
        public void Build_KeepsFirstWordCaseWhenAsked()
        {
            List<string> bank = Build("Solace signed the waiver.", null, true, 3);
            Assert.IsTrue(bank.Contains("Solace"));
        }

        [Test]
        public void Build_KeepsPronounICapitalised()
        {
            List<string> bank = Build("I saw the guard.", null, false, 3);
            Assert.IsTrue(bank.Contains("I"));
        }

        [Test]
        public void Build_SameSeedGivesSameOrder()
        {
            CollectionAssert.AreEqual(
                Build("The suspect broke the window.", new[] { "windows" }, false, 42),
                Build("The suspect broke the window.", new[] { "windows" }, false, 42));
        }

        [Test]
        public void Build_NeverStartsInTheAnswerOrder()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                List<string> bank = Build("Kade sold it", null, true, seed);
                Assert.IsFalse(bank[0] == "Kade" && bank[1] == "sold" && bank[2] == "it",
                    $"Seed {seed} produced the answer order.");
            }
        }

        // ── Reflection helpers ───────────────────────────────────────────

        private static List<string> Build(string target, string[] traps, bool keepCase, int seed)
        {
            Type t = TestTypeLookup.Find("G3MM4.Gameplay.Reconstruction.Runtime.ReconstructionBankBuilder");
            MethodInfo m = t.GetMethod("Build", BindingFlags.Static | BindingFlags.Public);
            Assert.NotNull(m, "ReconstructionBankBuilder.Build should exist.");
            return (List<string>)m.Invoke(null, new object[] { target, traps, keepCase, seed });
        }
    }
}
