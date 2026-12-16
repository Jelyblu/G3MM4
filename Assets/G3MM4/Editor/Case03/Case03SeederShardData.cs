using G3MM4.Gameplay.Shards.Data;

namespace G3MM4.Editor.Case03
{
    /// <summary>
    /// The 14 RuneShard definitions Case03 introduces to the player, pinned
    /// from documentacion/Case03/design.md. Vocabulary is foundry and
    /// ledger English plus the grammar markers the case teaches: present
    /// perfect (already, yet, since) and modal deduction (must have).
    /// </summary>
    internal static class Case03SeederShardData
    {
        internal struct Def
        {
            public string ShardId;
            public string DisplayName;
            public string AncestralWord;
            public string BajoDialecto;
            public RuneShardCategory Category;
            public RuneShardRarity Rarity;
            public string GrammarTag;
            public string Topic;
            public string Faction;
            public string Description;
        }

        internal static Def[] All() => new[]
        {
            new Def {
                ShardId="case03_ledger", DisplayName="LEDGER",
                AncestralWord="ledger", BajoDialecto="libro de registro",
                Category=RuneShardCategory.Noun, Rarity=RuneShardRarity.Common,
                GrammarTag="countable noun (ledger / ledgers)",
                Topic="corporate-legal", Faction="Steam Guild",
                Description="The brass-bound book where the Seven Cauldrons records every unit that enters the furnace. Foreman Holloway signs each page himself, and every page balances a little too well."
            },
            new Def {
                ShardId="case03_tonnage", DisplayName="TONNAGE",
                AncestralWord="tonnage", BajoDialecto="tonelaje",
                Category=RuneShardCategory.Quantity, Rarity=RuneShardRarity.Common,
                GrammarTag="uncountable noun; takes 'much', not 'many'",
                Topic="corporate-legal", Faction="Steam Guild",
                Description="Total weight delivered to the furnace. Forty chassis came in last month; the slag scale only registered the tonnage of twenty-six."
            },
            new Def {
                ShardId="case03_discrepancy", DisplayName="DISCREPANCY",
                AncestralWord="discrepancy", BajoDialecto="discrepancia",
                Category=RuneShardCategory.Noun, Rarity=RuneShardRarity.Rare,
                GrammarTag="countable noun (discrepancy / discrepancies); 'a discrepancy between A and B'",
                Topic="corporate-legal", Faction="Steam Guild",
                Description="The gap between what the ledger says and what the scale weighed. Guild auditors are trained to look away from small ones; this one is fourteen bodies wide."
            },
            new Def {
                ShardId="case03_already", DisplayName="ALREADY",
                AncestralWord="already", BajoDialecto="ya",
                Category=RuneShardCategory.Adverb, Rarity=RuneShardRarity.Common,
                GrammarTag="adverb; present perfect, between 'has/have' and the participle",
                Topic="corporate-legal", Faction="Steam Guild",
                Description="Holloway's favorite word: 'Unit 4471 has already been melted.' It closes a question without ever saying when."
            },
            new Def {
                ShardId="case03_yet", DisplayName="YET",
                AncestralWord="yet", BajoDialecto="todavía / aún",
                Category=RuneShardCategory.Adverb, Rarity=RuneShardRarity.Common,
                GrammarTag="adverb; present perfect questions and negatives, end of sentence",
                Topic="corporate-legal", Faction="Steam Guild",
                Description="The word that reopens what 'already' closed: 'Has the cart left yet?' Ask it at the right moment and the foundry gets very quiet."
            },
            new Def {
                ShardId="case03_since", DisplayName="SINCE",
                AncestralWord="since", BajoDialecto="desde",
                Category=RuneShardCategory.Phrase, Rarity=RuneShardRarity.Common,
                GrammarTag="preposition/conjunction; 'since' + point in time vs 'for' + duration",
                Topic="corporate-legal", Faction="Steam Guild",
                Description="Stamped on every page header: 'Balanced since the spring audit.' A point in time, not a length of time. The fraud started the week after that stamp."
            },
            new Def {
                ShardId="case03_furnace", DisplayName="FURNACE",
                AncestralWord="furnace", BajoDialecto="horno de fundición",
                Category=RuneShardCategory.Noun, Rarity=RuneShardRarity.Common,
                GrammarTag="countable noun (furnace / furnaces)",
                Topic="foundry-tech", Faction="Steam Guild",
                Description="Cauldron Three, the Order-sanctioned furnace for defective automata. Its flame runs on amber Flux and it has not been cleaned in eight months, which nobody can explain."
            },
            new Def {
                ShardId="case03_melt", DisplayName="MELT",
                AncestralWord="melt", BajoDialecto="fundir / derretir",
                Category=RuneShardCategory.Verb, Rarity=RuneShardRarity.Common,
                GrammarTag="regular verb (melt / melted / melted); adjective 'molten'",
                Topic="foundry-tech", Faction="Steam Guild",
                Description="What the Order pays the Guild to do to broken golems. In the ledger every unit 'has been melted'; on the furnace floor there is not enough slag to prove it."
            },
            new Def {
                ShardId="case03_scrap", DisplayName="SCRAP",
                AncestralWord="scrap", BajoDialecto="chatarra",
                Category=RuneShardCategory.Noun, Rarity=RuneShardRarity.Common,
                GrammarTag="uncountable noun; also verb 'to scrap' (scrapped)",
                Topic="street", Faction="Substrate",
                Description="Street word for anything the city has finished with. In the Substrate, people still call G3MM4 'the scrap that talks'."
            },
            new Def {
                ShardId="case03_serial_number", DisplayName="SERIAL NUMBER",
                AncestralWord="serial number", BajoDialecto="número de serie",
                Category=RuneShardCategory.Noun, Rarity=RuneShardRarity.Rare,
                GrammarTag="compound noun; first word works as an adjective",
                Topic="foundry-tech", Faction="Steam Guild",
                Description="Etched on every chassis plate before the fire. Fourteen plates on the buyer's list never reached the slag, and one series code matches G3MM4's own production line."
            },
            new Def {
                ShardId="case03_shipment", DisplayName="SHIPMENT",
                AncestralWord="shipment", BajoDialecto="envío / cargamento",
                Category=RuneShardCategory.Noun, Rarity=RuneShardRarity.Common,
                GrammarTag="countable noun; from verb 'to ship'",
                Topic="corporate-legal", Faction="Steam Guild",
                Description="A cart of 'decorative scrap' that leaves through the slag gate every ninth night. The paperwork calls it art supplies."
            },
            new Def {
                ShardId="case03_must_have", DisplayName="MUST HAVE",
                AncestralWord="must have", BajoDialecto="debe haber / tiene que haber",
                Category=RuneShardCategory.Phrase, Rarity=RuneShardRarity.Rare,
                GrammarTag="modal of deduction: must/might/can't + have + past participle",
                Topic="street", Faction="Substrate",
                Description="Chalked on the scale housing by a frightened hand: 'Someone must have changed the weights.' The detective's tense: a confident guess about the past, backed by evidence."
            },
            new Def {
                ShardId="case03_slag_gate", DisplayName="SLAG GATE",
                AncestralWord="slag gate", BajoDialecto="compuerta de escoria",
                Category=RuneShardCategory.Noun, Rarity=RuneShardRarity.Common,
                GrammarTag="compound noun",
                Topic="foundry-tech", Faction="Steam Guild",
                Description="The service exit where waste leaves the foundry. No guard, no ledger, and fresh cart tracks that lead toward the Iron Dump."
            },
            new Def {
                ShardId="case03_shatter_manifest", DisplayName="SHATTER MANIFEST",
                AncestralWord="shatter manifest", BajoDialecto="manifiesto de quiebre",
                Category=RuneShardCategory.Protocol, Rarity=RuneShardRarity.Epic,
                GrammarTag="proper noun phrase; encrypted (red-thread shard)",
                Topic="corporate-tech", Faction="Shatter-Hand",
                Description="An encrypted buyer manifest sealed with a closed hand breaking a rune glyph. Only Marius can begin to read it. The first line he decodes is a reservation date for a chassis from the Iron Dump: three hours before he found G3MM4."
            },
        };
    }
}
