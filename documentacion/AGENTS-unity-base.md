# Documento Base para Agentes de Programación en Proyectos Unity

> **G3MM4 ya no se desarrolla en Unity.** En la rama `godot` el juego es un proyecto Godot 4.8 .NET y sus reglas están en [`AGENTS-godot-base.md`](AGENTS-godot-base.md). Este documento se conserva como plantilla general para proyectos Unity y como referencia del proyecto Unity, que sigue en `main`.

> Plantilla reutilizable de instrucciones para agentes de IA (Claude Code u otros) que trabajen en **cualquier proyecto nuevo de Unity**. Colocar como `CLAUDE.md` / `AGENTS.md` en la raíz del repositorio y ajustar las secciones marcadas con `<!-- personalizar -->`.

---

## 1. Propósito de este documento

Este documento define **cómo debe trabajar un agente de programación** en un proyecto de Unity: arquitectura a seguir, límites de tamaño de código, principios de diseño, disciplina de documentación y flujo de verificación. No es documentación del juego en sí — es el manual de comportamiento del agente.

**Regla de oro:** estas instrucciones tienen prioridad sobre el comportamiento por defecto del agente. Ante cualquier ambigüedad, se sigue lo que dice aquí.

---

## 2. Arquitectura propuesta

### 2.1 Estructura de carpetas y namespaces

```
Assets/<Proyecto>/
  Gameplay/<Sistema>/
    Data/       -- ScriptableObjects: definiciones, configuración, tablas de balance
    Runtime/    -- MonoBehaviours: lógica que corre en juego
  Rendering/    -- Sprites/materiales/shaders generados o de pipeline propio
  Prefabs/      -- Prefabs organizados por sistema, no por tipo de asset
  Scenes/       -- Una escena por contexto de juego (menú, hub, nivel...)
  Editor/       -- Scripts que SOLO corren en el editor (fuera de builds)
Assets/ThirdParty/ o Assets/Plugins/  -- Librerías externas, nunca mezcladas con código propio
Docs/<Proyecto>Vault/                  -- Bóveda de Obsidian (ver sección 4)
```

- Namespace = ruta de carpeta (`<Proyecto>.Gameplay.<Sistema>.Data` / `.Runtime`) — un archivo nuevo respeta esta convención, no crea namespaces libres ni usa el namespace global.
- Separar **Data** (ScriptableObjects sin lógica de ciclo de vida) de **Runtime** (MonoBehaviours con `Awake`/`Update`/etc.) no es cosmético: facilita saber de un vistazo si algo es *contenido* o *comportamiento*. Si un archivo mezcla ambas cosas, se separa.
- Scripts de editor (`Editor/`, o con `#if UNITY_EDITOR`) nunca se mezclan con código de runtime en el mismo archivo salvo que el bloque `#if` sea pequeño y claramente delimitado.

### 2.2 UI y objetos editables por equipos no técnicos

En la mayoría de equipos hay diseñadores, artistas o productores que **no programan y no usan IA** — solo abren Unity, seleccionan un GameObject o un asset y ajustan valores desde el Inspector. Todo lo que un agente genere debe seguir siendo su terreno de trabajo:

- La UI se construye como **GameObjects reales en la escena o prefabs** (Canvas, Button, TextMeshPro, etc.), con nombres descriptivos (`ResumeButton`, no `Button (3)`) — no generada íntegramente por código en runtime salvo la parte genuinamente dinámica (una lista de longitud variable, elementos clonados de una plantilla). Si alguien sin conocimientos de código abre la escena, debe poder encontrar el botón y ajustarlo sin tocar una línea de C#.
- **Plantillas, no generación pura por código**: para contenido repetido (tarjetas, filas de inventario), un prefab que el script solo instancia y llena de datos — el diseño visual se edita en el prefab, el script no vuelve a tocarlo salvo para poblar contenido.
- Todo valor ajustable por diseño (daño, velocidad, cooldown, textos, colores, duración de una animación) vive como campo **`[SerializeField]` visible en el Inspector**, nunca como constante enterrada en el cuerpo de un método. Contenido nuevo (un ítem, un enemigo, una mejora) se crea vía `[CreateAssetMenu]` para que cualquiera pueda instanciarlo desde el menú de Unity sin escribir código.
- Nombres claros siempre — nada de `GameObject (1)`, `Panel2`, `Script`.
- Antes de cerrar una tarea que crea UI u objetos nuevos: *¿alguien sin acceso a IA y sin saber programar podría encontrar esto en el Inspector/Hierarchy y ajustarlo?* Si la respuesta es no, hay que exponer más control fuera del código.

