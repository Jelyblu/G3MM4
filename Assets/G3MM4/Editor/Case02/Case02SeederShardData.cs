using G3MM4.Gameplay.Shards.Data;

namespace G3MM4.Editor.Case02
{
    /// <summary>
    /// The 14 RuneShard definitions Case02 introduces to the player.
    /// Copied verbatim from documentacion/Case02/design.raw.json so any
    /// future creative iteration re-imports cleanly through
    /// <see cref="Case02Seeder"/>.
    /// </summary>
    internal static class Case02SeederShardData
    {
        internal struct Def
        {
            public string ShardId;
            public string DisplayName;
            public string AncestralWord;
            public string BajoDialecto;
            public RuneShardCategory Category;
            public string GrammarTag;
            public string Topic;
            public string Faction;
            public string Description;
        }

        internal static Def[] All() => new[]
        {
            new Def {
                ShardId="case02_scalpel", DisplayName="SCALPEL",
                AncestralWord="scalpel", BajoDialecto="bisturí",
                Category=RuneShardCategory.Noun, GrammarTag="countable noun (scalpel / scalpels)",
                Topic="medical-tech", Faction="Ward Staff",
                Description="The old-tongue name for the ripperdoc's blade. Meridian's monomolecular scalpels don't leave scars, which is exactly why the bodies come out of the ward looking clean."
            },
            new Def {
                ShardId="case02_consent", DisplayName="CONSENT",
                AncestralWord="consent", BajoDialecto="consentimiento",
                Category=RuneShardCategory.Noun, GrammarTag="uncountable noun; also verb 'to consent to'",
                Topic="corporate-legal", Faction="Meridian Health Corp",
                Description="The single word that turns a violation into a service. Meridian's intake tablet has twenty-three checkboxes; every tapped one counts as 'informed consent' in corp court."
            },
            new Def {
                ShardId="case02_waiver", DisplayName="WAIVER",
                AncestralWord="waiver", BajoDialecto="renuncia",
                Category=RuneShardCategory.Noun, GrammarTag="countable noun (waiver / waivers); from verb 'to waive'",
                Topic="corporate-legal", Faction="Meridian Health Corp",
                Description="A document by which a patient surrenders the right to sue. Dockworkers sign it in the queue with one hand on the pen and the other clutching their pay chit."
            },
            new Def {
                ShardId="case02_undergo", DisplayName="UNDERGO",
                AncestralWord="undergo", BajoDialecto="someterse a",
                Category=RuneShardCategory.Verb, GrammarTag="irregular verb (undergo / underwent / undergone)",
                Topic="medical-tech", Faction="Meridian Health Corp",
                Description="Dr. Voss favors this old verb because it makes the patient the passive one: 'You will undergo the procedure', never 'we will cut you'. Learn the past forms — Voss uses 'underwent' to bury inconvenient histories."
            },
            new Def {
                ShardId="case02_hereby", DisplayName="HEREBY",
                AncestralWord="hereby", BajoDialecto="por la presente",
                Category=RuneShardCategory.Adverb, GrammarTag="formal adverb; sentence-initial or post-subject in legal register",
                Topic="corporate-legal", Faction="Meridian Health Corp",
                Description="Ancient scribe-word still stamped on every Meridian waiver: 'I hereby release Meridian from all liability…' Say it aloud in the wrong tone and any corp-lawyer will hear a signature."
            },
            new Def {
                ShardId="case02_be_advised", DisplayName="BE ADVISED",
                AncestralWord="be advised", BajoDialecto="tenga en cuenta",
                Category=RuneShardCategory.Phrase, GrammarTag="passive imperative; formal warning register",
                Topic="corporate-legal", Faction="Meridian Health Corp",
                Description="The opening incantation of every corporate bulletin: cold, subject-less, unarguable. Nurse Cora borrows it too, flipped into warning — 'Be advised: Voss checks the memory-vault at oh-three-hundred.'"
            },
            new Def {
                ShardId="case02_whereas", DisplayName="WHEREAS",
                AncestralWord="whereas", BajoDialecto="considerando que",
                Category=RuneShardCategory.Phrase, GrammarTag="subordinating conjunction; formal legal register",
                Topic="corporate-legal", Faction="Meridian Health Corp",
                Description="The connector that opens every clause of a Meridian contract: 'Whereas the patient acknowledges the risk…' Six 'whereas' clauses on the intake form, each one prying loose something a dockworker doesn't know he owns."
            },
            new Def {
                ShardId="case02_numb", DisplayName="NUMB",
                AncestralWord="numb", BajoDialecto="entumecido",
                Category=RuneShardCategory.Adjective, GrammarTag="adjective; also regular verb 'to numb'",
                Topic="medical-tech", Faction="Ward Staff",
                Description="What patients feel after the induction cocktail: body still there but faraway, as if listening to your own heart through thick glass. Rook uses the word for everything now — his hands, his memories, the years."
            },
            new Def {
                ShardId="case02_vitals", DisplayName="VITALS",
                AncestralWord="vitals", BajoDialecto="signos vitales",
                Category=RuneShardCategory.Quantity, GrammarTag="plural-only noun (always 'vitals', no singular in this sense)",
                Topic="medical-tech", Faction="Ward Staff",
                Description="Heart-rate, pressure, neural coherence — the numbers Cora chants over the monitor. When Voss says 'vitals are stable', he means the extraction can begin; when Cora says it, she means you still have time to run."
            },
            new Def {
                ShardId="case02_side_effect", DisplayName="SIDE EFFECT",
                AncestralWord="side effect", BajoDialecto="efecto secundario",
                Category=RuneShardCategory.Noun, GrammarTag="countable compound noun (side effect / side effects)",
                Topic="medical-tech", Faction="Ward Staff",
                Description="What the intake form calls memory loss, tremors, and phantom grief. Voss lists them fast in a monotone; Cora will list them slowly if you already know the phrase and press."
            },
            new Def {
                ShardId="case02_blackout", DisplayName="BLACKOUT",
                AncestralWord="blackout", BajoDialecto="apagón de memoria",
                Category=RuneShardCategory.Noun, GrammarTag="countable noun (blackout / blackouts); also verb 'to black out'",
                Topic="street", Faction="Port District",
                Description="What the dockworkers call the gap after a Meridian visit — hours, sometimes days, that never come back. In old-street slang it also meant a power cut; now it means both, and neither is an accident."
            },
            new Def {
                ShardId="case02_biometric_lock", DisplayName="BIOMETRIC LOCK",
                AncestralWord="biometric lock", BajoDialecto="cerradura biométrica",
                Category=RuneShardCategory.Noun, GrammarTag="compound noun (adjective + noun)",
                Topic="corporate-tech", Faction="Meridian Health Corp",
                Description="A door that opens only for the right heartbeat, iris, or neural signature. The vault holding the memory-racks has three of them stacked, and Cora's stolen palm-print will only carry you past the first."
            },
            new Def {
                ShardId="case02_cold_storage", DisplayName="COLD STORAGE",
                AncestralWord="cold storage", BajoDialecto="almacenamiento en frío",
                Category=RuneShardCategory.Phrase, GrammarTag="noun phrase (adjective + noun); also verbal use 'to put in cold storage'",
                Topic="corporate-tech", Faction="Meridian Health Corp",
                Description="Meridian's clinical euphemism for the cryo-racks where extracted memories sit before being sold. When Voss says a patient's file is 'in cold storage', he means the mind is on ice — and the shelf-life has a price tag."
            },
            new Def {
                ShardId="case02_protocol_delta", DisplayName="PROTOCOL DELTA",
                AncestralWord="protocol delta", BajoDialecto="Protocolo Delta",
                Category=RuneShardCategory.Protocol, GrammarTag="proper noun phrase (noun + Greek-letter designator)",
                Topic="corporate-tech", Faction="Meridian Health Corp",
                Description="The internal code for full-cognitive extraction — a procedure Meridian officially denies. Only senior ripperdocs are cleared to say the name; whisper it to the wrong nurse and the ward's spider-turret pings an alert to Voss's earpiece."
            },
        };
    }
}
