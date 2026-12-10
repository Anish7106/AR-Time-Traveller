using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

/// <summary>
/// Step 3 of the excavation: tap a buried stone to pick it up. It then floats in front
/// of the phone, so moving the phone moves the stone - raising or lowering the phone
/// changes its height. Bring it close to its glowing gap and it glides in by itself.
/// Tap anywhere else (or the Put Down button) to set it down on the floor.
/// </summary>
public class PieceCarrier : MonoBehaviour
{
    public float reachDistance = 1.3f;   // how close (along the floor) you must be to pick a stone up
    public float holdDistance = 0.5f;    // how far in front of the phone a carried stone floats
    public float carriedScale = 0.75f;   // carried stones shrink a little so they don't block the view
    public float fitDistance = 0.15f;    // stone glides into its gap when this close (metres)

    public RepairableStructure Structure { get; set; }
    public int CarriedIndex => Structure != null ? Structure.CarriedPieceIndex : -1;
    public bool IsCarrying => CarriedIndex >= 0;

    public event Action<int> PiecePickedUp;

    /// <summary>A short message for the player (for example "Walk closer"), or null.</summary>
    public string ActiveMessage => Time.time < messageEndTime ? message : null;

    private string message;
    private float messageEndTime;
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    private void Update()
    {
        if (Structure == null || Structure.IsComplete || Structure.IsFitting) return;
        Camera arCamera = Camera.main;
        if (arCamera == null) return;

        if (TapStartedThisFrame(out Vector2 tapPosition))
        {
            if (IsCarrying) PutDown();
            else TryPickUp(arCamera, tapPosition);
        }

        if (IsCarrying)
            MoveCarriedPiece(arCamera);
    }

    private void MoveCarriedPiece(Camera arCamera)
    {
        int index = CarriedIndex;
        Transform piece = Structure.repairPieces[index];
        Transform gap = Structure.targetSlots[index];

        // Follow a point in front of the phone, smoothly, and turn to the angle the gap needs.
        Vector3 holdPoint = arCamera.transform.position + arCamera.transform.forward * holdDistance;
        float smoothing = 1f - Mathf.Exp(-12f * Time.deltaTime);
        piece.position = Vector3.Lerp(piece.position, holdPoint, smoothing);
        piece.rotation = Quaternion.Slerp(piece.rotation, gap.rotation, smoothing);
        piece.localScale = Vector3.Lerp(piece.localScale, Structure.GetNormalScale(index) * carriedScale, smoothing);

        if (Structure.DistanceToGap(index) <= fitDistance)
            Structure.FitPiece(index);
    }

    private void TryPickUp(Camera arCamera, Vector2 tapPosition)
    {
        int index = FindTappedPiece(arCamera, tapPosition);
        if (index < 0) return;

        Vector3 toPiece = Structure.repairPieces[index].position - arCamera.transform.position;
        toPiece.y = 0f;
        if (toPiece.magnitude > reachDistance)
        {
            ShowMessage("Walk closer to dig it up (" + toPiece.magnitude.ToString("0.0") + " m away)");
            return;
        }

        Structure.CarriedPieceIndex = index;
        if (PiecePickedUp != null) PiecePickedUp(index);
    }

    /// <summary>Finds the stone under the finger. Small stones are easy to miss, so a near-miss on screen also counts.</summary>
    private int FindTappedPiece(Camera arCamera, Vector2 tapPosition)
    {
        if (Physics.Raycast(arCamera.ScreenPointToRay(tapPosition), out RaycastHit hit, 10f))
        {
            int hitIndex = Array.IndexOf(Structure.repairPieces, hit.transform);
            if (hitIndex >= 0 && !Structure.IsPieceSnapped(hitIndex)) return hitIndex;
        }

        int best = -1;
        float bestPixels = Screen.height * 0.07f;
        for (int i = 0; i < Structure.repairPieces.Length; i++)
        {
            if (Structure.IsPieceSnapped(i)) continue;
            Vector3 screenPoint = arCamera.WorldToScreenPoint(Structure.repairPieces[i].position);
            if (screenPoint.z <= 0f) continue; // behind the camera
            float pixels = Vector2.Distance(tapPosition, screenPoint);
            if (pixels < bestPixels) { best = i; bestPixels = pixels; }
        }
        return best;
    }

    /// <summary>Sets the carried stone down on the floor below where it is floating.</summary>
    public void PutDown()
    {
        if (!IsCarrying) return;
        int index = CarriedIndex;
        Structure.CarriedPieceIndex = -1;
        Transform piece = Structure.repairPieces[index];
        piece.localScale = Structure.GetNormalScale(index);
        float floorHeight = Structure.transform.position.y;
        Vector3 position = piece.position;
        piece.position = new Vector3(position.x, floorHeight + piece.lossyScale.y * 0.5f, position.z);
        ShowMessage("Stone put down");
    }

    private void ShowMessage(string text)
    {
        message = text;
        messageEndTime = Time.time + 2f;
    }

    /// <summary>True on the frame a finger touches the screen, unless it touched a button or panel.</summary>
    private bool TapStartedThisFrame(out Vector2 position)
    {
        position = default;
        Pointer pointer = Pointer.current;
        if (pointer == null || !pointer.press.wasPressedThisFrame) return false;
        position = pointer.position.ReadValue();

        if (EventSystem.current != null)
        {
            var pointerData = new PointerEventData(EventSystem.current) { position = position };
            uiHits.Clear();
            EventSystem.current.RaycastAll(pointerData, uiHits);
            if (uiHits.Count > 0) return false;
        }
        return true;
    }
}
