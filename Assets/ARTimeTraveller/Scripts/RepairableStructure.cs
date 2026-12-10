using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Tracks the loose stones of one landmark and fits each one into its matching glowing gap.
/// The PieceCarrier script moves the stones; this script remembers where they started,
/// which ones are fitted, and plays the fitting animation.
/// </summary>
public class RepairableStructure : MonoBehaviour
{
    public Transform[] repairPieces = Array.Empty<Transform>();
    public Transform[] targetSlots = Array.Empty<Transform>();
    public Renderer[] slotIndicators = Array.Empty<Renderer>();
    public string[] repairNames = Array.Empty<string>();
    public Material damagedMaterial;
    public Material repairedMaterial;
    public Material[] pieceRepairedMaterials; // optional: a different fitted material for some stones
    public float snapDistance = 0.22f;
    public int levelIndex = 1;
    public string levelTitle = "ANCIENT EGYPTIAN TEMPLE";
    public string levelInstructions = "Find the scattered stones and fit them into the glowing gaps.";

    public event Action<int> PieceSnapped;

    public int RepairsDone { get; private set; }
    public int TotalRepairs => repairPieces == null ? 0 : repairPieces.Length;
    public bool IsComplete => TotalRepairs > 0 && RepairsDone >= TotalRepairs;
    public int StonesLeft => TotalRepairs - RepairsDone;

    /// <summary>The stone the player is carrying, or -1. Set by PieceCarrier.</summary>
    public int CarriedPieceIndex { get; set; } = -1;

    /// <summary>True while a stone is gliding into its gap.</summary>
    public bool IsFitting { get; private set; }

    private Vector3[] startingPositions;
    private Quaternion[] startingRotations;
    private Vector3[] startingScales;
    private Vector3[] slotScales;
    private bool[] snapped;

    private void Awake()
    {
        CacheStartingPositions();
        CacheSlotScales();
        ResetRepairs();
    }

    private void Update()
    {
        PulseCarriedPieceGap();
    }

    public bool IsPieceSnapped(int index) => snapped != null && index >= 0 && index < snapped.Length && snapped[index];

    public string PieceName(int index) => repairNames != null && index >= 0 && index < repairNames.Length ? repairNames[index] : "a stone";

    public Vector3 GetNormalScale(int index) => startingScales[index];

    /// <summary>How far (in metres) a stone is from its glowing gap.</summary>
    public float DistanceToGap(int index)
    {
        return Vector3.Distance(repairPieces[index].position, targetSlots[index].position);
    }

    /// <summary>Changes where a stone starts (used when the stones are buried around the room).</summary>
    public void SetStartPose(int index, Vector3 worldPosition, Quaternion worldRotation)
    {
        startingPositions[index] = transform.InverseTransformPoint(worldPosition);
        startingRotations[index] = Quaternion.Inverse(transform.rotation) * worldRotation;
        repairPieces[index].localPosition = startingPositions[index];
        repairPieces[index].localRotation = startingRotations[index];
    }

    /// <summary>Puts every stone back where it started and shows the glowing gaps again.</summary>
    public void ResetRepairs()
    {
        if (repairPieces == null)
            return;

        CacheStartingPositions();
        StopAllCoroutines(); // stop any fitting animation before moving stones back
        IsFitting = false;
        CarriedPieceIndex = -1;
        RepairsDone = 0;
        snapped = new bool[repairPieces.Length];
        RestoreSlotScales();

        for (int i = 0; i < repairPieces.Length; i++)
        {
            if (repairPieces[i] != null && startingPositions != null && i < startingPositions.Length)
            {
                repairPieces[i].localPosition = startingPositions[i];
                repairPieces[i].localRotation = startingRotations[i];
                repairPieces[i].localScale = startingScales[i];
            }

            Renderer pieceRenderer = repairPieces[i] != null ? repairPieces[i].GetComponent<Renderer>() : null;
            if (pieceRenderer != null && damagedMaterial != null)
                pieceRenderer.sharedMaterial = damagedMaterial;

            if (slotIndicators != null && i < slotIndicators.Length && slotIndicators[i] != null)
                slotIndicators[i].enabled = true;
        }
    }

    /// <summary>Glides a stone smoothly into its gap, then locks it in place.</summary>
    public void FitPiece(int index)
    {
        if (IsFitting || IsPieceSnapped(index)) return;
        StartCoroutine(GlideIntoGap(index));
    }

