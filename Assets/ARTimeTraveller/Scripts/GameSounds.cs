using UnityEngine;

/// <summary>
/// Makes short sound effects in code, so the project needs no audio files.
/// Each note is a sine wave that fades out quickly, like a small bell.
/// </summary>
public static class GameSounds
{
    private const int SampleRate = 44100;

    /// <summary>Two quick rising notes for when a stone snaps into place.</summary>
    public static AudioClip CreateSnapSound()
    {
        return CreateMelody("Snap Chime", new[] { 784f, 1175f }, 0.09f, 0.35f);
    }

    /// <summary>A short rising fanfare for the restoration reveal.</summary>
    public static AudioClip CreateRevealSound()
    {
        return CreateMelody("Restoration Fanfare", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.17f, 0.28f);
    }

    /// <summary>A very short high blip, like a metal detector.</summary>
    public static AudioClip CreatePingSound()
    {
        return CreateMelody("Detector Ping", new[] { 1568f }, 0.04f, 0.3f, 35f, 0.1f);
    }

    /// <summary>A low "thunk" for lifting a stone out of the ground.</summary>
    public static AudioClip CreatePickupSound()
    {
        return CreateMelody("Stone Pickup", new[] { 294f, 440f }, 0.06f, 0.4f, 14f, 0.25f);
    }

    /// <summary>A low rising hum while the portal opens.</summary>
    public static AudioClip CreatePortalOpenSound()
    {
        return CreateSweep("Portal Hum", 110f, 330f, 1.2f, 0.35f);
    }

    /// <summary>A fast rising "whoosh" when you travel through the portal.</summary>
    public static AudioClip CreatePortalEnterSound()
    {
        return CreateSweep("Portal Whoosh", 260f, 1300f, 0.8f, 0.3f);
    }

    /// <summary>A tone that slides from one pitch to another, with a gentle wobble.</summary>
    private static AudioClip CreateSweep(string clipName, float startHz, float endHz, float duration, float volume)
    {
        int totalSamples = Mathf.RoundToInt(duration * SampleRate);
        float[] samples = new float[totalSamples];
        float phase = 0f;
        for (int i = 0; i < totalSamples; i++)
        {
            float time = i / (float)SampleRate;
            float progress = time / duration;
            float frequency = Mathf.Lerp(startHz, endHz, progress * progress);
            phase += 2f * Mathf.PI * frequency / SampleRate;
            float envelope = Mathf.Sin(Mathf.PI * progress);                    // fade in and out
            float wobble = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 9f * time); // shimmering effect
            samples[i] = Mathf.Clamp((Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 1.5f)) * envelope * wobble * volume, -1f, 1f);
        }
        AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateMelody(string clipName, float[] notes, float noteLength, float volume, float decay = 7f, float ringOut = 0.6f)
    {
        int samplesPerNote = Mathf.RoundToInt(noteLength * SampleRate);
        int ringOutSamples = Mathf.RoundToInt(ringOut * SampleRate);
        int totalSamples = samplesPerNote * notes.Length + ringOutSamples;
        float[] samples = new float[totalSamples];

        for (int note = 0; note < notes.Length; note++)
        {
            int start = note * samplesPerNote;
            for (int i = start; i < totalSamples; i++)
            {
                float time = (i - start) / (float)SampleRate;
                float fadeIn = Mathf.Clamp01(time * 300f);   // avoids a click at the start
                float fadeOut = Mathf.Exp(-time * decay);    // bell-like decay
                float wave = Mathf.Sin(2f * Mathf.PI * notes[note] * time)
                           + 0.3f * Mathf.Sin(4f * Mathf.PI * notes[note] * time);
                samples[i] += wave * fadeIn * fadeOut * volume;
            }
        }

        for (int i = 0; i < totalSamples; i++)
            samples[i] = Mathf.Clamp(samples[i], -1f, 1f);

        AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
