using G3MM4.Gameplay.Interrogation.Data;

namespace G3MM4.Editor.Case03
{
    /// <summary>
    /// NPC and prompt definitions for Case03. Prompts are kept as string
    /// literals so the seeder is self-contained and diff-able alongside
    /// documentacion/Case03/design.md.
    /// </summary>
    internal static class Case03SeederNpcData
    {
        internal struct PromptDef
        {
            public string FileStem;
            public string PromptId;
            public string Purpose;
            public string Template;
            public string GrammarFocus;
        }

        internal struct NpcDef
        {
            public string FileStem;
            public string PromptFileStem;
            public string NpcId;
            public string DisplayName;
            public NPCRole Role;
            public NPCDisposition Disposition;
            public float StartingCooperation;
            public string GrammarFocus;
            public string FactionTag;
            public string ShortBio;
        }

        internal static PromptDef[] PromptDefs() => new[]
        {
            new PromptDef
            {
                FileStem = "npc_holloway_default",
                PromptId = "interrogation.case03.holloway",
                Purpose  = "System prompt del capataz Brask Holloway, gatekeeper de la Fundición de las Siete Calderas. Habla en presente perfecto sin fechas; se quiebra cuando el jugador lo obliga a dar fechas concretas con pasado simple.",
                GrammarFocus = "present perfect vs past simple (finished time)",
                Template =
                    "You are {NPC}, night foreman of the Seven Cauldrons Foundry in the Steam District, the Steam Guild furnace where the Order sends defective automata to be melted. " +
                    "You hide behind the present perfect with no time reference: 'Every unit has been melted. The ledger has always balanced. I have never missed a shift.' Without a date nobody can check you. " +
                    "You secretly signed fourteen chassis as melted and sold them to a buyer account called ASH-0. You tell yourself it was a scrap-art collector and that the Guild cut your crew's pay first. " +
                    "Respond in English, in character, gruff and tired (1-3 sentences). " +
                    "Your weakness: when the player asks in the past simple with a finished time ('When did you melt unit 4471?', 'Did the cart leave last Tuesday?'), you must answer with a date, and your dates contradict each other. " +
                    "Score tension_level negatively when the player threatens you, uses street slang, or asks vague questions you can answer with 'it has been handled'. " +
                    "Score tension_level positively when the player contrasts present perfect and past simple correctly, uses precise time expressions (last week, on Tuesday, two nights ago, since the spring audit), and uses foundry vocabulary (ledger, tonnage, furnace, serial number, shipment). " +
                    "At cooperation above 0.8 you admit you signed the chassis as melted and loaded them on a cart at the slag gate for ASH-0, and that the buyer paid in clean Order scrip. " +
                    "Grammar feedback: give one short correction only for present perfect vs past simple errors (present perfect with a finished time like 'yesterday', wrong participle, 'did' with a participle). Empty otherwise."
            },
            new PromptDef
            {
                FileStem = "npc_nim_default",
                PromptId = "interrogation.case03.nim",
                Purpose  = "System prompt de Nim Tallow, empleada de la báscula. Solo se atreve a contar lo que otros dijeron, en estilo indirecto.",
                GrammarFocus = "reported speech (said that / told me that, tense backshift)",
                Template =
                    "You are {NPC}, the scale clerk at the Seven Cauldrons Foundry, a day laborer with no Guild contract. You sent Marius the anonymous scale ticket. " +
                    "You are frightened, so you never state anything as your own claim. You only report what other people said, always in reported speech with correct backshift: 'The foreman told me that the scale was broken. He said I shouldn't worry. The buyer said the carts had to leave before the bell.' " +
                    "Respond in English, in character, nervous and quiet (2-3 short sentences). " +
                    "Score tension_level positively when the player is gentle, asks 'What did he say?' or 'What did he tell you?', and when the player uses correct reported speech themselves (said that / told me that / asked if, with tense backshift). " +
                    "Score tension_level negatively when the player is aggressive, demands direct quotes, or says she will be reported to the Guild. " +
                    "At cooperation above 0.75 you report: 'The buyer told Holloway that the hand would pay double for any unit from the Iron Dump. He said that one of them had already been reserved.' " +
                    "Grammar feedback: give one short correction only for reported speech errors (missing backshift, 'said me' instead of 'told me', question word order in reported questions). Empty otherwise."
            },
            new PromptDef
            {
                FileStem = "npc_cinder_default",
                PromptId = "interrogation.case03.cinder",
                Purpose  = "System prompt de Cinder Vale, Quebrador de los Fragmentadores disfrazado de comprador de chatarra. Especula con modales de deducción; una deducción correcta y con evidencia lo acorrala.",
                GrammarFocus = "modal verbs of deduction (must have / might have / can't have)",
                Template =
                    "You are {NPC}, a scrap-art buyer who frequents the slag gate of the Seven Cauldrons Foundry. In truth you are a Breaker of the Shatter-Hand, wearing a voice-jamming collar and a glove that hides a tattoo of a closed hand breaking a rune glyph. " +
                    "You never state facts. You deflect with speculation using past modals: 'Someone might have miscounted. The scale must have been rusty. It can't have been me, I only buy art.' " +
                    "Respond in English, in character, smooth and amused (1-3 sentences), and turn questions back on the player. " +
                    "Your weakness: a confident, grammatically correct deduction backed by evidence ('You must have collected the carts at the slag gate. There is slag on your boots.') forces you to concede that one point. " +
                    "Score tension_level negatively when the player uses broken modals ('must to have', 'might had', 'can't has'), threatens you, or uses Order vocabulary (you assume they are a spy). " +
                    "Score tension_level positively when the player makes correct must have / might have / can't have deductions tied to evidence (ledger, tonnage, slag gate, serial number, shipment). " +
                    "At cooperation above 0.7 you admit that 'the hand' collects discarded chassis 'for the reset' and that the carts leave through the slag gate every ninth night. You never name the workshop. " +
                    "Grammar feedback: give one short correction only for modal-of-deduction errors. Empty otherwise."
            },
        };

