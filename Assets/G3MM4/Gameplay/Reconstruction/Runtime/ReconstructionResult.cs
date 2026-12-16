using System;

namespace G3MM4.Gameplay.Reconstruction.Runtime
{
    /// <summary>Outcome of one "check" in the reconstruction puzzle.</summary>
    public sealed class ReconstructionResult
    {
        public bool IsCorrect { get; }

        /// <summary>Tiles in the same position as the closest accepted sentence.</summary>
        public int MatchedPositions { get; }

        /// <summary>Word count of the closest accepted sentence.</summary>
        public int ExpectedLength { get; }

        /// <summary>One flag per tile the player placed, true when that tile sits in the right slot.</summary>
        public bool[] PositionMatches { get; }

        /// <summary>Planted words the player used, in the order they were placed.</summary>
        public string[] TrapWordsUsed { get; }

        /// <summary>The accepted sentence the answer was compared against.</summary>
        public string ClosestSentence { get; }

        public float Accuracy => ExpectedLength == 0 ? 0f : (float)MatchedPositions / ExpectedLength;

        public ReconstructionResult(bool isCorrect, int matchedPositions, int expectedLength,
            bool[] positionMatches, string[] trapWordsUsed, string closestSentence)
        {
            IsCorrect = isCorrect;
            MatchedPositions = matchedPositions;
            ExpectedLength = expectedLength;
            PositionMatches = positionMatches ?? Array.Empty<bool>();
            TrapWordsUsed = trapWordsUsed ?? Array.Empty<string>();
            ClosestSentence = closestSentence ?? string.Empty;
        }
    }
}
