using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Plays the short "restoration" animation once every stone is placed:
/// rubble disappears, a glowing time wave sweeps up the landmark, gold sparks rise,
/// and a decoration from that era appears on top. Uses only a few simple shapes,
/// so it runs smoothly on a phone.
/// </summary>
public class RestorationReveal : MonoBehaviour
{
    public float revealDuration = 2.2f;

    public bool IsPlaying { get; private set; }

    private RepairableStructure structure;
    private Vector3 restingScale;
    private readonly List<Transform> rubble = new List<Transform>();
    private readonly List<Vector3> rubbleScales = new List<Vector3>();
    private GameObject effectsRoot;
    private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();

    /// <summary>Remembers the landmark's normal size and finds its rubble.</summary>
    public void Setup(RepairableStructure owner)
    {
        if (structure != null)
            return; // already set up

        structure = owner;
        restingScale = transform.localScale;
        foreach (Transform child in transform)
        {
            if (child.name.StartsWith("Rubble"))
            {
                rubble.Add(child);
                rubbleScales.Add(child.localScale);
            }
        }
    }

    public void Play(LandmarkInfo info, Action onFinished)
    {
        ResetReveal();
        StartCoroutine(RevealRoutine(info, onFinished));
    }

    /// <summary>Puts the landmark back to its damaged look (used by Replay and Reset).</summary>
    public void ResetReveal()
    {
        StopAllCoroutines();
        IsPlaying = false;
        if (structure != null)
            transform.localScale = restingScale;

        for (int i = 0; i < rubble.Count; i++)
        {
            if (rubble[i] == null) continue;
            rubble[i].gameObject.SetActive(true);
            rubble[i].localScale = rubbleScales[i];
        }

        if (effectsRoot != null)
            Destroy(effectsRoot);
        effectsRoot = null;
        DestroyCreatedAssets();
    }

    private void OnDestroy()
    {
        DestroyCreatedAssets();
    }

    private IEnumerator RevealRoutine(LandmarkInfo info, Action onFinished)
    {
        IsPlaying = true;
        effectsRoot = new GameObject("Restoration Effects");
        effectsRoot.transform.SetParent(transform, false);

        Bounds bounds = GetVisibleBounds();
        float worldToLocal = 1f / Mathf.Max(0.0001f, transform.lossyScale.x);

        Material glow = CreateGlowMaterial(info.Accent);
        Material gold = FindMaterial("Repair Gold", TimeTravellerPalette.RepairGold);

        // 1. A thin glowing disc (the "time wave") that rises from the ground to the top.
        Transform wave = CreatePart(PrimitiveType.Cylinder, "Time Wave", glow, effectsRoot.transform).transform;
        float waveWidth = Mathf.Max(bounds.size.x, bounds.size.z) * 1.25f;
        wave.localScale = new Vector3(waveWidth, 0.004f, waveWidth) * worldToLocal;

        // 2. The era decoration, which starts at zero size and grows in.
        Transform ornament = BuildOrnament(info, gold).transform;
        Vector3 ornamentScale = ornament.localScale;
        ornament.localScale = Vector3.zero;

        // 3. Small gold sparks that float upwards and fade away.
        const int sparkCount = 14;
        Transform[] sparks = new Transform[sparkCount];
        Vector3[] sparkStarts = new Vector3[sparkCount];
        float sparkSize = 0.025f * worldToLocal;
        for (int i = 0; i < sparkCount; i++)
        {
            sparks[i] = CreatePart(PrimitiveType.Cube, "Spark", gold, effectsRoot.transform).transform;
            sparkStarts[i] = new Vector3(
                UnityEngine.Random.Range(bounds.min.x, bounds.max.x),
                bounds.min.y + UnityEngine.Random.Range(0f, bounds.size.y * 0.6f),
                UnityEngine.Random.Range(bounds.min.z, bounds.max.z));
            sparks[i].position = sparkStarts[i];
            sparks[i].localScale = Vector3.zero;
        }

        float time = 0f;
        while (time < revealDuration)
        {
            time += Time.deltaTime;

            // Rubble shrinks away during the first 0.4 seconds.
            float rubbleProgress = Mathf.Clamp01(time / 0.4f);
            for (int i = 0; i < rubble.Count; i++)
                if (rubble[i] != null) rubble[i].localScale = rubbleScales[i] * (1f - rubbleProgress);

            // The time wave climbs the landmark and fades in, then out.
            float waveProgress = Mathf.Clamp01(time / 1.4f);
            wave.position = new Vector3(bounds.center.x, Mathf.Lerp(bounds.min.y, bounds.max.y + 0.03f, waveProgress), bounds.center.z);
            SetAlpha(glow, info.Accent, 0.6f * Mathf.Sin(waveProgress * Mathf.PI));

            // Sparks rise, spin and shrink.
            float sparkProgress = Mathf.Clamp01((time - 0.4f) / 1.4f);
            for (int i = 0; i < sparkCount; i++)
            {
                float rise = 0.18f + 0.06f * (i % 3);
                sparks[i].position = sparkStarts[i] + Vector3.up * rise * sparkProgress;
                sparks[i].localScale = Vector3.one * sparkSize * Mathf.Sin(sparkProgress * Mathf.PI);
                sparks[i].Rotate(90f * Time.deltaTime, 140f * Time.deltaTime, 0f);
            }

            // The decoration pops in with a little overshoot.
            float ornamentProgress = Mathf.Clamp01((time - 1.0f) / 0.6f);
            ornament.localScale = ornamentScale * EaseOutBack(ornamentProgress);

            // The whole landmark "settles" with a tiny bounce. It grows from its base, so it stays on the floor.
            float bounceProgress = Mathf.Clamp01((time - 1.3f) / 0.5f);
            transform.localScale = restingScale * (1f + 0.035f * Mathf.Sin(bounceProgress * Mathf.PI));

            yield return null;
        }

        // Tidy up the temporary effects and leave the finished landmark.
        Destroy(wave.gameObject);
        foreach (Transform spark in sparks) Destroy(spark.gameObject);
        foreach (Transform piece in rubble) if (piece != null) piece.gameObject.SetActive(false);
        ornament.localScale = ornamentScale;
        transform.localScale = restingScale;

        IsPlaying = false;
        onFinished?.Invoke();
    }

