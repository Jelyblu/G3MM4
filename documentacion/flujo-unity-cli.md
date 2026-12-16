---
type: guide
project: G3MM4
status: maintained
summary: Cómo trabajar con el proyecto desde la terminal y con agentes usando la Unity CLI oficial (`unity`) y su servidor MCP, en vez del plugin de terceros que había antes.
---

# Flujo de trabajo con la Unity CLI y el MCP oficiales

> **Solo para el proyecto Unity de la rama `main`.** El juego en la rama `godot` se compila y se prueba con `dotnet` y `godot` desde la terminal: ver `CLAUDE.md` en la raíz.

Desde el 11-dic-2026 el proyecto usa las herramientas **oficiales** de Unity para manejar el
Editor desde fuera. Sustituyen al plugin `com.ivanmurzak.unity.mcp` (servidor
`ai-game-developer`), que se quitó entero.

## Las piezas

| Pieza | Qué es | Dónde vive |
|---|---|---|
| **Unity CLI** (`unity`) | Programa de Unity para la terminal: instala editores, abre y actualiza proyectos, corre tests y builds, y controla el Editor abierto | En el `PATH`. Se actualiza con `unity upgrade` |
| **`com.unity.pipeline`** | Paquete del proyecto que hace de puente: sin él, la CLI no puede hablar con el Editor abierto | `Packages/manifest.json` |
| **MCP oficial** (`unity mcp`) | El mismo puente, pero expuesto como servidor MCP para agentes | `.mcp.json` en la raíz del repo |
| **Plugin de Unity para Claude Code** | Skills oficiales (UI, 2D, URP, paquetes, CLI…) | Nivel de usuario. La skill `unity-pipeline` está además en `.claude/skills/` |

**La regla de Unity, y la nuestra:** un agente que tiene terminal (Claude Code, Codex, OpenCode)
usa **la CLI** (`unity command …`), no el MCP. La CLI llega a más cosas y gasta menos contexto. El
MCP queda para clientes sin terminal, como Claude Desktop.

## Requisitos de esta máquina

- Editor **6000.7.0f1** (Unity 6.7 LTS) con Android, SDK/NDK, OpenJDK y Linux IL2CPP.
  Se instaló con `unity install 6000.7.0f1 -m android linux-il2cpp --cm --accept-eula -y`.
- Ollama con `gemma4:e2b` para que los NPCs y Marius respondan en el Editor.

## El día a día

Todo lo que habla con el Editor necesita que esté **abierto y en estado `ready`**.

```bash
unity open .                                   # abre el proyecto con la versión correcta
unity status --until-ready --project-path "$PWD"   # espera a que termine de importar
```

Si `unity status` dice **Safe Mode**, hay errores de compilación y el puente no carga. Lee los
errores (`unity status --format json` → `safeMode.compileErrors`), arréglalos y se va solo.

Si se queda en un diálogo (por ejemplo, términos de una versión nueva), `unity status` lo dice en
`blockedBy`. Esos los tiene que aceptar una persona en la ventana de Unity.

### Compilar y ver errores

```bash
unity command script recompile                 # lanza la compilación y vuelve enseguida
unity command script recompile_status          # repítelo mientras diga status: compiling
                                               # al acabar: status: completed, failed: false, errors: []
unity command console status                   # groundTruth.compilationFailed debe ser false
unity command console get --level error        # lee los errores
```

### Tests (con el Editor abierto)

```bash
unity command test run --mode editor                          # todos los EditMode (216 a 11-dic-2026)
unity command test run --mode editor --filter LobbyStateTests # una clase o un test
```

Falla si hay una escena con cambios sin guardar. `--save` la guarda antes, pero úsalo solo si
sabes de quién son esos cambios.

### Tests y builds con el Editor cerrado (CI o sin pantalla)

```bash
unity test . --mode EditMode --output Logs/editmode.xml   # exit 8 = hay tests fallando
unity build . --target Android --output-path Builds/g3mm4.apk
```

`unity test` se niega si el proyecto está abierto en un Editor: no cierres el Editor de otra
persona para hacerle sitio.

### Ejecutar los menús del proyecto

Los seeders y los constructores de escenas son menús de `G3MM4/…` y `Gemma/…`. La CLI los ejecuta
directamente (el plugin anterior no podía, y por eso existían los *marker files*):

```bash
unity command editor invoke_menu                                    # lista todos los menús
unity command editor invoke_menu --path "G3MM4/Data/Seed Shard Loadout"
unity command editor invoke_menu --path "G3MM4/Scenes/Build Lobby Scene (safe)"
```

Los que dicen **destructive** rehacen la escena desde cero: pide confirmación antes de usarlos.

### Jugar y mirar

```bash
unity command editor.playmode start
unity command capture game_view --output-path Screenshots/check.png
unity command console get --level warn
unity command editor.playmode stop
```

Que el Editor esté en Play Mode no prueba que el juego avance: sin foco puede quedarse congelado
en el primer frame. Compara dos capturas o lee logs nuevos antes de dar algo por bueno.

### C# suelto en el Editor

```bash
unity command script eval "return UnityEngine.Application.unityVersion;"
```

Sirve para inspeccionar y para cambios puntuales. Para cambiar escenas o assets, usa el Editor
(los comandos `scene`, `gameobject`, `asset`…) y **nunca edites a mano el YAML de `.unity`,
`.prefab` o `.asset` mientras haya un Editor abierto**.

### Buscar un comando

```bash
unity commands --grep capture        # busca en la CLI y en el Editor conectado
unity command <grupo>                # lista lo que tiene un grupo (test, scene, console…)
```

No supongas nombres: la lista sale del Editor y cambia con la versión del paquete.

**Ojo con la skill oficial:** a 11-dic-2026 documenta cosas que aún no existen en lo instalado
(CLI 1.3.0 y `com.unity.pipeline` 1.1.0, que son las últimas): `script recompile --wait` y
`unity wait operation` fallan, y `unity status --until-ready` vuelve antes de que acabe la
compilación, así que no sirve para esperarla. Si un comando de la skill no funciona, mira
`unity command <grupo>` para ver lo que hay de verdad.

## Agentes

- **Claude Code** en este repo ya tiene el MCP en `.mcp.json` (`unity mcp --tool-groups`: un tool
  por grupo, para no llenar el contexto). Aun así, con terminal, prefiere `unity command`.
- En cada `unity command` que lance un agente, añade `--caller plugin --skill <skill>`: no cambia
  nada, solo etiqueta la llamada.
- Si hay más de un Editor abierto (por ejemplo, un worktree), pasa siempre
  `--project-path <ruta completa>`.
- Otros clientes: `unity mcp configure --list` muestra los que soporta y
  `unity mcp configure <cliente>` los registra.

## Mantenimiento

```bash
unity upgrade --check            # ¿hay CLI nueva?
unity pipeline upgrade           # actualiza com.unity.pipeline en el proyecto
unity releases --limit 5         # versiones de Unity disponibles
unity projects upgrade . --to <versión> --no-cloud   # con el Editor cerrado
```

Al subir de versión de Unity, comprueba después que compila (`console status`) y que pasan los
tests. Al pasar a 6.7 hubo que quitar `com.unity.ai.generators` y `com.unity.2d.enhancers`,
que usaban APIs que 6.7 eliminó y no tenían versión compatible.
