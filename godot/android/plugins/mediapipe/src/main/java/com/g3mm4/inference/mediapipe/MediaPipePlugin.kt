package com.g3mm4.inference.mediapipe

import com.google.mediapipe.tasks.genai.llminference.LlmInference
import com.google.mediapipe.tasks.genai.llminference.LlmInferenceSession
import java.util.concurrent.Executors
import org.godotengine.godot.Godot
import org.godotengine.godot.plugin.GodotPlugin
import org.godotengine.godot.plugin.SignalInfo
import org.godotengine.godot.plugin.UsedByGodot

/**
 * Godot port of Unity's MediaPipeEngine JNI calls (MediaPipe LLM Inference, tasks-genai
 * 0.10.24), with the same protocol as the LiteRT-LM plugin. Optional: kept to compare runtimes.
 *
 * Unity resolved setters and the listener interface by name because the Java API moved
 * between releases; here the dependency is pinned and checked at compile time instead.
 * Every request runs in a fresh session: the game always sends the full prompt.
 */
class MediaPipePlugin(godot: Godot) : GodotPlugin(godot) {

    private val lock = Any()
    private val worker = Executors.newSingleThreadExecutor()
    private var llmInference: LlmInference? = null
    private var session: LlmInferenceSession? = null

    override fun getPluginName() = "G3MM4MediaPipe"

    override fun getPluginSignals(): Set<SignalInfo> = setOf(
        SignalInfo("load_finished", Boolean::class.javaObjectType, String::class.java),
        SignalInfo("generation_token", Int::class.javaObjectType, String::class.java),
        SignalInfo("generation_done", Int::class.javaObjectType),
        SignalInfo("generation_failed", Int::class.javaObjectType, String::class.java),
    )

    /** Checked by AndroidLlmPluginClient.MediaPipeProtocolVersion; bump both when a method or signal signature changes. */
    @UsedByGodot
    fun protocolVersion(): Int = 1

    @UsedByGodot
    fun load(modelPath: String, backend: String, maxNumTokens: Int, topK: Int, temperature: Double, seed: Int, cacheDir: String) {
        worker.execute {
            try {
                val context = activity ?: throw IllegalStateException("No Android activity.")
                val options = LlmInference.LlmInferenceOptions.builder()
                    .setModelPath(modelPath)
                    .setMaxTokens(maxNumTokens)
                    .setMaxTopK(topK)
                    .build()
                val created = LlmInference.createFromOptions(context, options)
                synchronized(lock) {
                    closeSession()
                    llmInference?.close()
                    llmInference = created
                }
                emit("load_finished", true, "")
            } catch (error: Throwable) {
                emit("load_finished", false, error.message ?: error.toString())
            }
        }
    }

    @UsedByGodot
    fun generate(requestId: Int, prompt: String, topK: Int, topP: Double, temperature: Double, seed: Int, stream: Boolean) {
        worker.execute {
            try {
                val fresh = startFreshSession(topK, temperature, seed)
                fresh.addQueryChunk(prompt)
                if (stream) {
                    fresh.generateResponseAsync { partialResult, done ->
                        if (!partialResult.isNullOrEmpty()) emit("generation_token", requestId, partialResult)
                        if (done) emit("generation_done", requestId)
                    }
                } else {
                    emit("generation_token", requestId, fresh.generateResponse())
                    emit("generation_done", requestId)
                }
            } catch (error: Throwable) {
                emit("generation_failed", requestId, error.message ?: error.toString())
            }
        }
    }

    @UsedByGodot
    fun cancel() {
        synchronized(lock) {
            try { session?.cancelGenerateResponseAsync() } catch (ignored: RuntimeException) { }
        }
    }

    /** Sessions are closed by resetSession/close; a finished request leaves it for the next one to replace. */
    @UsedByGodot
    fun release() { }

    @UsedByGodot
    fun resetSession() {
        synchronized(lock) { closeSession() }
    }

    @UsedByGodot
    fun close() {
        synchronized(lock) {
            closeSession()
            llmInference?.close()
            llmInference = null
        }
    }

    private fun startFreshSession(topK: Int, temperature: Double, seed: Int): LlmInferenceSession {
        synchronized(lock) {
            val loaded = llmInference ?: throw IllegalStateException("MediaPipe model is not loaded.")
            closeSession()
            val options = LlmInferenceSession.LlmInferenceSessionOptions.builder()
                .setTopK(topK)
                .setTemperature(temperature.toFloat())
                .setRandomSeed(seed)
                .build()
            val created = LlmInferenceSession.createFromOptions(loaded, options)
            session = created
            return created
        }
    }

    private fun closeSession() {
        try { session?.close() } catch (ignored: RuntimeException) { }
        session = null
    }

    // GodotPlugin.emitSignal already hands the signal to Godot's main (render) thread.
    private fun emit(signal: String, vararg args: Any) = emitSignal(signal, *args)
}
