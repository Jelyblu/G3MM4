# G3MM4 — Game Design Document

> **Género:** Cyber-Fantasía Medieval (Rune-Cyberpunk) / Aventura narrativa educativa
> **Plataforma:** Móvil (Android / iOS) con inferencia LLM on-device
> **Motor:** Unity 6.3 · C# · Universal Render Pipeline
> **Modelo:** Gemma (vía MediaPipe en dispositivo / Ollama en desarrollo)
**Idioma objetivo:** el que el jugador quiera aprender (en el mundo, la Lengua Ancestral) · **Idioma nativo:** el del jugador (en el mundo, el Bajo Dialecto). Hoy son inglés y español, pero dentro del mundo nunca se les llama así (Angi, 11-dic-2026).
**Pilar de diseño:** _Aprender la Lengua Ancestral de la ciudad es calibrar tu software rúnico. No la hablas bien porque tu cristal de memoria está hackeado — y repararlo es el juego._

---

## 1. Premisa narrativa "El Verbo Ancestral"

En el mundo de **[[Zonas/Sectores_Ciudad|Lexicora: La Ciudad de los Ecos]]**, la **Lengua Ancestral** es el código fuente de la magia. Los hechizos, las máquinas impulsadas por cristales y las leyes inquebrantables de la ciudad se escriben y pronuncian en este idioma, actuando como el sistema operativo de la realidad.

[[Characters/G3MM4|G3MM4]] es un **Autómata de Protocolo Rúnico**, diseñada originalmente para ser una **Inquisidora-Detective** de [[Sociedad y Facciones/La_Orden_de_Cénit-Script|la Orden]] (la élite de la Ciudad Alta). Durante su forja, su "Cristal de Memoria" fue hackeado por una anomalía vinculada a [[Sociedad y Facciones/Los_Fragmentadores|Los Fragmentadores]] y perdió la Lengua Ancestral. Para la Orden de [[Zonas/Sectores_Ciudad|Cénit-Script]], una [[Sociedad y Facciones/Inquisidores|inquisidora]] que no puede ejecutar comandos en Lengua Ancestral con perfección es considerada chatarra defectuosa, por lo que es desechada al [[Zonas/Ubicaciones Clave/Vertedero_de_Hierro|Vertedero de Hierro]] en las profundidades de la ciudad.

**Fade to black.**

Un detective alquimista caído en desgracia llamado **[[Characters/Detective_Veterano|Marius]]** — que vive en los suburbios de [[Zonas/Sectores/Sector_7|El Substrato]], rodeado de pergaminos digitales, terminales de vapor y probetas con neones — rescata su núcleo. Como no puede pagar un módulo de idioma legítimo, le instala uno de segunda mano en **Bajo Dialecto**, salido del [[Zonas/Lugares/Telar_de_Seda|Telar de Seda]] del Cónclave y comprado en el mercado negro: funciona, pero solo para entenderse entre ellos dos. Él sabe que la **Lengua Ancestral** es la llave para hackear el poder absoluto, y [[Characters/G3MM4|G3MM4]] es su boleto para infiltrarse en el sistema mágico de la [[Zonas/Sectores_Ciudad|Ciudad Alta]].

El detective propone un trato: él la ayudará a restaurar su cristal a cambio de que ella use su fuerza de inquisidora para resolver [[Historia_Principal_Gemma|casos]] y recuperar fragmentos de datos rúnicos. Mientras [[Characters/G3MM4|G3MM4]] procesa pistas, interroga sospechosos y reconstruye escenas del crimen mediante **Rune-Hacking**, su núcleo **reaprende la Lengua Ancestral**. Cada misterio resuelto es una actualización del sistema.

> **La pregunta de diseño que resuelve esta premisa:** "¿Por qué el jugador no entiende nada al principio?" → Porque el Cristal de Memoria de [[Characters/G3MM4|G3MM4]] está fracturado. Y [[Characters/G3MM4|G3MM4]] eres tú.

## 2. Personajes principales

### [[Characters/G3MM4|G3MM4]] (el jugador)
Una **Inquisidora-Detective** de Cristal y latón. Procesadora metódica, lógica, pero curiosa. Su monólogo interno y su interfaz visual son en **Bajo Dialecto** (el jugador ve sus pensamientos como runas de neón dorado en su idioma nativo). Su "voz" externa hacia el mundo va en Lengua Ancestral, con los errores y dudas que el jugador produce al intentar hackear la magia rúnica.

### [[Characters/Detective_Veterano|Marius, el Detective Alquimista]] (compañero)
NPC constante, accesible a través de su **Familiar Mecánico** (un cuervo-dron de latón y vapor). No sale al mundo; trabaja desde su laboratorio-oficina en las sombras.
- **Tutor diegético:** da pistas sobre la sintaxis y gramática de los Ancestros.
- **Narrador atmosférico:** comenta sobre la tiranía de los [[Corpos/Corporaciones_Ciudad|Gremios Corporativos]], el [[Energia y Metafisica/Flux-Arcano|Flux-Arcano]] (vapor mágico) y el lore.
- **Gatekeeper narrativo:** asigna [[Historia_Principal_Gemma|casos]] y destila actualizaciones de software a partir de tus descubrimientos.

