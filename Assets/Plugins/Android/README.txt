Gemma en Android (LiteRT-LM)
============================

El juego corre Gemma 4 E2B en el telefono con LiteRT-LM de Google.

- La dependencia esta en mainTemplate.gradle:
    implementation 'com.google.ai.edge.litertlm:litertlm-android:0.18.0'
  Requiere "Custom Main Gradle Template" activo en Player Settings > Publishing Settings.
  No hace falta copiar ningun .aar aqui.
- LiteRtLmBridge.java es el puente entre Unity (C#) y la API Kotlin de LiteRT-LM.
  Lo usa G3MM4.Gameplay.Inference.Runtime.GemmaEngine.
- El modelo (gemma-4-E2B-it.litertlm, ~2,6 GB) va en el telefono, no en el repo.
  Pasos en documentacion/Systems/android-device-test.md.

MediaPipe (MediaPipeEngine) queda solo para comparar: para usarlo, descomenta
la linea de tasks-genai en mainTemplate.gradle.
