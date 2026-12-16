using G3MM4.Reconstruction;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary><c>ReconstructionPuzzle.AcceptedSentences</c>.</summary>
    public class ReconstructionSentencesTests
    {
        [Test]
        public void TargetFirst_ThenNonBlankVariants() =>
            CollectionAssert.AreEqual(new[] { "A b.", "B a." },
                ReconstructionSentences.Accepted("A b.", new[] { " ", "B a.", null }));

        [Test]
        public void BlankTarget_IsSkipped() =>
            CollectionAssert.AreEqual(new[] { "B a." }, ReconstructionSentences.Accepted("", new[] { "B a." }));

        [Test]
        public void NullVariants_GiveOnlyTarget() =>
            CollectionAssert.AreEqual(new[] { "A b." }, ReconstructionSentences.Accepted("A b.", null));
    }
}
