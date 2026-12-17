package com.g3mm4.inference.litertlm

import com.google.ai.edge.litertlm.Backend
import com.google.ai.edge.litertlm.Conversation
import com.google.ai.edge.litertlm.ConversationConfig
import com.google.ai.edge.litertlm.Engine
import com.google.ai.edge.litertlm.EngineConfig
import com.google.ai.edge.litertlm.Message
import com.google.ai.edge.litertlm.MessageCallback
import com.google.ai.edge.litertlm.SamplerConfig
import android.content.Intent
import android.os.SystemClock
import android.util.Log
import java.io.File
import java.util.concurrent.CountDownLatch
import java.util.concurrent.Executors
import java.util.concurrent.TimeUnit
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
 *
 * Diagnostics: every step is logged with Log.i under the tag "G3MM4LiteRtLm" (logcat) and also
 * sent back as native_log, so the game writes it into its own log file, which the player can
 * share from a phone with no cable.
 */
class LiteRtLmPlugin(godot: Godot) : GodotPlugin(godot) {

    private val lock = Any()
    private val worker = Executors.newSingleThreadExecutor()
    private var engine: Engine? = null
    private var active: Conversation? = null

    override fun getPluginName() = "G3MM4LiteRtLm"

    override fun getPluginSignals(): Set<SignalInfo> = setOf(
        SignalInfo("load_finished", Int::class.javaObjectType, Boolean::class.javaObjectType, String::class.java),
        SignalInfo("generation_token", Int::class.javaObjectType, String::class.java),
        SignalInfo("generation_done", Int::class.javaObjectType),
        SignalInfo("generation_failed", Int::class.javaObjectType, String::class.java),
        SignalInfo("load_stage", String::class.java),
        SignalInfo("native_log", String::class.java),
    )

    /** Checked by AndroidLlmPluginClient.ProtocolVersion; bump both when a method or signal signature changes. */
    @UsedByGodot
    fun protocolVersion(): Int = 3

    // The GPU crash marker: a file that exists only while Engine.initialize() runs on GPU, so the
    // next launch knows if the app died inside it. Taken away while the app is in the background
    // (Android killing a paused app is not a GPU crash) and put back on return.
    private val markerLock = Any()
    private var markerPath: String? = null
    private var markerPaused = false

    override fun onMainPause() {
        synchronized(markerLock) {
            markerPaused = true
            markerPath?.let { File(it).delete() }
        }
    }

    override fun onMainResume() {
        synchronized(markerLock) {
            markerPaused = false
            markerPath?.let { writeMarker(it) }
        }
    }

    private fun armMarker(path: String) = synchronized(markerLock) {
        markerPath = path
        if (!markerPaused) writeMarker(path)
    }

    private fun disarmMarker() = synchronized(markerLock) {
        markerPath?.let { File(it).delete() }
        markerPath = null
    }

    private fun writeMarker(path: String) {
        try { File(path).apply { parentFile?.mkdirs() }.writeText("GPU init") } catch (error: Throwable) { log("marker: ${error.message}") }
    }

    /**
     * initialize() takes from seconds to minutes; answers with load_finished(loadId, …), so an
     * answer to an older load (a GPU load that hung and finished late) is not taken for this one.
     * Reports load_stage "engine" (runtime starting on the backend) and "model" (reading the
     * weights) on the way. On GPU, gpuMarkerPath exists exactly while initialize() runs.
     * Sampling is per request here.
     */
    @UsedByGodot
    fun load(loadId: Int, modelPath: String, backend: String, maxNumTokens: Int, topK: Int, temperature: Double, seed: Int, cacheDir: String, gpuMarkerPath: String) {
        worker.execute {
            var created: Engine? = null
            val start = SystemClock.elapsedRealtime()
            try {
                // A phone cannot hold two copies of a 2.5 GB model: drop the old one first.
                synchronized(lock) {
                    release()
                    try { engine?.close() } finally { engine = null }
                }
                val file = File(modelPath)
                log("load: backend=$backend path=$modelPath size=${if (file.exists()) file.length() else -1} bytes maxTokens=$maxNumTokens")
                emit("load_stage", "engine")
                val selected = if (backend == "GPU") Backend.GPU() else Backend.CPU()
                val maxTokens = if (maxNumTokens > 0) maxNumTokens else null
                val cache = cacheDir.ifEmpty { activity?.cacheDir?.absolutePath }
                val config = EngineConfig(modelPath, selected, null, null, maxTokens, null, cache)
                created = Engine(config)
                val constructed = SystemClock.elapsedRealtime()
                log("load: engine object on $backend in ${constructed - start} ms; initializing")
                emit("load_stage", "model")
                val onGpu = backend == "GPU" && gpuMarkerPath.isNotEmpty()
                if (onGpu) armMarker(gpuMarkerPath)
                try { created.initialize() } finally { if (onGpu) disarmMarker() }
                val done = SystemClock.elapsedRealtime()
                log("load: initialized on $backend in ${done - constructed} ms (total ${done - start} ms)")
                synchronized(lock) { engine = created }
                emit("load_finished", loadId, true, "")
            } catch (error: Throwable) {
                try { created?.close() } catch (ignored: Throwable) { }
                val reason = error.message ?: error.toString()
                log("load: FAILED on $backend after ${SystemClock.elapsedRealtime() - start} ms: ${error.javaClass.simpleName}: $reason")
                emit("load_finished", loadId, false, reason)
            }
        }
    }

