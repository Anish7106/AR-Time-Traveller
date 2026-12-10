using UnityEngine;

/// <summary>
/// Easing makes animations feel less robotic. t goes from 0 (start) to 1 (end).
/// </summary>
public static class Easing
{
    /// <summary>
    /// Starts fast, goes about 10% past the end, then settles back to 1. Used for things that "pop" into view.
    /// (The standard "ease out back" curve.)
    /// </summary>
    public static float OutBack(float t)
    {
        const float overshoot = 1.70158f;
        float p = t - 1f;
        return 1f + (overshoot + 1f) * p * p * p + overshoot * p * p;
    }
}