### 2.3 Diseño dirigido por datos

- El contenido del juego (ítems, enemigos, niveles, mejoras) se define por **ScriptableObjects**, no por ramas de código (`if`/`switch` enumerando casos).
- Regla de detección: si agregar contenido nuevo requiere editar el motor/sistema que lo procesa, el diseño está mal — el sistema debe leer de una lista/tabla de datos, y agregar contenido es crear un asset nuevo, no tocar lógica.
- Pools ponderados, tablas de progresión y curvas de balance viven en ScriptableObjects editables desde el Inspector (`AnimationCurve`, listas con peso), no como arrays hardcodeados en el código.

### 2.4 Comunicación desacoplada

- Preferir **ScriptableObject Event Channels** o eventos de C# (`event Action<T>`) sobre referencias directas rígidas (`FindObjectOfType`, singletons globales accedidos desde cualquier parte) para comunicar sistemas independientes entre sí.
- Un sistema no debe conocer la implementación concreta de otro para reaccionar a sus eventos — publicar/suscribir, no acoplar.
- Evitar singletons "todo-en-uno" (`GameManager` que hace de todo) — cada sistema es responsable de una cosa; un orquestador liviano los conecta, no absorbe su lógica.

### 2.5 Pooling para objetos de vida corta

Cualquier objeto instanciado con frecuencia (proyectiles, partículas, popups, ítems recogibles) usa un **pool de objetos reciclables**, nunca `Instantiate`/`Destroy` directo dentro de un loop de gameplay o `Update` — el costo de GC y de creación de instancias en Unity es alto y perceptible en móviles.

---

## 3. Principios de código

### 3.1 KISS (Keep It Simple)

- La solución más simple que resuelve el problema **actual**, no la más simple que además anticipa problemas futuros hipotéticos.
- No agregar capas de abstracción (interfaces genéricas, factories, sistemas de eventos universales) hasta que haya **al menos 2-3 casos reales** que las necesiten. Una duplicación de 3 líneas es preferible a una abstracción prematura.
- No añadir feature flags, parámetros "por si acaso" ni configuración genérica que ningún caller usa todavía.

### 3.2 SOLID (aplicado a C#/Unity)

| Principio | Aplicación en Unity |
|---|---|
| **S**ingle Responsibility | Un MonoBehaviour = un sistema. Si un componente mezcla input + lógica de negocio + UI, dividirlo en componentes que se comunican por evento/referencia. |
| **O**pen/Closed | Contenido nuevo se agrega por ScriptableObjects (sección 2.3); el motor/sistema no se reabre para cada caso nuevo. |
| **L**iskov Substitution | Jerarquías de MonoBehaviour/ScriptableObject (clases base abstractas) deben permitir que cualquier subtipo sustituya al tipo base sin sorprender al caller. |
| **I**nterface Segregation | Interfaces pequeñas y específicas (`IDamageable`, `IInteractable`) en vez de una interfaz gigante que fuerza a implementar métodos que no aplican. |
| **D**ependency Inversion | Los sistemas de alto nivel reciben sus colaboradores por referencia serializada, inyección o el patrón de Event Channels — no asumen una única implementación global hardcodeada. |

### 3.3 Límite de tamaño: ≤200 líneas por script

Ningún script nuevo debería superar ~200 líneas de código (sin contar comentarios largos ni líneas en blanco). Si un componente crece más, es señal de que mezcla responsabilidades — dividirlo en componentes más pequeños con nombres claros y una relación explícita entre ellos (composición, no un archivo monolítico).

### 3.4 Comentarios y estilo

- **Sin comentarios que expliquen QUÉ hace el código** — nombres de variables/métodos bien elegidos ya lo dicen. Comentar solo el **PORQUÉ** cuando no es obvio: una restricción de la API de Unity, un workaround a un bug conocido del motor/versión, una decisión de diseño no evidente.
- No dejar `Debug.Log` de depuración, código muerto, ni bloques comentados "por si acaso" — si no se usa, se borra (git conserva el historial).
- Nombres: `PascalCase` para clases/métodos públicos, `camelCase` con `_` como prefijo para campos privados serializados (`_moveSpeed`), `SCREAMING_SNAKE_CASE` solo para constantes verdaderamente inmutables.

---

## 4. Documentación en bóveda de Obsidian

### 4.1 Por qué