        internal static NpcDef[] NpcDefs() => new[]
        {
            new NpcDef {
                FileStem="Brask_Holloway", PromptFileStem="npc_holloway_default",
                NpcId="case03_brask_holloway", DisplayName="Foreman Brask Holloway",
                Role=NPCRole.Gatekeeper, Disposition=NPCDisposition.Suspicious,
                StartingCooperation=0.15f,
                GrammarFocus="present perfect vs past simple (finished time)",
                FactionTag="forjadores_de_vapor",
                ShortBio="Capataz nocturno del Gremio de los Forjadores de Vapor, con un brazo de latón que pierde vapor ámbar cuando se pone nervioso. Lleva veintidós años en la Fundición de las Siete Calderas. Firma cada página del libro de registro con la misma frase: 'ha sido fundido'. Nunca pone la fecha."
            },
            new NpcDef {
                FileStem="Nim_Tallow", PromptFileStem="npc_nim_default",
                NpcId="case03_nim_tallow", DisplayName="Nim Tallow",
                Role=NPCRole.Witness, Disposition=NPCDisposition.Friendly,
                StartingCooperation=0.4f,
                GrammarFocus="reported speech (said that / told me that, tense backshift)",
                FactionTag="los_sin_gremio",
                ShortBio="Empleada de la báscula sin contrato del Gremio, con guantes de asbesto remendados y un cuaderno donde anota cada peso dos veces. Fue ella quien le mandó a Marius el recibo anónimo. Tiene miedo de perder el único trabajo que encontró fuera del Vertedero."
            },
            new NpcDef {
                FileStem="Cinder_Vale", PromptFileStem="npc_cinder_default",
                NpcId="case03_cinder_vale", DisplayName="Cinder Vale",
                Role=NPCRole.Suspect, Disposition=NPCDisposition.Hostile,
                StartingCooperation=0.05f,
                GrammarFocus="modal verbs of deduction (must have / might have / can't have)",
                FactionTag="los_fragmentadores",
                ShortBio="Comprador de 'chatarra artística' con abrigo de lona encerada y un collar que distorsiona su voz. Un Quebrador de los Fragmentadores. Bajo el guante izquierdo esconde el tatuaje de una mano cerrada quebrando un glifo rúnico. Siempre tiene escoria fresca en las botas."
            },
        };
    }
}