    private IEnumerator GlideIntoGap(int index)
    {
        IsFitting = true;
        CarriedPieceIndex = -1;
        Transform piece = repairPieces[index];
        Transform target = targetSlots[index];
        Vector3 startPosition = piece.position;
        Quaternion startRotation = piece.rotation;
        Vector3 startScale = piece.localScale;

        const float duration = 0.3f;
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, time / duration);
            piece.SetPositionAndRotation(Vector3.Lerp(startPosition, target.position, t), Quaternion.Slerp(startRotation, target.rotation, t));
            piece.localScale = Vector3.Lerp(startScale, startingScales[index], t);
            yield return null;
        }

        IsFitting = false;
        SnapPiece(index);
    }

    /// <summary>The material a stone gets once it is fitted. A stone can have its own (for example a carved panel); otherwise the landmark's stone.</summary>
    private Material RepairedMaterialFor(int index)
    {
        if (pieceRepairedMaterials != null && index < pieceRepairedMaterials.Length && pieceRepairedMaterials[index] != null)
            return pieceRepairedMaterials[index];
        return repairedMaterial;
    }

    private void SnapPiece(int index)
    {
        Transform piece = repairPieces[index];
        Transform target = targetSlots[index];
        piece.SetPositionAndRotation(target.position, target.rotation);

        Renderer pieceRenderer = piece.GetComponent<Renderer>();
        Renderer slotRenderer = slotIndicators != null && index < slotIndicators.Length ? slotIndicators[index] : null;
        if (pieceRenderer != null && slotRenderer != null)
            pieceRenderer.sharedMaterial = RepairedMaterialFor(index) ?? slotRenderer.sharedMaterial;

        if (slotRenderer != null)
            slotRenderer.enabled = false;
        if (slotScales != null && index < slotScales.Length)
            target.localScale = slotScales[index];

        snapped[index] = true;
        RepairsDone++;
        StartCoroutine(PopPiece(piece, startingScales[index]));
        PieceSnapped?.Invoke(RepairsDone);
    }

    /// <summary>Makes a stone briefly grow and shrink back, so the player sees it lock in.</summary>
    private IEnumerator PopPiece(Transform piece, Vector3 normalScale)
    {
        const float duration = 0.25f;
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            piece.localScale = normalScale * (1f + 0.18f * (1f - time / duration));
            yield return null;
        }
        piece.localScale = normalScale;
    }

    /// <summary>While a stone is carried, its matching glowing gap gently pulses to show where it goes.</summary>
    private void PulseCarriedPieceGap()
    {
        if (slotScales == null || snapped == null || targetSlots == null) return;
        for (int i = 0; i < targetSlots.Length && i < slotScales.Length && i < snapped.Length; i++)
        {
            if (snapped[i] || targetSlots[i] == null) continue;
            float pulse = i == CarriedPieceIndex ? 1f + 0.12f * (0.5f + 0.5f * Mathf.Sin(Time.time * 8f)) : 1f;
            targetSlots[i].localScale = slotScales[i] * pulse;
        }
    }

    private void CacheSlotScales()
    {
        if (targetSlots == null) return;
        slotScales = new Vector3[targetSlots.Length];
        for (int i = 0; i < targetSlots.Length; i++)
            if (targetSlots[i] != null) slotScales[i] = targetSlots[i].localScale;
    }

    private void RestoreSlotScales()
    {
        if (slotScales == null) return;
        for (int i = 0; i < targetSlots.Length && i < slotScales.Length; i++)
            if (targetSlots[i] != null) targetSlots[i].localScale = slotScales[i];
    }

    private void CacheStartingPositions()
    {
        if (repairPieces == null)
            return;

        if (startingPositions != null && startingPositions.Length == repairPieces.Length)
            return;

        startingPositions = new Vector3[repairPieces.Length];
        startingRotations = new Quaternion[repairPieces.Length];
        startingScales = new Vector3[repairPieces.Length];

        for (int i = 0; i < repairPieces.Length; i++)
        {
            if (repairPieces[i] == null)
                continue;

            startingPositions[i] = repairPieces[i].localPosition;
            startingRotations[i] = repairPieces[i].localRotation;
            startingScales[i] = repairPieces[i].localScale;
        }
    }
}
