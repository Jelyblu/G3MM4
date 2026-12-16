package com.g3mm4.inference;

import com.google.ai.edge.litertlm.Backend;
import com.google.ai.edge.litertlm.Conversation;
import com.google.ai.edge.litertlm.ConversationConfig;
import com.google.ai.edge.litertlm.Engine;
import com.google.ai.edge.litertlm.EngineConfig;
import com.google.ai.edge.litertlm.Message;
import com.google.ai.edge.litertlm.MessageCallback;
import com.google.ai.edge.litertlm.SamplerConfig;
import java.util.Collections;

/**
 * Thin Java facade over the LiteRT-LM Kotlin API (litertlm-android 0.18.0).
 * Unity's JNI bridge only sees strings and numbers here, so the C# side never
 * has to build Kotlin data classes or pass nulls through AndroidJavaObject.
 *
 * Every request opens a fresh Conversation: the game always sends the full
 * prompt, so a long-lived conversation would pile old turns into the context.
 */
public final class LiteRtLmBridge {

    /** Implemented in C# with AndroidJavaProxy. */
    public interface Listener {
        void onToken(String token);
        void onDone();
        void onError(String message);
    }

    private final Object lock = new Object();
    private Engine engine;
    private Conversation active;

    /** Blocking: initialize() can take several seconds. Call it off the UI thread. */
    public void load(String modelPath, String backend, int maxNumTokens, String cacheDir) {
        Backend selected = "GPU".equals(backend) ? new Backend.GPU() : new Backend.CPU();
        Integer maxTokens = maxNumTokens > 0 ? Integer.valueOf(maxNumTokens) : null;
        EngineConfig config = new EngineConfig(modelPath, selected, null, null, maxTokens, null, cacheDir);
        Engine created = new Engine(config);
        created.initialize();
        synchronized (lock) {
            engine = created;
        }
    }

    public String generate(String prompt, int topK, double topP, double temperature, int seed) {
        Conversation conversation = open(topK, topP, temperature, seed);
        try {
            return conversation.sendMessage(prompt).toString();
        } finally {
            release();
        }
    }

    /** Streams chunks to the listener. Call release() once onDone or onError fired. */
    public void generateAsync(String prompt, int topK, double topP, double temperature, int seed,
                              final Listener listener) {
        Conversation conversation = open(topK, topP, temperature, seed);
        conversation.sendMessageAsync(prompt, new MessageCallback() {
            @Override public void onMessage(Message message) { listener.onToken(message.toString()); }
            @Override public void onDone() { listener.onDone(); }
            @Override public void onError(Throwable error) { listener.onError(String.valueOf(error.getMessage())); }
        });
    }

    public void cancel() {
        synchronized (lock) {
            if (active != null) active.cancelProcess();
        }
    }

    /** Closes the current conversation, if any. Safe to call twice. */
    public void release() {
        synchronized (lock) {
            if (active == null) return;
            try { active.close(); } catch (RuntimeException ignored) { }
            active = null;
        }
    }

    public void close() {
        synchronized (lock) {
            release();
            if (engine != null) {
                engine.close();
                engine = null;
            }
        }
    }

    private Conversation open(int topK, double topP, double temperature, int seed) {
        synchronized (lock) {
            if (engine == null) throw new IllegalStateException("LiteRT-LM model is not loaded.");
            release();
            SamplerConfig sampler = new SamplerConfig(topK, topP, temperature, seed);
            ConversationConfig config = new ConversationConfig(
                    null, Collections.<Message>emptyList(), Collections.emptyList(), sampler);
            active = engine.createConversation(config);
            return active;
        }
    }
}