## 3. Dualidad lingüística (principio de interfaz)

La arquitectura visual y auditiva del juego se divide en dos dominios estrictos:

| Dominio | Idioma | Ejemplos |
| :--- | :--- | :--- |
| **Interno ([[Characters/G3MM4\|G3MM4]])** | Bajo Dialecto (idioma del jugador) | Menús ([[Inventario_Evidencias\|Grimorio Digital]]), inventario de [[Inventario_Evidencias\|Data Shards]], pensamientos, comunicador con [[Characters/Detective_Veterano\|Marius]]. |
| **Externo (Mundo)** | Lengua Ancestral (idioma que aprende) | Comandos rúnicos, leyes de la Orden, terminales holográficas, pergaminos de datos, NPCs como [[Characters/Aegis-7\|Aegis-7]]. |

Esta separación define el **lenguaje visual del juego**. El jugador aprende a reconocer "zona segura" vs "zona hackeable" por el idioma que ve. Con el tiempo, a medida que el Cristal de [[Characters/G3MM4|G3MM4]] se repara, los textos rúnicos del mundo **empiezan a aparecer traducidos** dentro de su HUD.

## 4. Bucle principal

1. **Recibir caso** (Oficina de [[Characters/Detective_Veterano|Marius]], vía el Cuervo): briefing en Bajo Dialecto.
2. **Ir a la escena** (Ciudad): explorar en Lengua Ancestral — NPCs, barreras de seguridad rúnica, terminales de datos.
3. **Investigar**:
   - Recolectar **[[Inventario_Evidencias|Rune-Data Shards]]** (vocabulario nuevo).
   - Duelos de Voluntades con NPCs ([[Characters/Aegis-7|interrogatorios rúnicos]]).
   - Hackear comunicaciones interceptadas (translation puzzle).
4. **Rune-Hacking Sintáctico** (Niebla de Memoria): ordenar gramática de las runas para reconstruir la escena.
5. **Reportar a [[Characters/Detective_Veterano|Marius]]**: cerrar el caso, recompensa en esencia de datos.
6. **Actualizar Loadout**: instalar nuevo conocimiento en la RAM del núcleo.

## 5. Mecánicas

### 5.1 Interrogatorios Rúnicos (Duelos de Voluntades con LLM)
Los sospechosos y guardias como [[Characters/Aegis-7|Aegis-7]] usan "Firewalls de Lenguaje". Cada turno es un intercambio en Lengua Ancestral evaluado por Gemma en tiempo real.
- **Turno del jugador:** responde al NPC o inyecta un comando rúnico por texto o voz.
- **Resolución:**
  - Errores gramaticales causan un **Shock de Retroalimentación Rúnica** ([[Characters/G3MM4|G3MM4]] pierde estabilidad).
  - Tono y gramática correctos hackean la voluntad del NPC y este cede la pista vinculada a [[Historia_Principal_Gemma|la trama central]].

### 5.2 Recolección de [[Inventario_Evidencias|Rune-Data Shards]] (Vocabulario)
[[Characters/G3MM4|G3MM4]] escanea el mundo: un glifo en un muro, un terminal de datos, la orden grabada en la espada de un caballero. Cada escaneo descarga palabras/frases en Lengua Ancestral al **[[Inventario_Evidencias|Grimorio de G3MM4]]**.
- Las palabras se categorizan por **topic_tag**: `corporate-magic`, `street-tech`, `order-law`.
- Los **[[Inventario_Evidencias|Rune Shards]]** se equipan en los slots de memoria de [[Characters/G3MM4|G3MM4]].

### 5.3 Rune-Hacking Sintáctico (Gramática)
[[Characters/G3MM4|G3MM4]] proyecta una **Niebla de Memoria**. En esta simulación de hacking, el jugador manipula palabras flotantes como paquetes de datos. Debe ordenarlas (Sujeto + Verbo + Objeto) en Lengua Ancestral para que la niebla compile. Si el código gramatical falla, la simulación muestra errores o explota.

### 5.4 [[Inventario_Evidencias|Rune-Data Shards]] y el [[Inventario_Evidencias|Grimorio]] (Loadout)
El "equipo" de [[Characters/G3MM4|G3MM4]] son los **[[Inventario_Evidencias|Rune Shards]]** instalados.
- **Slots limitados:** RAM rúnica del núcleo.
- **Efecto en el mundo:** Llevar runas de verbos de acción (`BREAK`, `OPEN`) permite hackear físicamente el entorno de [[Zonas/Sectores_Ciudad|Lexicora]].

