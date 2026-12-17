# G3MM4

Juego narrativo de detectives para móvil para aprender inglés. Eres G3MM4, una detective robot cuyo módulo
de idioma solo entiende español: interrogas a sospechosos en inglés, resuelves puzles de traducción y
reúnes fragmentos de vocabulario. Los interrogatorios los lleva un LLM, **Gemma**, que corre en el propio
teléfono (LiteRT-LM en Android) o con Ollama en el PC.

*A mobile detective game for learning English, with Gemma running on-device as the interrogation engine.
Docs are in Spanish; code and comments are in English.*

## Qué hay aquí

- **El juego** (Godot 4.8 .NET, C#), en `godot/`: `Core/` (lógica sin motor, con tests), `Game/` (nodos y
  recursos), `Scenes/` (escenas) y `Data/` (contenido en `.tres`). Es un port 1:1 del proyecto Unity, que
  se quitó del repositorio el 16-dic-2026 y queda solo en el historial de git; qué cambió y por qué está en
  `godot/PORTING-STATUS.md`.
- **Inferencia en el dispositivo:** `godot/Core/Inference/` y `godot/Game/Inference/`, detrás de una
  interfaz común (`IInferenceEngine`) con motores para Ollama, Android (plugin LiteRT-LM en
  `godot/android/plugins/`) y uno de prueba.
- **Animación de personajes pintados con Wan 2.2 Animate:** `Tools/WanAnimate/`, con la receta completa y
  las entradas para rehacer el caminar de G3MM4.
- **Documentación:** `documentacion/README.md` (sistemas) y `documentacion/G3mm4 world/` (lore y la novela).

## Empezar

1. [Godot 4.8 .NET](https://godotengine.org/download) (la versión con C#) y el SDK de .NET 10.
2. Para jugar los interrogatorios: [Ollama](https://ollama.com) y `ollama pull gemma4:e2b`.
3. Abrir el editor: `godot --path godot -e` (o importar `godot/project.godot` desde el gestor de proyectos).
4. Jugar: F5 en el editor, o `godot --path godot`. La escena principal es `Scenes/Lobby.tscn`.

Probar, desde la raíz del repositorio:

```
dotnet test godot/Tests                                                    # tests de la lógica, sin motor
dotnet build godot/G3MM4.csproj                                            # compilar el juego
godot --headless --path godot res://Tools/ValidateData.tscn                # revisar todos los .tres
godot --headless --path godot res://Scenes/Test/InferenceSmoke.tscn        # ¿responde Ollama?
godot --headless --path godot res://Scenes/Test/Case02FlowTest.tscn -- --quit-when-done   # un caso entero
```

Todo lo demás (pruebas de cada caso, capturas, Android) está en `CLAUDE.md`. Cómo contribuir:
`documentacion/CONTRIBUTING.md`.

## Hecho con IA

El arte, la música, la animación y buena parte del texto y del código se hicieron con IA generativa bajo
la dirección, selección y edición de su autora. Lo contamos porque es cierto y porque los métodos (en
`Tools/` y `documentacion/`) son parte de lo que este repositorio ofrece.

## Licencias

- **Código y herramientas:** MIT (`LICENSE`).
- **Arte, audio, datos del juego, lore y novela:** CC BY 4.0 (`LICENSE-CONTENT.md`). Cita «G3MM4 by
  Angelina Builes» con un enlace a este repositorio.
- **Fuentes** Cinzel y Rajdhani: SIL OFL 1.1 (`godot/Fonts/OFL-*.txt`).
- Los modelos (Gemma, Wan) no se incluyen y tienen sus propias licencias.
