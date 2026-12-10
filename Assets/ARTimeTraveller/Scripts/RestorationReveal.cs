using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Plays the short "restoration" animation once every stone is placed:
/// the rubble disappears, a glowing "time wave" sweeps up the landmark, gold sparks rise,
/// the era decoration (EraDecoration) pops in, and the landmark settles with a small bounce.
/// Added to each landmark by RepairMissionController.
/// </summary>
public class RestorationReveal : MonoBehaviour
{
    public float revealDuration = 2.2f;

    private RepairableStructure structure;
    private Vector3 restingScale;
    private List<Transform> rubble = new List<Transform>();
    private List<Vector3> rubbleScales = new List<Vector3>();
    private GameObject effects;                               // holds everything this script creates
    private List<Material> materials = new List<Material>(); // materials made here, destroyed when done

    /// <summary>Remembers the landmark's normal size and finds its rubble (and the dirt mounds over buried stones).</summary>
    public void Setup(RepairableStructure owner)
    {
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

    /// <summary>Plays the animation, then calls onFinished.</summary>
    public void Play(LandmarkInfo info, System.Action onFinished)
    {
        ResetReveal();
        StartCoroutine(RevealRoutine(info, onFinished));
    }

    /// <summary>Puts the landmark back to its damaged look (used by Replay and Reset).</summary>
    public void ResetReveal()
    {
        StopAllCoroutines();
        transform.localScale = restingScale;
        for (int i = 0; i < rubble.Count; i++)
        {
            rubble[i].gameObject.SetActive(true);
            rubble[i].localScale = rubbleScales[i];
        }
        if (effects != null) Destroy(effects);
        DestroyMaterials();
    }

    private void OnDestroy()
    {
        DestroyMaterials();
    }

    private IEnumerator RevealRoutine(LandmarkInfo info, System.Action onFinished)
    {
        effects = new GameObject("Restoration Effects");
        effects.transform.SetParent(transform, false);

        Bounds bounds = GetLandmarkBounds();
        float worldToLocal = 1f / transform.lossyScale.x; // turns metres into the landmark's own units

        // Materials: plain colours copied from the landmark's stone, and a glow copied from the glowing gaps.
        Material gold = MakeMaterial(MaterialTools.MakeSolid(structure.repairedMaterial, TimeTravellerPalette.RepairGold));
        Material turquoise = MakeMaterial(MaterialTools.MakeSolid(structure.repairedMaterial, TimeTravellerPalette.Turquoise));
        Material glow = MakeMaterial(MaterialTools.MakeGlow(structure.slotIndicators[0].sharedMaterial, info.Accent, 0f));

        // 1. A thin glowing disc (the "time wave") that rises from the ground to the top.
        Transform wave = CreatePart(PrimitiveType.Cylinder, "Time Wave", glow);
        float waveWidth = Mathf.Max(bounds.size.x, bounds.size.z) * 1.25f;
        wave.localScale = new Vector3(waveWidth, 0.004f, waveWidth) * worldToLocal;

        // 2. The era decoration, which starts at zero size and grows in.
        Transform decoration = EraDecoration.Build(info, effects.transform, gold, turquoise, structure.repairedMaterial).transform;
        Vector3 decorationScale = decoration.localScale;
        decoration.localScale = Vector3.zero;

        // 3. Small gold sparks at random spots on the landmark, which will float upwards.
        Transform[] sparks = new Transform[14];
        Vector3[] sparkStarts = new Vector3[sparks.Length];
        float sparkSize = 0.025f * worldToLocal;
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i] = CreatePart(PrimitiveType.Cube, "Spark", gold);
            float x = Random.Range(bounds.min.x, bounds.max.x);
            float y = bounds.min.y + Random.Range(0f, bounds.size.y * 0.6f);
            float z = Random.Range(bounds.min.z, bounds.max.z);
            sparkStarts[i] = new Vector3(x, y, z);
            sparks[i].position = sparkStarts[i];
            sparks[i].localScale = Vector3.zero;
        }

