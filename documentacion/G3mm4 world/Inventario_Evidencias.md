---
canon: sí
nombre: Grimorio de Rune-Data Shards
alias: Data Shards / Memoria de Cristal
tipo: Sistema de Juego (Core Mechanic)
tecnologia_base: C# ScriptableObjects / JSON
interfaz: Grimorio Digital de Neón (HUD)
---

# 📖 Sistema: Grimorio de Rune-Data Shards

> "Un comando mal compilado es un glitch para quien lo lanza. Ordena tus runas en la memoria RAM, Golem."

## 💾 Visión General
En [[Zonas/Sectores_Ciudad|Lexicora]], [[Characters/G3MM4|G3MM4]] no recolecta piezas de datos genéricas, recolecta **Rune-Data Shards** (Fragmentos de Datos Rúnicos). Estos fragmentos contienen el código de la Lengua Ancestral. El Grimorio funciona como su "banco de memoria rúnica" y es la herramienta que el jugador utiliza para hackear el sistema y resolver crímenes.

## 🗂️ Clasificación de Rune-Data Shards (Tipos de Ítem)

### 1. Runas de Ejecución (Verbos)
- **Color de UI Sugerido:** Oro / Ámbar de Neón.
- **Función:** Definen el comando en el *[[Sistemas de Gameplay/Rune_Hacking_Sintactico|Rune-Hacking Sintáctico]]*. 
- **Variantes:** Presente, Pasado, Futuro. (Ej: *BREAK*, *BROKE*, *WILL BREAK*).

### 2. Runas de Objeto (Sustantivos / Sujetos)
- **Color de UI Sugerido:** Cian / Plata Digital.
- **Función:** El objeto o servidor sobre el que recae el poder del comando.
- **Ejemplos:** *Firewall*, *Crystal*, *Inquisitor*, *Database*.

### 3. Runas de Modificación (Adjetivos / Adverbios)
- **Color de UI Sugerido:** Violeta / Púrpura de [[Energia y Metafisica/El_Glitch|Glitch]].
- **Función:** Permiten elevar el nivel de persuasión o modificar el impacto de un comando de hacking.
- **Ejemplos:** *Encrypted*, *Quickly*, *Cursed*, *Authorized*.

## 🕹️ Mecánicas de Interfaz (UI / UX)

### El "Loadout" (Inscripción en la Memoria RAM)
G3MM4 no puede tener todas las runas activas en su cristal al mismo tiempo.
- El Grimorio tiene ranuras limitadas de resonancia (Memoria RAM).
- Antes de una misión o interrogatorio, el jugador debe "inscribir" las runas en su loadout.
- La pantalla de gestión muestra un disco de memoria rúnica que zumban con estática digital al ser seleccionado.

## 🤖 Estructura de Datos (JSON)

Esquema para la serialización de runas:

```json
{
  "rune_id": "r_break_past",
  "ancestral_word": "broke",
  "bajo_dialecto": "rompió/rompí",
  "category": "action_rune",
  "grammar_tense": "past_simple",
  "faction_tag": "Order of Cénit-Script",
  "power_level": 2,
  "description": "Una runa que describe el fin de la integridad física. Útil para reconstrucciones de daños en servidores."
}
````

## 📂 Registro de Shards por Misión

### Caso 01: Votos de Cristal y Mentiras de Neón (Bastión de Cristal)
Estos fragmentos son esenciales para superar el firewall de [[Characters/Aegis-7|Aegis-7]] y acceder a la Ciudad Alta.

| Runa (Lengua Ancestral) | Categoría | Etiqueta | Origen |
| :--- | :--- | :--- | :--- |
| **ROOM** | Sustantivo | `hotel-tech` | Terminal de Recepción |
| **BOOKED** | Verbo (Pasado) | `action` | Terminal de Recepción |
| **TWO GLASSES** | Cantidad | `item-detail` | Recibo en la Barra |
| **WINE** | Sustantivo | `item` | Recibo en la Barra |
| **SERVICE** | Sustantivo | `protocol` | Manual de Servicio |
| **CLEAN** | Verbo | `action` | Cartel de mantenimiento |
| **ILLEGAL** | Adjetivo | `danger` | *(Falsa)* Basura del baño |
| **SURGERY** | Sustantivo | `medical` | *(Falsa)* Basura del baño |

---

## 🔒 Shards Bloqueados / Encriptados
*(Aquí se añadirán las palabras que G3MM4 escanea pero aún no puede usar debido a la corrupción de su cristal).*

- `[FRAGMENT...]`
- `[REDACTED...]`

---
**Vínculos:**
- [[Casos/Caso1|Caso 1: Votos de Cristal y Mentiras de Neón]]
- [[Energia y Metafisica/Lengua_Ancestral|Lengua Ancestral]]
- [[Characters/Aegis-7|Aegis-7]]
