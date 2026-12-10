using UnityEngine;

/// <summary>
/// Short phone vibrations, so fitting a stone feels like it really clicks into place.
/// Uses Android's own vibration API, which lets us choose how long and how strong each buzz is.
/// Does nothing in the Unity editor.
/// </summary>
public static class Haptics
{
    /// <summary>One short, light tap when a stone locks into its gap.</summary>
    public static void StoneFitted()
    {
        // Timings in milliseconds: wait 0, then buzz 40. Strengths go from 0 (off) to 255 (strongest).
        Vibrate(new long[] { 0, 40 }, new[] { 0, 170 });
    }

    /// <summary>Two quick taps and one long, strong buzz when the whole landmark is restored.</summary>
    public static void LandmarkRestored()
    {
        Vibrate(new long[] { 0, 60, 90, 60, 90, 260 }, new[] { 0, 200, 0, 200, 0, 255 });
    }

    private static void Vibrate(long[] timings, int[] strengths)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            // Ask Android for its vibrator and play our pattern once (-1 = do not repeat).
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaObject vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
            using (var vibrationEffect = new AndroidJavaClass("android.os.VibrationEffect"))
            using (AndroidJavaObject pattern = vibrationEffect.CallStatic<AndroidJavaObject>("createWaveform", timings, strengths, -1))
            {
                vibrator.Call("vibrate", pattern);
            }
        }
        catch (System.Exception)
        {
            // Simple fallback. This line also tells Unity to add the vibrate permission to the app.
            Handheld.Vibrate();
        }
#endif
    }
}