    // ---------- Era decorations ----------

    private GameObject BuildOrnament(LandmarkInfo info, Material gold)
    {
        GameObject root = new GameObject("Era Decoration - " + info.Name);
        root.transform.SetParent(effectsRoot.transform, false);
        Material turquoise = FindMaterial("Temple Turquoise", TimeTravellerPalette.Turquoise);

        switch (info.Ornament)
        {
            case RevealOrnament.WingedSunDisc:
                // On the cornice above the temple gateway: a sun disc with two wings (a symbol of protection).
                root.transform.localPosition = new Vector3(0f, 1.43f, 0.37f);
                Transform disc = CreatePart(PrimitiveType.Cylinder, "Sun Disc", gold, root.transform).transform;
                disc.localRotation = Quaternion.Euler(90f, 0f, 0f);
                disc.localScale = new Vector3(0.30f, 0.02f, 0.30f);
                Transform gem = CreatePart(PrimitiveType.Cylinder, "Sun Disc Centre", turquoise, root.transform).transform;
                gem.localPosition = new Vector3(0f, 0f, 0.025f);
                gem.localRotation = Quaternion.Euler(90f, 0f, 0f);
                gem.localScale = new Vector3(0.14f, 0.01f, 0.14f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Transform wing = CreatePart(PrimitiveType.Cube, "Sun Wing", gold, root.transform).transform;
                    wing.localPosition = new Vector3(side * 0.34f, 0.02f, 0f);
                    wing.localRotation = Quaternion.Euler(0f, 0f, side * 8f);
                    wing.localScale = new Vector3(0.40f, 0.08f, 0.03f);
                }
                break;

            case RevealOrnament.GoldenCapstone:
                // Covers the obelisk's pyramid tip: gilded, as the real ones were.
                root.transform.localPosition = new Vector3(0f, 2.395f, 0f);
                GameObject cap = new GameObject("Gilded Capstone", typeof(MeshFilter), typeof(MeshRenderer));
                cap.transform.SetParent(root.transform, false);
                cap.transform.localScale = new Vector3(0.25f, 0.21f, 0.25f);
                Mesh pyramid = CreatePyramidMesh();
                createdAssets.Add(pyramid);
                cap.GetComponent<MeshFilter>().sharedMesh = pyramid;
                cap.GetComponent<MeshRenderer>().sharedMaterial = gold;
                break;

            case RevealOrnament.RomanInscription:
                // In the frame on the attic of the arch: a stone plaque carved with SPQR ("the Senate and People of Rome").
                root.transform.localPosition = new Vector3(0f, 2.22f, 0.43f);
                Material stone = structure != null && structure.repairedMaterial != null ? structure.repairedMaterial : gold;
                Transform plaque = CreatePart(PrimitiveType.Cube, "Inscription Plaque", stone, root.transform).transform;
                plaque.localScale = new Vector3(1.05f, 0.28f, 0.08f);
                Transform trim = CreatePart(PrimitiveType.Cube, "Plaque Gold Trim", gold, root.transform).transform;
                trim.localPosition = new Vector3(0f, -0.16f, 0f);
                trim.localScale = new Vector3(1.12f, 0.04f, 0.10f);

                GameObject textObject = new GameObject("SPQR Letters", typeof(RectTransform));
                textObject.transform.SetParent(root.transform, false);
                textObject.transform.localPosition = new Vector3(0f, 0f, 0.05f);
                textObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // face the player (+Z)
                TextMeshPro letters = textObject.AddComponent<TextMeshPro>();
                letters.rectTransform.sizeDelta = new Vector2(0.9f, 0.22f);
                letters.font = TMP_Settings.defaultFontAsset;
                letters.text = "SPQR";
                letters.fontStyle = FontStyles.Bold;
                letters.alignment = TextAlignmentOptions.Center;
                letters.color = TimeTravellerPalette.RepairGold;
                letters.enableAutoSizing = true;
                letters.fontSizeMin = 0.1f;
                letters.fontSizeMax = 10f;
                break;
        }

        return root;
    }

