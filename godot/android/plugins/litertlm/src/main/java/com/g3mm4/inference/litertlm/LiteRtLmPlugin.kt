package com.g3mm4.inference.litertlm

import com.google.ai.edge.litertlm.Backend
import com.google.ai.edge.litertlm.Conversation
import com.google.ai.edge.litertlm.ConversationConfig
import com.google.ai.edge.litertlm.Engine
import com.google.ai.edge.litertlm.EngineConfig
import com.google.ai.edge.litertlm.Message
import com.google.ai.edge.litertlm.MessageCallback
import com.google.ai.edge.litertlm.SamplerConfig
import java.util.concurrent.Executors
import org.godotengine.godot.Godot
import org.godotengine.godot.plugin.GodotPlugin
import org.godotengine.godot.plugin.SignalInfo
import org.godotengine.godot.plugin.UsedByGodot

/**
 * Godot port of Unity's LiteRtLmBridge.java: a facade over the LiteRT-LM Kotlin API
 * (litertlm-android 0.18.0) for G3MM4.Game.Inference.AndroidLlmPluginClient.
 *
 * Godot calls these methods on its main thread, so the slow work (initialize, sendMessage)
 * runs on a worker and the answers come back as signals, emitted on Godot's main thread.
 * Every request opens a fresh Conversation: the game always sends the full prompt, so a
 * long-lived conversation would pile old turns into the context.
 */
class LiteRtLmPlugin(godot: Godot) : GodotPlugin(godot) {

    private val lock = Any()
    private val worker = Executors.newSingleThreadExecutor()
    private var engine: Engine? = null
    private var active: Conversation? = null

    override fun getPluginName() = "G3MM4LiteRtLm"

    override fun getPluginSignals(): Set<SignalInfo> = setOf(
        SignalInfo("load_finished", Boolean::class.javaObjectType, String::class.java),
        SignalInfo("generation_token", Int::class.javaObjectType, String::class.java),
        SignalInfo("generation_done", Int::class.javaObjectType),
        SignalInfo("generation_failed", Int::class.javaObjectType, String::class.java),
    )

    /** initialize() takes several seconds; answers with load_finished. Sampling is per request here. */
    /** Checked by AndroidLlmPluginClient.ProtocolVersion; bump both when a method or signal signature changes. */
    @UsedByGodot
    fun protocolVersion(): Int = 1

    @UsedByGodot
    fun load(modelPath: String, backend: String, maxNumTokens: Int, topK: Int, temperature: Double, seed: Int, cacheDir: String) {
        worker.execute {
            try {
                val selected = if (backend == "GPU") Backend.GPU() else Backend.CPU()
                val maxTokens = if (maxNumTokens > 0) maxNumTokens else null
                val cache = cacheDir.ifEmpty { activity?.cacheDir?.absolutePath }
                val config = EngineConfig(modelPath, selected, null, null, maxTokens, null, cache)
                val created = Engine(config)
                created.initialize()
                synchronized(lock) {
                    engine?.close()
                    engine = created
                }
                emit("load_finished", true, "")
            } catch (error: Throwable) {
                emit("load_finished", false, error.message ?: error.toString())
            }
        }
    }

    /** Streams chunks (stream=true) or sends the whole answer as one token, then generation_done. */
    @UsedByGodot
    fun generate(requestId: Int, prompt: String, topK: Int, topP: Double, temperature: Double, seed: Int, stream: Boolean) {
        worker.execute {
            try {
                val conversation = open(topK, topP, temperature, seed)
                if (stream) {
                    conversation.sendMessageAsync(prompt, object : MessageCallback {
                        override fun onMessage(message: Message) = emit("generation_token", requestId, message.toString())
                        override fun onDone() = emit("generation_done", requestId)
                        override fun onError(throwable: Throwable) =
                            emit("generation_failed", requestId, throwable.message.toString())
                    })
                } else {
                    val text = try { conversation.sendMessage(prompt).toString() } finally { release() }
                    emit("generation_token", requestId, text)
                    emit("generation_done", requestId)
                }
            } catch (error: Throwable) {
                emit("generation_failed", requestId, error.message ?: error.toString())
            }
        }
    }

    @UsedByGodot
    fun cancel() {
        synchronized(lock) { active?.cancelProcess() }
    }

    /** Closes the current conversation, if any. Safe to call twice. */
    @UsedByGodot
    fun release() {
        synchronized(lock) {
            try { active?.close() } catch (ignored: RuntimeException) { }
            active = null
        }
    }

    /** Each request already opens a fresh conversation, as in Unity's GemmaEngine. */
    @UsedByGodot
    fun resetSession() { }

    @UsedByGodot
    fun close() {
        synchronized(lock) {
            release()
            engine?.close()
            engine = null
        }
    }

    // ── Probes for the device test (Unity's AndroidApiProbe used JNI reflection) ──

    @UsedByGodot
    fun classExists(className: String): Boolean = findClass(className) != null

    @UsedByGodot
    fun classMethods(className: String): Array<String> =
        findClass(className)?.methods?.map { it.name }?.distinct()?.toTypedArray() ?: emptyArray()

    /** Proportional set size of the app in KB (android.os.Debug.getPss). */
    @UsedByGodot
    fun processPssKb(): Int = android.os.Debug.getPss().toInt()

    private fun findClass(className: String): Class<*>? =
        try { Class.forName(className) } catch (missing: ClassNotFoundException) { null }

    private fun open(topK: Int, topP: Double, temperature: Double, seed: Int): Conversation {
        synchronized(lock) {
            val loaded = engine ?: throw IllegalStateException("LiteRT-LM model is not loaded.")
            release()
            val sampler = SamplerConfig(topK, topP, temperature, seed)
            val config = ConversationConfig(null, emptyList(), emptyList(), sampler)
            val created = loaded.createConversation(config)
            active = created
            return created
        }
    }

    // GodotPlugin.emitSignal already hands the signal to Godot's main (render) thread.
    private fun emit(signal: String, vararg args: Any) = emitSignal(signal, *args)
}
