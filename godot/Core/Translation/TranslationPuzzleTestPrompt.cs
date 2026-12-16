namespace G3MM4.Translation
{
    /// <summary>
    /// Prompt and log text of the <c>TranslationPuzzleTest</c> smoke node, which
    /// asks for a structured <see cref="TranslationPuzzle"/> (the path the real
    /// minigame abandoned for the plaintext protocol). Copied byte for byte.
    /// </summary>
    public static class TranslationPuzzleTestPrompt
    {
        public static string Build(TranslationTopicTag topicTag, TranslationDifficulty difficultyLevel, string grammarFocus)
        {
            string topic = topicTag.ToString().ToLowerInvariant();
            string difficulty = difficultyLevel.ToString().ToLowerInvariant();
            int wordTarget = difficultyLevel switch
            {
                TranslationDifficulty.Easy   => 5,
                TranslationDifficulty.Medium => 8,
                TranslationDifficulty.Hard   => 12,
                _ => 8
            };
            int distractorCount = difficultyLevel switch
            {
                TranslationDifficulty.Easy   => 2,
                TranslationDifficulty.Medium => 4,
                TranslationDifficulty.Hard   => 6,
                _ => 4
            };

            string grammarLine = string.IsNullOrWhiteSpace(grammarFocus)
                ? ""
                : $"The English sentence should emphasize the grammar point: {grammarFocus}. ";

            return
                "You generate content for a cyberpunk language-learning game where the player " +
                "intercepts English communications and translates them to Spanish for the black market.\n\n" +
                "CRITICAL FORMAT RULE: `correct_words` and `distractor_words` are arrays where each " +
                "element is a SINGLE WORD (no spaces inside any element). NEVER put a full sentence " +
                "in one element. NEVER put alternative translations. One word per slot, always.\n\n" +
                "EXAMPLE of correct output shape (do not copy the content — just the shape):\n" +
                "{\n" +
                "  \"source_text\": \"The runner hacked the server last night.\",\n" +
                "  \"correct_words\": [\"El\", \"corredor\", \"hackeó\", \"el\", \"servidor\", \"anoche.\"],\n" +
                "  \"distractor_words\": [\"corrió\", \"ayer\", \"la\", \"computadora\"],\n" +
                "  \"difficulty\": \"easy\",\n" +
                "  \"topic_tag\": \"technical\"\n" +
                "}\n\n" +
                $"Now create ONE new puzzle with topic='{topic}' and difficulty='{difficulty}'.\n" +
                $"- source_text: a single English sentence, roughly {wordTarget} words, in character with the '{topic}' theme. " +
                grammarLine +
                "Use natural, idiomatic English (not textbook English).\n" +
                "- correct_words: the Spanish translation tokenised word-by-word in reading order. " +
                "Split on spaces; keep punctuation attached to the preceding word (e.g. 'anoche.'). " +
                "Joining these tokens with single spaces must yield the fluent Spanish translation. " +
                "No element may contain spaces.\n" +
                $"- distractor_words: exactly {distractorCount} single Spanish words (no spaces each) " +
                "that look plausible in this context but do NOT appear in correct_words. Mix common " +
                "mistakes, false friends, wrong tenses, or near-synonyms. Never duplicate any word " +
                "from correct_words.\n" +
                $"- difficulty: must be exactly '{difficulty}'.\n" +
                $"- topic_tag: must be exactly '{topic}'.\n";
        }

        public static string Describe(TranslationPuzzle p)
        {
            string correct = p.correct_words != null ? string.Join(" ", p.correct_words) : "(null)";
            string distractors = p.distractor_words != null ? string.Join(", ", p.distractor_words) : "(null)";

            return
                "[TranslationPuzzleTest] ✓ Puzzle received:\n" +
                $"  topic: {p.topic_tag}   difficulty: {p.difficulty}\n" +
                $"  EN: {p.source_text}\n" +
                $"  ES (solution): {correct}\n" +
                $"  distractors: {distractors}";
        }
    }
}
