using System.Collections;
using UnityEngine;

/// <summary>
/// Attach to the root of each landmark prefab. It knows which loose stone belongs in which glowing gap,
/// remembers where the stones started, and fits a stone into its gap with a short animation.
/// (PieceCarrier moves the stones; this script does the fitting.)
/// The Landmark Builder fills in these lists, in the same order: stone 0 goes in gap 0, and so on.
/// </summary>
public class RepairableStructure : MonoBehaviour
{
    public Transform[] repairPieces;          // the 5 loose stones
    public Transform[] targetSlots;           // the 5 glowing gaps
    public Renderer[] slotIndicators;         // the gaps' renderers (hidden once a stone is fitted)
    public string[] repairNames;              // names for messages, for example "the gate lintel"
    public Material damagedMaterial;          // cracked look of a loose stone
    public Material repairedMaterial;         // clean stone after fitting
    public Material[] pieceRepairedMaterials; // optional: a different fitted material for some stones (carved panels)
    public int levelIndex = 1;
    public string levelTitle = "ANCIENT EGYPTIAN TEMPLE";

    /// <summary>Raised each time a stone is fitted, with the number fitted so far.</summary>
    public event System.Action<int> PieceSnapped;

    public int RepairsDone { get; private set; }
    public bool IsFitting { get; private set; }       // true while a stone is gliding into its gap
    public int CarriedPieceIndex { get; set; }        // the stone being carried, or -1 (set by PieceCarrier)

    public int TotalRepairs { get { return repairPieces.Length; } }
    public int StonesLeft { get { return TotalRepairs - RepairsDone; } }
    public bool IsComplete { get { return RepairsDone >= TotalRepairs; } }

    private Vector3[] startingPositions;
    private Quaternion[] startingRotations;
    private Vector3[] startingScales;
    private Vector3[] slotScales;
    private bool[] snapped;

    private void Awake()
    {
        // Remember where every stone starts and how big every gap is, so the level can be reset.
        int count = repairPieces.Length;
        startingPositions = new Vector3[count];
        startingRotations = new Quaternion[count];
        startingScales = new Vector3[count];
        slotScales = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            startingPositions[i] = repairPieces[i].localPosition;
            startingRotations[i] = repairPieces[i].localRotation;
            startingScales[i] = repairPieces[i].localScale;
            slotScales[i] = targetSlots[i].localScale;
        }
        ResetRepairs();
    }

    private void Update()
    {
        // While a stone is carried, its matching gap gently pulses to show where it goes.
        for (int i = 0; i < targetSlots.Length; i++)
        {
            if (snapped[i]) continue;
            float pulse = 1f;
            if (i == CarriedPieceIndex) pulse = 1f + 0.12f * (0.5f + 0.5f * Mathf.Sin(Time.time * 8f));
            targetSlots[i].localScale = slotScales[i] * pulse;
        }
    }

    public bool IsPieceSnapped(int index) { return snapped[index]; }
    public string PieceName(int index) { return repairNames[index]; }
    public Vector3 GetNormalScale(int index) { return startingScales[index]; }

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

    /// <summary>Puts every stone back where it started, cracked again, and shows the glowing gaps.</summary>
    public void ResetRepairs()
    {
        StopAllCoroutines(); // stop any fitting animation before moving stones back
        IsFitting = false;
        CarriedPieceIndex = -1;
        RepairsDone = 0;
        snapped = new bool[repairPieces.Length];

        for (int i = 0; i < repairPieces.Length; i++)
        {
            repairPieces[i].localPosition = startingPositions[i];
            repairPieces[i].localRotation = startingRotations[i];
            repairPieces[i].localScale = startingScales[i];
            repairPieces[i].GetComponent<Renderer>().sharedMaterial = damagedMaterial;
            targetSlots[i].localScale = slotScales[i];
            slotIndicators[i].enabled = true;
        }
    }

    /// <summary>Glides a stone smoothly into its gap, then locks it in place.</summary>
    public void FitPiece(int index)
    {
        if (IsFitting || snapped[index]) return;
        StartCoroutine(GlideIntoGap(index));
    }

    private IEnumerator GlideIntoGap(int index)
    {
        IsFitting = true;
        CarriedPieceIndex = -1;
        Transform piece = repairPieces[index];
        Transform gap = targetSlots[index];
        Vector3 startPosition = piece.position;
        Quaternion startRotation = piece.rotation;
        Vector3 startScale = piece.localScale;

        // Over 0.3 seconds, move, turn and resize the stone into the gap.
        float time = 0f;
        while (time < 0.3f)
        {
            time += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, time / 0.3f); // starts and ends gently
            piece.position = Vector3.Lerp(startPosition, gap.position, t);
            piece.rotation = Quaternion.Slerp(startRotation, gap.rotation, t);
            piece.localScale = Vector3.Lerp(startScale, startingScales[index], t);
            yield return null;
        }

        IsFitting = false;
        SnapPiece(index);
    }

    private void SnapPiece(int index)
    {
        Transform piece = repairPieces[index];
        Transform gap = targetSlots[index];
        piece.position = gap.position;
        piece.rotation = gap.rotation;

        // The stone gets its repaired look: its own material if it has one (a carved panel), otherwise the landmark's stone.
        Material fitted = repairedMaterial;
        if (pieceRepairedMaterials != null && index < pieceRepairedMaterials.Length && pieceRepairedMaterials[index] != null)
            fitted = pieceRepairedMaterials[index];
        piece.GetComponent<Renderer>().sharedMaterial = fitted;

        slotIndicators[index].enabled = false;
        gap.localScale = slotScales[index];

        snapped[index] = true;
        RepairsDone++;
        StartCoroutine(PopPiece(piece, startingScales[index]));
        if (PieceSnapped != null) PieceSnapped(RepairsDone);
    }

    /// <summary>Makes a stone grow 18% and shrink back over 0.25 seconds, so the player sees it lock in.</summary>
    private IEnumerator PopPiece(Transform piece, Vector3 normalScale)
    {
        float time = 0f;
        while (time < 0.25f)
        {
            time += Time.deltaTime;
            piece.localScale = normalScale * (1f + 0.18f * (1f - time / 0.25f));
            yield return null;
        }
        piece.localScale = normalScale;
    }
}