## 6. Arquitectura técnica (Mantenida)
*(La arquitectura de `IInferenceEngine`, Ollama/MediaPipe, JSON Schemas y DTOs se mantiene idéntica, adaptando los prompts al nuevo lore Cyber-Arcano).*

---

### 📂 Casos
- **[[Casos/Prologo_El_Inquisidor_Mudo|Prólogo: El Inquisidor Mudo]]** *(propuesta, solo novela)*: un Gólem Silenciado en el Substrato y la primera pista del cristal quemado.
- **[[Casos/Caso1|Caso 01: Votos de Cristal y Mentiras de Neón]]**: [[Characters/Silas|Silas]], [[Characters/Vesper|Vesper]] y [[Characters/Eidolon-404|Eidolon-404]] en el Bastión de Cristal.
- **Caso 02: Ecos en la Carne**: el Telar de Seda. Diseño en `documentacion/Case02/design.md`.
- **Caso 03: El Robo en el [[Zonas/Lugares/Distrito_de_Vapor|Distrito de Vapor]]**: la [[Zonas/Lugares/Fundicion_Siete_Calderas|Fundición de las Siete Calderas]]. Diseño en `documentacion/Case03/design.md`.

### 📚 Índice de Documentación (Wiki)



### 👥 Personajes Principales
- **[[Characters/G3MM4|G3MM4]]**: Nuestra Inquisidora-Detective con el cristal hackeado.
- **[[Characters/Detective_Veterano|Marius]]**: El analista rúnico y mentor exiliado.
- **[[Characters/Aegis-7|Aegis-7]]**: El firewall humanoide que custodia la Ciudad Alta.

### 🗺️ Geografía de Lexicora
- **[[Zonas/Sectores_Ciudad|Regiones de Lexicora]]**: Visión general de la ciudad vertical.
- **[[Zonas/Sectores/Sector_7|El Substrato (Sector 7)]]**: Los suburbios bajos y el laboratorio de Marius.
- **[[Zonas/Lugares/Hotel_Neon_Lotus|Bastión de Cristal]]**: La puerta de entrada a la élite y zona de alta seguridad.
- **[[Vertedero_de_Hierro|Vertedero de Hierro]]**: El cementerio de gólems donde comienza tu historia.
- **[[Mainframe_Arcane|Mainframe Arcane]]**: El corazón prohibido de la realidad rúnica.

### 🛠️ Tecnología y Hardware (Cyber-Arcano)
- **[[Tecnologia y Hardware/Cristal_de_Memoria|Cristal de Memoria]]**: El núcleo rúnico de almacenamiento.
- **[[Tecnologia y Hardware/Familiar_Mecanico|Familiar Mecánico]]**: El sistema de soporte y enlace neural.
- **[[Tecnologia y Hardware/Puertos_de_Laton|Puertos de Latón]]**: Interfaces físicas de conexión y energía.

### 🎮 Sistemas de Gameplay (Manual de Campo)
- **[[Sistemas de Gameplay/Rune_Hacking_Sintactico|Rune-Hacking Sintáctico]]**: El arte de reconstruir la realidad mediante la gramática.
- **[[Sistemas de Gameplay/Shock_de_Retroalimentacion|Shock de Retroalimentación]]**: El riesgo de procesar mal el Código Ancestral.
- **[[Sistemas de Gameplay/Niebla_de_Memoria|Niebla de Memoria]]**: Tecnología forense para visualizar el pasado.

### 🏢 Sociedad y Facciones
- **[[La_Orden_de_Cénit-Script|La Orden del Cénit-Script]]**: La autoridad purista y gobernante.
- **[[Corpos/Corporaciones_Ciudad|Mega-Gremios Corporativos]]**: Las organizaciones que administran la realidad rúnica.
- **[[Sociedad y Facciones/Bajo_Dialecto|Bajo Dialecto]]**: El idioma de la resistencia y los suburbios.
- **[[Sociedad y Facciones/Los_Fragmentadores|Los Fragmentadores]]**: El sindicato criminal que borra el lenguaje.

### 📖 Lore y Sistemas
- **[[Energia y Metafisica/Flux-Arcano|Flux-Arcano]]**: La fuente de energía volátil de la ciudad.
- **[[Energia y Metafisica/Lengua_Ancestral|Lengua Ancestral]]**: La naturaleza mágica del idioma que se aprende.
- **[[Energia y Metafisica/El_Verbo|El Verbo]]**: La filosofía tras la tecnología rúnica.
- **[[Historia_Principal_Gemma|El Código del Silencio]]**: La gran trama sobre la banda de Los Fragmentadores.
- **[[Inventario_Evidencias|Grimorio de Rune-Data Shards]]**: Detalle técnico de las runas y el sistema de RAM.
- **[[Cambios_Narrativa_Rework|Registro de Evolución]]**: Historial del cambio de Cyberpunk a Rune-Cyberpunk.