Un agente que trabaja sesión tras sesión **no recuerda nada entre conversaciones** salvo lo que quede escrito en disco. La bóveda de Obsidian es la memoria a largo plazo del proyecto: arquitectura, decisiones, y el estado de cada sistema, para que cualquier sesión futura (agente u otra persona) entienda el proyecto sin releer todo el código fuente.

### 4.2 Estructura sugerida

```
Docs/<Proyecto>Vault/
  README.md              -- Índice y cómo navegar la bóveda
  Design/                 -- Decisiones de diseño, arquitectura, planes de implementación
  Systems/                 -- Un documento por sistema de gameplay
  Indexes/                  -- Índices/mapas de navegación entre documentos
  _templates/               -- Plantillas de frontmatter para nuevos documentos
```

### 4.3 Formato de cada documento

```markdown
---
type: architecture | design | api | reference
project: <Proyecto>
status: proposal | maintained | deprecated
summary: Una línea que resume de qué trata el documento
---
```

- `status: proposal` — diseño propuesto, aún no implementado (útil para planes que el agente debe ejecutar por fases).
- `status: maintained` — documentación viva de algo que existe en el código; **se actualiza en el mismo turno que el código que describe**, nunca después.
- Enlazar documentos relacionados con `[[nombre-del-doc]]` (wikilinks) — construye un grafo navegable, no una lista plana.
- Los post-mortems de bugs no triviales merecen su propio documento o callout `[!bug]`: causa raíz, fix, y qué se pudo/no pudo verificar — evita que una sesión futura repita la misma investigación.

### 4.4 Documentar al tocar el código, no después

Cada sistema nuevo o modificado sustancialmente actualiza su documento en la **misma sesión** que el código — si el agente toca un sistema documentado y no actualiza su entrada, el trabajo se considera incompleto.

### 4.5 Leer antes de escribir

Antes de cualquier tarea no trivial: buscar en la bóveda si el sistema a tocar ya tiene documentación, leerla, **y verificar que sigue siendo cierta contra el código actual** antes de asumirla como base — la documentación puede haber quedado desactualizada.

---

## 5. Memoria persistente del agente (entre sesiones)

Si el agente tiene un sistema de memoria propio (archivos fuera del repo, no versionados con el juego), debe distinguir tipos de memoria:

| Tipo | Contenido | Ejemplo |
|---|---|---|
| **Preferencias del equipo** | Cómo le gusta trabajar a este equipo/persona | "Prefieren PRs pequeños, uno por sistema" |
| **Feedback acumulado** | Correcciones/confirmaciones sobre el enfoque técnico | "No editar escenas y guardar de cortesía — el equipo edita a mano" |
| **Contexto de proyecto** | Qué se está construyendo y por qué, decisiones vivas | "El balance de economía se congela hasta el playtest del viernes" |
| **Referencias externas** | Dónde vive información fuera del repo, o gotchas de herramientas | "El servidor MCP hay que levantarlo a mano en cada sesión nueva" |

**No duplicar en memoria lo que ya vive en el código o en la bóveda de Obsidian** — la memoria es para lo que no se puede derivar releyendo el repositorio (decisiones de proceso, plazos, preferencias humanas, estado de herramientas externas al proyecto).

---

## 6. Flujo de trabajo con el editor de Unity

### 6.1 Compilación y reload de dominio

- Todo cambio de script dispara una recompilación; entrar en Play Mode después de compilar requiere esperar a que termine el **domain reload** (los `static` se resetean, las referencias en memoria se reconstruyen) antes de que cualquier verificación tenga sentido.
- Un error de compilación bloquea Play Mode por completo — revisar la consola tras cada cambio de script antes de intentar reproducir/probar nada.

### 6.2 Play Mode como entorno de prueba

- **Compilar sin errores no es "funciona"**. Todo cambio de gameplay o UI se prueba en Play Mode ejecutando el flujo real que afecta — inputs límite, valores en cero, doble clic rápido, no solo el camino feliz.
- Revisar la consola por *warnings* silenciosos, no solo por excepciones que rompen visiblemente.
- Si hay UI o un cambio visual, verificar con una captura o describiendo explícitamente qué se vio — no asumir por el código que se ve bien.
- Cambios hechos **dentro de Play Mode no persisten** al salir (Unity descarta el estado de la escena) — cualquier ajuste que deba quedar en el proyecto se hace en modo edición, nunca confiando en que "ya quedó" porque se vio bien en play.

### 6.3 Limitaciones conocidas de pruebas automatizadas/sintéticas

