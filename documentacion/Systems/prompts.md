---
type: architecture
project: G3MM4
status: maintained
summary: Prompts como ScriptableObjects — templates editables desde el Inspector con placeholders `{PLACEHOLDER}`, renderer central, y migración progresiva de prompts hardcoded.
---

# Prompts

## Propósito

Extraer los templates que el LLM recibe (system prompts de NPCs, prompts de generación de puzzles de traducción, comentarios del detective, etc.) del código C# a **ScriptableObjects editables**. Cumple:

- **AGENTS §2.3** — contenido editable por diseñadores sin recompilar.
- **TDD §Hito 3** — prompts versionados como assets.
- **Iteración pedagógica** — cambiar tono, restricción gramatical, o few-shots del NPC sin ciclo compile/play.

## Contrato público

- **`PromptAsset`** ([Data/PromptAsset.cs](../../Assets/G3MM4/Gameplay/Prompts/Data/PromptAsset.cs)) — ScriptableObject con `[CreateAssetMenu("G3MM4/Prompt Asset")]`.
  Campos serializados:
  ```csharp
  string PromptId;         // "interrogation.kaito", "translation.free_gen"
  string Purpose;          // Descripción para diseñador (no leído por runtime)
  string Template;         // Cuerpo con placeholders {NAME}
  string DtoName;          // DTO estructurado esperado, informativo
  string Difficulty, Theme, GrammarFocus;  // Referencia para diseñador
  string[] FewShots;       // Ejemplos prepend al template
  string BuildRaw();       // FewShots concatenados + Template
  ```

- **`PromptTemplateRenderer`** (static, [Runtime/PromptTemplateRenderer.cs](../../Assets/G3MM4/Gameplay/Prompts/Runtime/PromptTemplateRenderer.cs)):
  ```csharp
  string Render(string template, IReadOnlyDictionary<string,string> substitutions);
  string Render(PromptAsset asset, IReadOnlyDictionary<string,string> substitutions);
  ```
  Placeholders no resueltos se dejan en el output (útil para debug), extras se ignoran silenciosamente.

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| `PromptAsset` ScriptableObject | ✅ | Con CreateAssetMenu, metadata + few-shots + template. |
| `PromptTemplateRenderer` | ✅ | Substitución `{NAME}` → valor, tolerante a placeholders faltantes. |
| `NPCProfile.SystemPromptAsset` (referencia opcional) | ✅ | Si asignado, su `BuildRaw()` sobrescribe el legacy `_systemPrompt` string. Los NPCs existentes siguen funcionando; los nuevos deberían usar el asset. |
| Assets `.asset` reales para NPCs (Kaito, Aegis-7, Eidolon-404) | 🟡 | Aegis-7 y Eidolon-404 tienen `_systemPromptAsset` wired vía menú `Gemma/Data/Wire PromptAssets to Case01 NPCs`. Marius NPCProfile.asset existe pero sin PromptAsset (no es NPC interrogable). Kaito NPCProfile no existe como asset — solo como default inline. |
| Migración de `TranslationPromptBuilder` a `PromptAsset` | ✅ | Constantes `DefaultFreeGenerationTemplate` y `DefaultFromSourceTemplate` con placeholders. `BuildFreeGeneration` y `BuildFromSource` aceptan `PromptAsset optionalOverride`. `TranslationGameUI` expone dos slots en el Inspector (`_freeGenerationPromptOverride`, `_fromSourcePromptOverride`). |
| Migración del prompt de Marius (`CaseInterestTextBuilder`) | ✅ | Template como constante `DefaultDetectiveTemplate` con placeholders. Override opcional por objeto vía `CaseInterestObject2D._detectivePromptOverride`. |
| Migración de las directivas del arco Eidolon (`EidolonNarrativeDirectives`) | 🔴 | Difícil — el switch por `QuestionTopic` requiere una tabla, no un solo template. Diferir. |

## Patrón de migración

Para cualquier prompt hardcoded se sigue:

1. Crear el asset `.asset` correspondiente en `Assets/Gemma/Data/Prompts/<Sistema>/<id>.asset`.
2. Copiar el string del código al campo `Template` del asset, marcando placeholders con `{NAME}`.
3. Añadir referencia `PromptAsset` al componente o profile que lo usaba.
4. Reemplazar el string hardcoded por `PromptTemplateRenderer.Render(asset, substitutions)`.
5. Mantener el string legacy como fallback si el asset es null (para no romper NPCs existentes).

Ejemplo actual: `NPCProfile.SystemPrompt` — devuelve `_systemPromptAsset.BuildRaw()` si hay asset, sino el `_systemPrompt` string.

## Convención de ubicación de assets

```
Assets/Gemma/Data/Prompts/
  Interrogation/
    npc_default.asset          — prompt genérico para NPCs sin arco especial
    kaito.asset                — Kaito, informante bar
    aegis_7.asset              — guardia Aegis-7
    eidolon_404.asset          — companion AI de Room 404
  Translation/
    free_generation.asset      — genera puzzle desde cero
    from_source_text.asset     — traduce un texto interceptado
  Cases/
    marius_detective.asset     — comentario del detective sobre escaneos
    briefing_case01.asset      — briefing inicial del Caso 01 (futuro)
```

## Decisiones vivas

- **2026-07-13** — `NPCProfile.SystemPrompt` como property con fallback en vez de campo directo. Razón: NPCs existentes ya tienen el string escrito en el asset — no romper. Nuevos NPCs asignan `_systemPromptAsset` y dejan `_systemPrompt` vacío.
- **2026-07-13** — Placeholders con `{NAME}` (llaves) en vez de `$NAME` o `%NAME%`. Razón: llaves son visibles y no se confunden con sintaxis de C# ni de Bash. Ya lo usa el interrogatorio con `{NPC}`.
- **2026-07-13** — `PromptAsset.FewShots` como `string[]` (uno por elemento) en vez de un único bloque. Razón: en el Inspector cada bloque tiene su TextArea separado, más editable.

## Referencias

- Código: [`Assets/G3MM4/Gameplay/Prompts/`](../../Assets/G3MM4/Gameplay/Prompts/)
- Consumidores actuales: [[interrogation]] vía `NPCProfile.SystemPrompt`
- Consumidores futuros: [[translation]], [[detective-inspection]], [[cases]]
- Roadmap: [[TDD]] §Hito 3 (Prompts versionados)
- Reglas: [[AGENTS-unity-base]] §2.3 (contenido por ScriptableObjects)
