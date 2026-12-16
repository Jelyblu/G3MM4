---
type: architecture
project: G3MM4
status: proposal | maintained | deprecated
summary: (una línea que resuma de qué trata este documento — se muestra en índices)
---

# <Nombre del sistema>

## Propósito

(2-3 frases. Qué hace este sistema y qué problema resuelve. Sin implementación, sin código.)

## Contrato público

(Interfaces, DTOs y clases visibles desde fuera del sistema. Con qué habla el resto del juego. Enlazar archivos con `godot/Core/<Sistema>/Foo.cs` o `godot/Game/<Sistema>/Foo.cs`.)

## Arquitectura interna

(Componentes internos y cómo se relacionan. Diagrama ASCII si ayuda. Máximo 200 palabras.)

## Dependencias

- Dependencias hacia arriba (quién lo usa): `[[otro-sistema]]`.
- Dependencias hacia abajo (qué usa): `[[otro-sistema]]`.
- Terceros: addons de Godot, paquetes NuGet, plugins Android, servicios externos (Ollama, LiteRT-LM, etc.).

## Estado de implementación

| Componente | Estado | Notas |
|---|---|---|
| Foo | ✅ | |
| Bar | ⏳ | (por qué está bloqueado / cuándo se retomará) |
| Baz | 🔴 | (bug conocido / deuda técnica identificada) |

## Decisiones vivas

- **YYYY-MM-DD** — Título de la decisión. Contexto en una línea. Enlaces si hay.
- **YYYY-MM-DD** — …

## Post-mortems

> [!bug] Título del bug
> Causa raíz.
> Fix aplicado.
> Qué se pudo/no pudo verificar.

## Referencias

- Código: `godot/Core/<Sistema>/`, `godot/Game/<Sistema>/`; tests en `godot/Tests/<Sistema>/`
- Diseño (GDD): [[GDD]]#sección
- Lore relacionado: [[G3mm4 world/…]]