    /// <summary>A four-sided pyramid with its base at y = 0 and tip at y = 1.</summary>
    public static Mesh CreatePyramidMesh()
    {
        Vector3 a = new Vector3(-0.5f, 0f, -0.5f);
        Vector3 b = new Vector3(0.5f, 0f, -0.5f);
        Vector3 c = new Vector3(0.5f, 0f, 0.5f);
        Vector3 d = new Vector3(-0.5f, 0f, 0.5f);
        Vector3 top = new Vector3(0f, 1f, 0f);

        Mesh mesh = new Mesh { name = "Capstone Pyramid" };
        // Each side gets its own three corners so the faces look sharp, not smooth.
        mesh.vertices = new[] { a, top, b, b, top, c, c, top, d, d, top, a };
        mesh.triangles = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // ---------- Helpers ----------

    private GameObject CreatePart(PrimitiveType shape, string partName, Material material, Transform parent)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = partName;
        Destroy(part.GetComponent<Collider>()); // effects must never block touches on the stones
        part.transform.SetParent(parent, false);
        Renderer partRenderer = part.GetComponent<Renderer>();
        partRenderer.sharedMaterial = material;
        partRenderer.shadowCastingMode = ShadowCastingMode.Off;
        return part;
    }

    private Bounds GetVisibleBounds()
    {
        Bounds bounds = new Bounds(transform.position, Vector3.one * 0.1f);
        bool first = true;
        foreach (Renderer part in GetComponentsInChildren<Renderer>())
        {
            if (!part.enabled || part.name.StartsWith("Rubble")) continue; // dig mounds are spread around the room
            if (first) { bounds = part.bounds; first = false; }
            else bounds.Encapsulate(part.bounds);
        }
        return bounds;
    }

    /// <summary>Reuses a material already on the landmark (for example "Repair Gold"), or makes a plain one.</summary>
    private Material FindMaterial(string materialName, Color fallbackColor)
    {
        foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
        {
            Material shared = part.sharedMaterial;
            if (shared != null && shared.name.StartsWith(materialName))
                return shared;
        }

        Material copy = MakeMaterialCopy();
        if (copy.HasProperty("_BaseMap")) copy.SetTexture("_BaseMap", null);
        if (copy.HasProperty("_BumpMap")) copy.SetTexture("_BumpMap", null);
        if (copy.HasProperty("_OcclusionMap")) copy.SetTexture("_OcclusionMap", null);
        copy.DisableKeyword("_NORMALMAP");
        copy.DisableKeyword("_OCCLUSIONMAP");
        copy.SetColor("_BaseColor", fallbackColor);
        return copy;
    }

    /// <summary>Copies the see-through glowing-gap material and tints it with the era colour.</summary>
    private Material CreateGlowMaterial(Color accent)
    {
        Material source = null;
        if (structure != null && structure.slotIndicators != null && structure.slotIndicators.Length > 0 && structure.slotIndicators[0] != null)
            source = structure.slotIndicators[0].sharedMaterial;

        Material glow = source != null ? new Material(source) : MakeMaterialCopy();
        createdAssets.Add(glow);
        SetAlpha(glow, accent, 0f);
        return glow;
    }

    private Material MakeMaterialCopy()
    {
        Material source = structure != null ? structure.repairedMaterial : null;
        Material copy = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        createdAssets.Add(copy);
        return copy;
    }

    private static void SetAlpha(Material material, Color color, float alpha)
    {
        color.a = alpha;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        else material.color = color;
    }

    private static float EaseOutBack(float t)
    {
        const float overshoot = 1.70158f;
        float p = t - 1f;
        return 1f + (overshoot + 1f) * p * p * p + overshoot * p * p;
    }

    private void DestroyCreatedAssets()
    {
        foreach (UnityEngine.Object asset in createdAssets)
            if (asset != null) Destroy(asset);
        createdAssets.Clear();
    }
}
