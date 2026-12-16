using System.Collections.Generic;

namespace G3MM4.Reconstruction
{
    public static class ReconstructionSentences
    {
        /// <summary>Target sentence first, then every non-blank variant.</summary>
        public static string[] Accepted(string targetSentence, IReadOnlyList<string> acceptedVariants)
        {
            int extra = acceptedVariants != null ? acceptedVariants.Count : 0;
            var list = new List<string>(1 + extra);
            if (!string.IsNullOrWhiteSpace(targetSentence))
                list.Add(targetSentence);
            for (int i = 0; i < extra; i++)
            {
                if (!string.IsNullOrWhiteSpace(acceptedVariants[i]))
                    list.Add(acceptedVariants[i]);
            }
            return list.ToArray();
        }
    }
}
