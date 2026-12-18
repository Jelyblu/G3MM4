# G3MM4

*G3MM4 is a mobile narrative detective game for learning English, built in Godot 4.8 .NET (C#). You play a robot
detective whose language module only understands Spanish: you interrogate suspects in English against an LLM
(Gemma, running on the phone with LiteRT-LM, or through Ollama on desktop), solve translation puzzles and collect
vocabulary "rune shards". Docs are in Spanish; code, identifiers and comments are in English. Code is MIT,
content is CC BY 4.0.*

Juego narrativo de detectives para móvil para aprender inglés. Eres G3MM4, una detective robot cuyo módulo de
idioma solo entiende español, en una ciudad rune-cyberpunk donde todo se dice en inglés.

- **Interrogatorios con un LLM.** Hablas en inglés con los sospechosos; Gemma les da voz, mide su cooperación
  y comenta tu gramática. Tres dificultades: elegir entre frases, armarlas con un banco de palabras o escribir
  libre.
- **Puzles de traducción.** El decodificador (botón HACKEAR, o «Traducir» sobre cualquier texto del mundo)
  convierte una frase en fichas que hay que ordenar antes de que el rastreo te alcance.
- **Fragmentos rúnicos (*rune shards*).** Los objetos útiles que escaneas te dan una palabra o frase en inglés.
  Se equipan como módulos en el Lobby y dan ventajas en los interrogatorios.
- **Decisión final** en cada caso (y una reconstrucción de la escena con fichas en el segundo), con Marius, tu
  mentor, al otro lado del comunicador.

## Estado

En desarrollo. Hay tres casos jugables de principio a fin desde el Lobby (el primero con su Habitación 404). El
juego corre en el PC con Ollama; en Android exporta, descarga el modelo y arranca, y la inferencia en el teléfono
está en pruebas.

## Tecnología

- **Godot 4.8 .NET (C#).** La lógica que no necesita el motor está en `godot/Core/` y tiene tests NUnit.
- **Gemma.** Toda la inferencia pasa por una interfaz (`IInferenceEngine`) con un motor por plataforma:
  - PC y editor: [Ollama](https://ollama.com) con `gemma4:e2b`.
  - Android: [LiteRT-LM](https://github.com/google-ai-edge/LiteRT-LM) con Gemma 4 E2B, en un plugin de Godot
    (`godot/android/plugins/`). La app descarga el modelo (unos 2,5 GB) al primer arranque, con reanudación y
    comprobación SHA-256; nunca va dentro del APK.

## Requisitos

- [Godot 4.8 .NET](https://godotengine.org/download) (la versión con C#), accesible como `godot` en el `PATH`.
- [SDK de .NET 10](https://dotnet.microsoft.com/download).
- [Ollama](https://ollama.com) con el modelo: `ollama pull gemma4:e2b`. Sin él el juego arranca, pero los
  interrogatorios y comentarios no responden.
- Para Android: JDK 17, Gradle 8.11, el Android SDK y las plantillas de exportación de Godot 4.8 .NET
  (detalle en [`documentacion/Systems/android-device-test.md`](documentacion/Systems/android-device-test.md)).

## Jugar

```
godot --path godot -e     # abrir el editor (o importar godot/project.godot desde el gestor de proyectos)
godot --path godot        # jugar; la escena principal es Scenes/Lobby.tscn
```

## Compilar y probar

Desde la raíz del repositorio:

```
dotnet build godot/G3MM4.csproj                                        # compilar el juego (0 errores, 0 warnings nuevos)
dotnet test godot/Tests                                                # tests de la lógica, sin motor
godot --headless --path godot --import                                 # tras añadir o mover recursos
godot --headless --path godot res://Tools/ValidateData.tscn            # revisar todos los .tres de Data/
godot --headless --path godot --quit-after 30 res://Scenes/Lobby.tscn  # prueba de humo de una escena
godot --headless --path godot res://Scenes/Test/InferenceSmoke.tscn    # ¿responde Ollama?
godot --headless --path godot res://Scenes/Test/LobbyRoundTripTest.tscn -- --quit-when-done
godot --headless --path godot res://Scenes/Test/Case02FlowTest.tscn -- --quit-when-done   # un caso entero, con Ollama
```

Las pruebas headless salen con código 0 si todo va bien. Las de flujo usan ranuras de guardado propias (90 en
adelante), nunca la del jugador. La lista completa de pruebas, qué líneas de error son esperadas y cómo sacar
capturas está en `CLAUDE.md` («Build and test»).

## APK de Android

```
# 1. Plugin LiteRT-LM (una vez, o cuando cambie su Kotlin)
JAVA_HOME=<JDK 17> ANDROID_HOME=<Android SDK> gradle -p godot/android/plugins :litertlm:copyAarsToAddon

# 2. APK de depuración (la primera vez instala la plantilla de build de Android)
godot --headless --path godot --install-android-build-template --export-debug "Android" <salida.apk>
```

Las rutas del SDK, el JDK y la keystore de depuración van en la configuración del editor de Godot. En el editor,
**Proyecto > Herramientas > G3MM4: Check Android Setup** dice qué falta. Pasos completos, qué se ha probado en un
teléfono y cómo leer el registro del modelo: [`documentacion/Systems/android-device-test.md`](documentacion/Systems/android-device-test.md).

## Estructura

```
godot/                 el proyecto Godot
  Core/<Sistema>/      lógica en C# sin motor (interfaces, DTOs, reglas), con tests en Tests/
  Game/<Sistema>/      nodos, UI y recursos de Godot
  Scenes/              Lobby.tscn (principal), Cases/, UI/, System/ (autoloads y motores), Test/
  Data/                contenido en .tres: casos, NPCs, fragmentos, prompts
  Art/ Audio/ Fonts/   recursos
  android/plugins/     plugin Android de LiteRT-LM (y MediaPipe, opcional)
  addons/              plugin de editor y de exportación para Android
  Tools/               validación de datos, capturas, mapa de eventos
Tools/                 herramientas de arte: animación de personajes pintados con Wan 2.2 Animate
documentacion/         diseño, arquitectura, sistemas y el mundo
```

## Documentación

Empieza por [`documentacion/README.md`](documentacion/README.md): diseño de juego (GDD), arquitectura (TDD) y una
ficha por sistema. El lore del mundo y una novela que lo acompaña están en `documentacion/G3mm4 world/`, una
bóveda de Obsidian.

## Contribuir

[`documentacion/CONTRIBUTING.md`](documentacion/CONTRIBUTING.md) explica cómo añadir un NPC, un fragmento, un
objeto de interés, un caso, un prompt, un script o un test, las convenciones del motor y la lista de comprobación
antes de abrir un PR. Las reglas de arquitectura están en
[`documentacion/AGENTS-godot-base.md`](documentacion/AGENTS-godot-base.md): contenido como datos (`.tres`), UI con
escenas reales, scripts de unas 200 líneas como máximo, y documentación actualizada en el mismo cambio. Los
commits van en inglés y en estilo convencional (`feat(lobby): …`, `fix(cases): …`).

## Hecho con IA

El arte, la música, la animación y buena parte del texto y del código se hicieron con IA generativa bajo
la dirección, selección y edición de su autora. Lo contamos porque es cierto y porque los métodos (en
`Tools/` y `documentacion/`) son parte de lo que este repositorio ofrece.

## Licencias

- **Código y herramientas:** MIT ([`LICENSE`](LICENSE)).
- **Arte, audio, datos del juego, lore y novela:** CC BY 4.0 ([`LICENSE-CONTENT.md`](LICENSE-CONTENT.md)).
  Cita «G3MM4 by Angelina Builes» con un enlace a este repositorio.
- **Fuentes** Cinzel y Rajdhani: SIL OFL 1.1 (`godot/Fonts/OFL-*.txt`).
- **Flite** (la voz de los personajes, compilada en `libg3mm4_flite` por `godot/Tools/Flite/build_flite.sh`):
  licencia tipo BSD de Carnegie Mellon University ([`godot/Tools/Flite/COPYING-flite.txt`](godot/Tools/Flite/COPYING-flite.txt)).
- Los modelos (Gemma, Wan) no se incluyen y tienen sus propias licencias.
