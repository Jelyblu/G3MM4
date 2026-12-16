---
nombre: Rune-Hacking Sintáctico
alias: [Compilación Rúnica, Reconstrucción de Escena, Hacking de Verbo]
tipo: Mecánica Core de Juego / Minijuego de Lógica
objetivo: Reconstruir eventos pasados mediante la gramática
---

# 🧩 Rune-Hacking Sintáctico

> "No basta con tener las palabras; debes saber en qué orden deben ejecutarse para que la realidad compile."

## 📜 Descripción
El **Rune-Hacking Sintáctico** es la habilidad principal de [[Characters/G3MM4|G3MM4]] para procesar pistas y reconstruir escenas del crimen. Utilizando los [[Inventario_Evidencias|Rune-Data Shards]] recolectados, G3MM4 debe "programar" la [[Sistemas de Gameplay/Niebla_de_Memoria|Niebla de Memoria]] para que muestre la verdad.

## ⚙️ Reglas de Compilación
Para que un hackeo tenga éxito, el jugador debe organizar las runas siguiendo la lógica de la [[Energia y Metafisica/Lengua_Ancestral|Lengua Ancestral]] (Inglés):

1. **Sujeto (Entity Rune):** Quién realiza la acción (ej: *The Suspect*).
2. **Verbo (Action Rune):** La acción realizada y su tiempo gramatical (ej: *broke*).
3. **Objeto/Complemento (Target Rune):** Sobre qué recae la acción (ej: *the window*).

### Ejemplo de flujo:
- **Pistas obtenidas:** `["the", "window", "suspect", "the", "broke"]`
- **Código correcto:** `"The suspect broke the window."`
- **Resultado:** La [[Sistemas de Gameplay/Niebla_de_Memoria|Niebla de Memoria]] proyecta al sospechoso rompiendo la ventana.

## ⚠️ Errores de Sintaxis
Si el jugador intenta "compilar" una frase incorrecta:
- **Gramática Errónea:** (ej: *"The window broke the suspect"*). La simulación muestra un evento absurdo y causa un [[Sistemas de Gameplay/Shock_de_Retroalimentacion|Shock de Retroalimentación]].
- **Tiempo Incorrecto:** (ej: Usar presente en lugar de pasado). La simulación se ve borrosa o desincronizada.

## 🕹️ Progresión Pedagógica
A medida que el juego avanza, la complejidad del hacking aumenta:
- **Nivel Inicial:** Oraciones simples (S+V+O).
- **Nivel Medio:** Uso de adjetivos, preposiciones y tiempos continuos.
- **Nivel Avanzado:** Voz pasiva, condicionales y subordinadas.

---
**Vínculos:**
- [[GDD]] (Manual de campo)
- [[Inventario_Evidencias|Grimorio de Runas]] (Loadout de piezas)
- [[Characters/Detective_Veterano|Marius]] (Tutor de sintaxis)