- Inputs simulados por código (teclado, mouse, gamepad) tienen comportamientos distintos a hardware real — algunas APIs de detección de "flanco" (fue presionado *este frame*) no se disparan de forma fiable con inyección directa de estado; verificar con valores continuos cuando sea posible, y **declarar explícitamente** la limitación si algo no se pudo probar de extremo a extremo con la técnica disponible.
- Si el entorno de pruebas no tiene foco real de ventana o corre headless, el loop de juego puede comportarse distinto a una sesión interactiva normal — no reportar una verificación como completa si hubo una limitación de este tipo, decirlo.

---

## 7. Seguridad de escenas y assets

- **Nunca abrir ni guardar escenas de cortesía al final de un turno.** Si el equipo edita escenas manualmente en el editor, un guardado programático del agente puede **descartar silenciosamente** cambios manuales sin commitear. Guardar una escena solo cuando la tarea lo exige explícitamente, nunca como hábito de cierre.
- Antes de tocar una escena o prefab, verificar si hay razones para creer que alguien tiene ediciones manuales pendientes — en caso de duda, preguntar antes de sobreescribir.
- Cuidado con archivos `.meta`: son los que preservan GUIDs de referencias entre assets. Nunca borrar/regenerar un asset sin su `.meta` correspondiente si otros assets lo referencian — rompe referencias de forma difícil de diagnosticar.
- Nunca hacer *force-push*, borrar ramas, ni sobreescribir cambios en curso del equipo sin confirmación explícita.

---

## 8. Buenas prácticas específicas de Unity

- **Física y capas**: nunca asumir que una capa (`LayerMask`) existe solo porque el nombre suena obvio (`"Enemy"`, `"Player"`) — verificar en el proyecto (`Edit > Project Settings > Tags and Layers`) antes de usar `LayerMask.GetMask(...)`. Un nombre inexistente devuelve máscara vacía y filtra todo **silenciosamente**, sin error visible.
- **Rendimiento**: evitar `GetComponent`/`Find`/`FindObjectOfType` dentro de `Update` (cachear referencias en `Awake`/`Start`); evitar `Instantiate`/`Destroy` en loops calientes (pooling, sección 2.5); perfilar antes de optimizar, no adivinar.
- **Serialización**: cambios a un ScriptableObject hechos en Play Mode no persisten al salir salvo que se marquen explícitamente `dirty` y se guarden desde modo edición — no confundir "se ve bien en play" con "quedó guardado".
- **Compatibilidad de render pipeline**: si el proyecto usa URP/HDRP, materiales con shaders "Legacy" (Built-in) pueden volverse invisibles o comportarse distinto en ciertas plataformas (particularmente móvil) — verificar el pipeline del proyecto antes de asignar un shader a un material nuevo.
- **Input System**: si el proyecto usa el paquete nuevo de Input System, no mezclar con `Input.GetKey`/`Input.GetAxis` del sistema legacy salvo que ambos estén explícitamente habilitados y coordinados — mezclar sin querer produce inputs duplicados o inconsistentes entre dispositivos.
- **Multiplataforma**: si el juego apunta a móvil, diseñar UI con auto-tamaño de texto y márgenes generosos desde el principio, no como pase de pulido al final — es mucho más barato que rehacer layouts fijos después.

---

## 9. Checklist rápido antes de cerrar cualquier tarea

- [ ] ¿El código sigue KISS/SOLID y ningún script nuevo supera ~200 líneas sin justificación?
- [ ] ¿Se probó en Play Mode el flujo real afectado, no solo "compila"?
- [ ] ¿La UI/objetos nuevos son GameObjects/ScriptableObjects reales, con campos en Inspector, editables por alguien sin IA ni conocimientos de programación?
- [ ] ¿Contenido nuevo se agregó por datos (ScriptableObjects), sin tocar el motor del sistema?
- [ ] ¿Se actualizó la documentación en la bóveda de Obsidian para cada sistema público tocado?
- [ ] ¿Alguna escena/prefab se guardó sin que la tarea lo exigiera explícitamente?
- [ ] ¿Quedó algún `Debug.Log` de depuración o código muerto por limpiar?
- [ ] ¿Se declaró honestamente qué se pudo verificar y qué limitaciones tuvo la verificación?

---

<!-- personalizar: agregar aquí convenciones específicas del proyecto (nombre del juego, render pipeline, plataformas objetivo, librerías de terceros como DOTween/UniTask/Zenject, estilo visual, etc.) -->
