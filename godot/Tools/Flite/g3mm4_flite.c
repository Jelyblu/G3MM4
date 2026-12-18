/*
 * g3mm4_flite: the few calls G3MM4 needs from Flite (festvox/flite), so C# can P/Invoke one small
 * library instead of Flite's whole API. Built by build_flite.sh, loaded by Game/Speech/FliteSynthesizer.cs.
 *
 * Flite is not thread-safe and the features set here live on the shared voice, so the caller
 * serializes every call (FliteSynthesizer holds one lock).
 */
#include <setjmp.h>
#include <stdlib.h>
#include <string.h>
#include "flite.h"

#define G3MM4_EXPORT __attribute__((visibility("default")))

/* Bump with any change to the exported calls; FliteSynthesizer.Abi must match or the game falls back to the OS voices. */
#define G3MM4_FLITE_ABI 1

cst_voice *register_cmu_us_slt(const char *voxdir);
cst_voice *register_cmu_us_rms(const char *voxdir);
cst_voice *register_cmu_us_awb(const char *voxdir);
cst_voice *register_cmu_us_kal16(const char *voxdir);

typedef struct
{
    const char *name;
    cst_voice *voice;
    /* What the voice sets itself, restored when a speaker asks for "the voice's own". */
    int has_f0;
    float f0;
    int has_stretch;
    float stretch;
} g3mm4_voice;

static g3mm4_voice voices[] = {
    { "slt", NULL }, { "rms", NULL }, { "awb", NULL }, { "kal16", NULL },
};
#define VOICE_COUNT ((int)(sizeof(voices) / sizeof(voices[0])))

static int initialized = 0;

static void remember(g3mm4_voice *v)
{
    v->has_f0 = feat_present(v->voice->features, "int_f0_target_mean");
    if (v->has_f0) v->f0 = feat_float(v->voice->features, "int_f0_target_mean");
    v->has_stretch = feat_present(v->voice->features, "duration_stretch");
    if (v->has_stretch) v->stretch = feat_float(v->voice->features, "duration_stretch");
}

/* Registers the voices; safe to call again. Returns how many voices are ready. */
G3MM4_EXPORT int g3mm4_flite_init(void)
{
    int i, ready = 0;
    if (!initialized)
    {
        flite_init();
        voices[0].voice = register_cmu_us_slt(NULL);
        voices[1].voice = register_cmu_us_rms(NULL);
        voices[2].voice = register_cmu_us_awb(NULL);
        voices[3].voice = register_cmu_us_kal16(NULL);
        for (i = 0; i < VOICE_COUNT; i++)
            if (voices[i].voice) remember(&voices[i]);
        initialized = 1;
    }
    for (i = 0; i < VOICE_COUNT; i++)
        if (voices[i].voice) ready++;
    return ready;
}

G3MM4_EXPORT int g3mm4_flite_abi(void) { return G3MM4_FLITE_ABI; }

G3MM4_EXPORT int g3mm4_flite_voice_count(void) { return VOICE_COUNT; }

/* The name of voice <index> ("slt"...), or NULL past the end or if it failed to register. */
G3MM4_EXPORT const char *g3mm4_flite_voice_name(int index)
{
    if (index < 0 || index >= VOICE_COUNT || !voices[index].voice) return NULL;
    return voices[index].name;
}

static void set_or_restore(cst_voice *voice, const char *feature, float wanted, int has_own, float own)
{
    if (wanted > 0.0f) feat_set_float(voice->features, feature, wanted);
    else if (has_own) feat_set_float(voice->features, feature, own);
    else feat_remove(voice->features, feature);
}

/*
 * Synthesizes UTF-8 <text> with <voice_name>. f0_mean (Hz) and duration_stretch (>1 is slower)
 * are the flite --setf features int_f0_target_mean and duration_stretch; 0 or less keeps the
 * voice's own. On success returns the number of 16-bit mono samples, stores a buffer the caller
 * frees with g3mm4_flite_free in *samples and the rate in *sample_rate. Returns -1 for an unknown
 * voice or before init, -2 when Flite produced nothing or hit an error (Flite's errors call
 * exit() unless cst_errjmp is set, which would take the whole game down).
 */
G3MM4_EXPORT int g3mm4_flite_synth(const char *text, const char *voice_name, float f0_mean,
                                   float duration_stretch, short **samples, int *sample_rate)
{
    int i, count;
    g3mm4_voice *v = NULL;
    cst_wave *volatile wave = NULL;
    jmp_buf on_error;
    jmp_buf *previous = cst_errjmp;

    if (samples) *samples = NULL;
    if (sample_rate) *sample_rate = 0;
    if (!initialized || !text || !voice_name || !samples || !sample_rate) return -1;
    for (i = 0; i < VOICE_COUNT; i++)
        if (voices[i].voice && strcmp(voices[i].name, voice_name) == 0) v = &voices[i];
    if (!v) return -1;

    set_or_restore(v->voice, "int_f0_target_mean", f0_mean, v->has_f0, v->f0);
    set_or_restore(v->voice, "duration_stretch", duration_stretch, v->has_stretch, v->stretch);

    /* Memory of an utterance abandoned by the longjmp leaks; a rare error is still better than exit(). */
    cst_errjmp = &on_error;
    if (setjmp(on_error) == 0) wave = flite_text_to_wave(text, v->voice);
    cst_errjmp = previous;
    if (!wave) return -2;
    count = cst_wave_num_samples(wave) * cst_wave_num_channels(wave);
    if (count <= 0)
    {
        delete_wave(wave);
        return -2;
    }
    *samples = (short *)malloc(sizeof(short) * count);
    if (!*samples)
    {
        delete_wave(wave);
        return -2;
    }
    memcpy(*samples, wave->samples, sizeof(short) * count);
    *sample_rate = cst_wave_sample_rate(wave);
    delete_wave(wave);
    return count;
}

G3MM4_EXPORT void g3mm4_flite_free(short *samples) { free(samples); }