    /** Streams chunks (stream=true) or sends the whole answer as one token, then generation_done. */
    @UsedByGodot
    fun generate(requestId: Int, prompt: String, topK: Int, topP: Double, temperature: Double, seed: Int, stream: Boolean) {
        worker.execute {
            val start = SystemClock.elapsedRealtime()
            try {
                val conversation = open(topK, topP, temperature, seed)
                if (stream) {
                    var first = 0L
                    var chunks = 0
                    conversation.sendMessageAsync(prompt, object : MessageCallback {
                        override fun onMessage(message: Message) {
                            if (chunks++ == 0) first = SystemClock.elapsedRealtime()
                            emit("generation_token", requestId, message.toString())
                        }
                        override fun onDone() {
                            val end = SystemClock.elapsedRealtime()
                            val rate = if (chunks > 1 && end > first) (chunks - 1) * 1000.0 / (end - first) else 0.0
                            log("generate #$requestId (stream, prompt ${prompt.length} chars): first token ${if (chunks > 0) first - start else -1} ms, $chunks tokens, ${"%.1f".format(rate)} tokens/s, total ${end - start} ms")
                            emit("generation_done", requestId)
                        }
                        override fun onError(throwable: Throwable) {
                            log("generate #$requestId FAILED after ${SystemClock.elapsedRealtime() - start} ms: ${throwable.message}")
                            emit("generation_failed", requestId, throwable.message.toString())
                        }
                    })
                } else {
                    val text = try { conversation.sendMessage(prompt).toString() } finally { release() }
                    log("generate #$requestId (whole, prompt ${prompt.length} chars): ${text.length} chars in ${SystemClock.elapsedRealtime() - start} ms")
                    emit("generation_token", requestId, text)
                    emit("generation_done", requestId)
                }
            } catch (error: Throwable) {
                log("generate #$requestId FAILED after ${SystemClock.elapsedRealtime() - start} ms: ${error.javaClass.simpleName}: ${error.message}")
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

    /**
     * Opens Android's share sheet with plain text (the diagnostic report), so it can go out by
     * WhatsApp or mail from a phone with no cable. True when the sheet was asked for.
     */
    @UsedByGodot
    fun shareText(title: String, text: String): Boolean {
        val current = activity ?: return false
        val done = CountDownLatch(1)
        var opened = false
        current.runOnUiThread {
            try {
                val send = Intent(Intent.ACTION_SEND).apply {
                    type = "text/plain"
                    putExtra(Intent.EXTRA_SUBJECT, title)
                    putExtra(Intent.EXTRA_TEXT, text)
                }
                current.startActivity(Intent.createChooser(send, title))
                opened = true
            } catch (error: Throwable) {
                log("shareText failed: ${error.message}")
            } finally {
                done.countDown()
            }
        }
        // Answer with what really happened, so the game falls back to the clipboard if it failed.
        return done.await(3, TimeUnit.SECONDS) && opened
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

    private fun log(line: String) {
        Log.i(TAG, line)
        emit("native_log", line)
    }

    private companion object {
        const val TAG = "G3MM4LiteRtLm"
    }
}
