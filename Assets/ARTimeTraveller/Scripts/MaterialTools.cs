using UnityEngine;

/// <summary>
/// Makes plain-coloured materials at runtime by copying a material the game already uses.
/// Copying keeps the same shader, so it is guaranteed to work in the Android build.
/// Remember to Destroy() materials you create when you no longer need them.
/// </summary>
public static class MaterialTools
{
    /// <summary>A solid (non see-through) material in one colour, with no texture.</summary>
    public static Material MakeSolid(Material source, Color colour)
    {
        Material copy = new Material(source);
        if (copy.HasProperty("_BaseMap")) copy.SetTexture("_BaseMap", null);
        if (copy.HasProperty("_BumpMap")) copy.SetTexture("_BumpMap", null);
        if (copy.HasProperty("_OcclusionMap")) copy.SetTexture("_OcclusionMap", null);
        copy.DisableKeyword("_NORMALMAP");
        copy.DisableKeyword("_OCCLUSIONMAP");
        if (copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness", 0.25f);
        SetColour(copy, colour, 1f);
        return copy;
    }

    /// <summary>A glowing see-through material, copied from a transparent source (the glowing gap material).</summary>
    public static Material MakeGlow(Material transparentSource, Color colour, float alpha)
    {
        Material copy = new Material(transparentSource);
        SetColour(copy, colour, alpha);
        return copy;
    }

    public static void SetColour(Material material, Color colour, float alpha)
    {
        colour.a = alpha;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", colour);
        else material.color = colour;
    }
}