        // Every frame, move each effect a little. Each one has its own start time and length.
        float time = 0f;
        while (time < revealDuration)
        {
            time += Time.deltaTime;

            // Rubble shrinks away during the first 0.4 seconds.
            float rubbleProgress = Mathf.Clamp01(time / 0.4f);
            for (int i = 0; i < rubble.Count; i++) rubble[i].localScale = rubbleScales[i] * (1f - rubbleProgress);

            // The time wave climbs the landmark in 1.4 seconds, fading in and then out.
            float waveProgress = Mathf.Clamp01(time / 1.4f);
            float waveHeight = Mathf.Lerp(bounds.min.y, bounds.max.y + 0.03f, waveProgress);
            wave.position = new Vector3(bounds.center.x, waveHeight, bounds.center.z);
            MaterialTools.SetColour(glow, info.Accent, 0.6f * Mathf.Sin(waveProgress * Mathf.PI));

            // Sparks rise, grow then shrink, and spin.
            float sparkProgress = Mathf.Clamp01((time - 0.4f) / 1.4f);
            for (int i = 0; i < sparks.Length; i++)
            {
                float rise = 0.18f + 0.06f * (i % 3); // three different heights
                sparks[i].position = sparkStarts[i] + Vector3.up * rise * sparkProgress;
                sparks[i].localScale = Vector3.one * sparkSize * Mathf.Sin(sparkProgress * Mathf.PI);
                sparks[i].Rotate(90f * Time.deltaTime, 140f * Time.deltaTime, 0f);
            }

            // The decoration pops in with a little overshoot.
            float decorationProgress = Mathf.Clamp01((time - 1.0f) / 0.6f);
            decoration.localScale = decorationScale * Easing.OutBack(decorationProgress);

            // The whole landmark grows 3.5% and back (it grows from its base, so it stays on the floor).
            float bounceProgress = Mathf.Clamp01((time - 1.3f) / 0.5f);
            transform.localScale = restingScale * (1f + 0.035f * Mathf.Sin(bounceProgress * Mathf.PI));

            yield return null;
        }

        // Tidy up the temporary effects and leave the finished landmark with its decoration.
        Destroy(wave.gameObject);
        foreach (Transform spark in sparks) Destroy(spark.gameObject);
        foreach (Transform piece in rubble) piece.gameObject.SetActive(false);
        decoration.localScale = decorationScale;
        transform.localScale = restingScale;

        onFinished();
    }

    /// <summary>A simple shape inside the effects object, with no collider (effects must never block taps).</summary>
    private Transform CreatePart(PrimitiveType shape, string partName, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = partName;
        Destroy(part.GetComponent<Collider>());
        part.transform.SetParent(effects.transform, false);
        Renderer partRenderer = part.GetComponent<Renderer>();
        partRenderer.sharedMaterial = material;
        partRenderer.shadowCastingMode = ShadowCastingMode.Off;
        return part.transform;
    }

    /// <summary>The box around the visible landmark (not the dirt mounds, which are spread around the room).</summary>
    private Bounds GetLandmarkBounds()
    {
        Bounds bounds = new Bounds(transform.position, Vector3.one * 0.1f);
        bool first = true;
        foreach (Renderer part in GetComponentsInChildren<Renderer>())
        {
            if (!part.enabled || part.name.StartsWith("Rubble")) continue;
            if (first)
            {
                bounds = part.bounds;
                first = false;
            }
            else
            {
                bounds.Encapsulate(part.bounds);
            }
        }
        return bounds;
    }

    /// <summary>Remembers a material made by this script, so it can be destroyed later.</summary>
    private Material MakeMaterial(Material material)
    {
        materials.Add(material);
        return material;
    }

    private void DestroyMaterials()
    {
        foreach (Material material in materials) Destroy(material);
        materials.Clear();
    }
}
