---
type: architecture
project: G3MM4
status: maintained
summary: Prompts como recursos `.tres` (`PromptAsset`) — templates editables desde el Inspector con placeholders `{PLACEHOLDER}`, renderer central, y migración progresiva de prompts hardcoded.
---

# Prompts

## Propósito

Extraer los templates que el LLM recibe (system prompts de NPCs, prompts de generación de puzzles de traducción, comentarios del detective, etc.) del código C# a **recursos `PromptAsset` editables** (`.tres`). Cumple:

- **AGENTS §2.3** — contenido editable por diseñadores sin recompilar.
- **TDD §Hito 3** — prompts versionados como assets.
- **Iteración pedagógica** — cambiar tono, restricción gramatical, o few-shots del NPC sin ciclo compile/play.

## Contrato público

- **`PromptAsset`** ([`godot/Game/Prompts/Data/PromptAsset.cs`](../../godot/Game/Prompts/Data/PromptAsset.cs)) — Resource `[GlobalClass]` (se crea con *Create New > Resource… > PromptAsset*). Core lo lee por la interfaz `IPromptAsset`.
  Propiedades exportadas:
  ```csharp
  string PromptId;         // "interrogation.kaito", "translation.free_gen"
  string Purpose;          // Descripción para diseñador (no leído por runtime)
  string Template;         // Cuerpo con placeholders {NAME}
  string DtoName;          // DTO estructurado esperado, informativo
  string Difficulty, Theme, GrammarFocus;  // Referencia para diseñador
  string[] FewShots;       // Ejemplos prepend al template
  string BuildRaw();       // FewShots concatenados + Template, siempre con '\n' (Core: PromptRawBuilder)
  ```

- **`PromptTemplateRenderer`** (static, Core, [`godot/Core/Prompts/PromptTemplateRenderer.cs`](../../godot/Core/Prompts/PromptTemplateRenderer.cs)):
  ```csharp
  string Render(string template, IReadOnlyDictionary<string,string> substitutions);
  string Render(IPromptAsset asset, IReadOnlyDictionary<string,string> substitutions);   // asset null → ""
  ```
  Placeholders no resueltos se dejan en el output (útil para debug), extras se ignoran silenciosamente.

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `PromptAsset` Resource | ✅ | `[GlobalClass]`, metadata + few-shots + template. |
| `PromptTemplateRenderer` | ✅ | Substitución `{NAME}` → valor, tolerante a placeholders faltantes. Tests en `godot/Tests/Prompts/`. |
| `NPCProfile.SystemPromptAsset` (referencia opcional) | ✅ | Si asignado, su `BuildRaw()` sobrescribe el legacy `LegacySystemPrompt`. Los NPCs existentes siguen funcionando; los nuevos deberían usar el asset. |
| `.tres` reales para NPCs | ✅ | Aegis-7, Eidolon-404 y los NPCs de Case02 (Kade, Ori-8, Solace) y Case03 (Cinder, Holloway, Nim) tienen su `SystemPromptAsset`. `Marius.tres` existe sin prompt (no es interrogable). `npc_kaito_default.tres` existe, pero Kaito no tiene `NPCProfile`. |
| Migración de `TranslationPromptBuilder` a `PromptAsset` | ✅ | Constantes `DefaultFreeGenerationTemplate` y `DefaultFromSourceTemplate` con placeholders. `BuildFreeGeneration` y `BuildFromSource` aceptan `PromptAsset optionalOverride`. `TranslationGameUI` expone dos slots en el Inspector (`FreeGenerationPromptOverride`, `FromSourcePromptOverride`). |
| Migración del prompt de Marius (`CaseInterestTextBuilder`) | ✅ | Template como constante `DefaultDetectiveTemplate` con placeholders. Override opcional por objeto vía `CaseInterestObject2D.DetectivePromptOverride`. |
| Migración de las directivas del arco Eidolon (`EidolonNarrativeDirectives`) | 🔴 | Difícil — el switch por `QuestionTopic` requiere una tabla, no un solo template. Diferir. |

## Patrón de migración

Para cualquier prompt hardcoded se sigue:

1. Crear el recurso `.tres` correspondiente en `godot/Data/Prompts/<Sistema>/<id>.tres`.
2. Copiar el string del código al campo `Template` del asset, marcando placeholders con `{NAME}`.
3. Añadir un `[Export] public PromptAsset …Override { get; set; }` al nodo o recurso que lo usaba; el builder de Core recibe `IPromptAsset`.
4. Reemplazar el string hardcoded por `PromptTemplateRenderer.Render(asset, substitutions)`.
5. Mantener el string legacy como fallback si el asset es null (para no romper NPCs existentes).

Ejemplo actual: `NPCProfile.SystemPrompt` — devuelve `SystemPromptAsset.BuildRaw()` si hay asset, si no `LegacySystemPrompt` (lógica en Core, `NpcSystemPrompt`).

## Convención de ubicación de assets

```
godot/Data/Prompts/
  Interrogation/
    npc_aegis_default.tres     — guardia Aegis-7
    npc_eidolon_default.tres   — companion AI de Room 404
    npc_kaito_default.tres     — Kaito, informante bar (sin NPCProfile)
    Case02/npc_{kade,ori8,solace}_default.tres
    Case03/npc_{cinder,holloway,nim}_default.tres
  Cases/
    marius_detective_default.tres — comentario del detective sobre escaneos
```

Los prompts de traducción siguen como constantes en `TranslationPromptBuilder` (con override opcional); un `Translation/` aparecerá cuando se cree el primer override.

## Decisiones vivas

- **2026-07-13** — `NPCProfile.SystemPrompt` como property con fallback en vez de campo directo. Razón: NPCs existentes ya tienen el string escrito en el asset — no romper. Nuevos NPCs asignan `SystemPromptAsset` y dejan `LegacySystemPrompt` vacío.
- **2026-07-13** — Placeholders con `{NAME}` (llaves) en vez de `$NAME` o `%NAME%`. Razón: llaves son visibles y no se confunden con sintaxis de C# ni de Bash. Ya lo usa el interrogatorio con `{NPC}`.
- **2026-07-13** — `PromptAsset.FewShots` como `string[]` (uno por elemento) en vez de un único bloque. Razón: en el Inspector cada bloque tiene su TextArea separado, más editable.

## Historia del port (diferencias con Unity)

- ScriptableObject → Resource `[GlobalClass]`; los consumidores de Core reciben `IPromptAsset`, así que se prueban con `FakePromptAsset`.
- `BuildRaw` usa `\n` en todas las plataformas (Unity usaba el salto de línea del sistema, que en Linux y Android ya era `\n`).
- `Render(IPromptAsset null, …)` devuelve cadena vacía.
- El texto de todos los prompts se copió byte a byte; el menú `Gemma/Data/Wire PromptAssets to Case01 NPCs` no existe porque las referencias ya están en los `.tres`.

## Referencias

- Código: [`godot/Game/Prompts/`](../../godot/Game/Prompts/), [`godot/Core/Prompts/`](../../godot/Core/Prompts/)
- Unity (solo en el historial de git, hasta `b339a14`): `Assets/G3MM4/Gameplay/Prompts/`
- Consumidores actuales: [[interrogation]] vía `NPCProfile.SystemPrompt`
- También: [[translation]], [[detective-inspection]], [[cases]]
- Roadmap: [[TDD]] §Hito 3 (Prompts versionados)
- Reglas: [[AGENTS-godot-base]] §2.3 (contenido como `.tres`)
