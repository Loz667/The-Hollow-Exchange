using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using Fellowship.VerticalSlice;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ShieldInspection : MonoBehaviour
{
    [Serializable]
    private class Clue
    {
        public Collider hitbox;
        public EvidenceId evidenceId;
        public string title;
        [TextArea] public string description;
    }

    [Header("Shield")]
    [SerializeField] private Camera inspectionCamera;
    [SerializeField] private Transform shieldPivot;
    [SerializeField] private LayerMask inspectionLayers;
    [SerializeField] private float degreesPerPixel = 0.35f;
    [SerializeField] private float dragThreshold = 6f;

    [Header("UI")]
    [SerializeField] private GameObject notebookPanel;
    [SerializeField] private TMP_Text evidenceFoundText;
    [SerializeField] private TMP_Text notebookText;
    [SerializeField] private MaraEvidence evidence;
    [SerializeField] private MaraConversation conversation;
    [SerializeField] private RectTransform[] clueMarkers;

    [Header("Damage spots")]
    [SerializeField] private Clue[] clues;

    private readonly List<Clue> discoveredClues = new List<Clue>();
    private bool trackingPress;
    private bool dragging;
    private Vector2 pressPosition;
    private Vector2 previousPosition;
    public bool InputBlocked { get; set; }
    private Quaternion initialRotation;

    private void Awake()
    {
        if (shieldPivot != null) initialRotation = shieldPivot.rotation;
    }

    public void ResetInspection()
    {
        discoveredClues.Clear();
        trackingPress = false;
        dragging = false;
        if (shieldPivot != null) shieldPivot.rotation = initialRotation;
    }

    private void OnDisable()
    {
        trackingPress = false;
        SetMarkersVisible(false);
    }

    private void LateUpdate()
    {
        bool visible = !InputBlocked && !notebookPanel.activeInHierarchy && (conversation == null || !conversation.IsOpen);
        for (int i = 0; clueMarkers != null && i < clueMarkers.Length && i < clues.Length; i++)
        {
            RectTransform marker = clueMarkers[i];
            if (marker == null || clues[i].hitbox == null) continue;
            Vector3 point = inspectionCamera.WorldToScreenPoint(clues[i].hitbox.bounds.center);
            bool canInspect = visible && point.z > 0 && Physics.Raycast(
                inspectionCamera.ScreenPointToRay(point), out RaycastHit hit, 100f, inspectionLayers)
                && hit.collider == clues[i].hitbox;
            marker.gameObject.SetActive(canInspect);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)marker.parent,
                point, null, out Vector2 local)) marker.anchoredPosition = local;
        }
    }

    private void SetMarkersVisible(bool visible)
    {
        if (clueMarkers == null) return;
        foreach (RectTransform marker in clueMarkers)
            if (marker != null) marker.gameObject.SetActive(visible);
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        Mouse mouse = Mouse.current;
        if (mouse == null)
            return;

        Vector2 position = mouse.position.ReadValue();
        bool pressed = mouse.leftButton.wasPressedThisFrame;
        bool released = mouse.leftButton.wasReleasedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        Vector2 position = Input.mousePosition;
        bool pressed = Input.GetMouseButtonDown(0);
        bool released = Input.GetMouseButtonUp(0);
#else
        return;
#endif

#if ENABLE_INPUT_SYSTEM || ENABLE_LEGACY_INPUT_MANAGER
        if (InputBlocked || notebookPanel.activeInHierarchy || (conversation != null && conversation.IsOpen))
        {
            trackingPress = false;
            return;
        }

        bool overUI = EventSystem.current != null &&
                      EventSystem.current.IsPointerOverGameObject();

        if (pressed)
        {
            trackingPress = !overUI;
            dragging = false;
            pressPosition = position;
            previousPosition = position;
        }

        if (!trackingPress)
            return;

        float distanceSquared = (position - pressPosition).sqrMagnitude;
        if (distanceSquared >= dragThreshold * dragThreshold)
            dragging = true;

        if (dragging)
        {
            Vector2 movement = position - previousPosition;
            Transform view = inspectionCamera.transform;

            shieldPivot.Rotate(view.up, -movement.x * degreesPerPixel, Space.World);
            shieldPivot.Rotate(view.right, movement.y * degreesPerPixel, Space.World);
        }

        previousPosition = position;

        if (released)
        {
            trackingPress = false;

            if (!dragging && !overUI)
                InspectAt(position);
        }
#endif
    }

    private void InspectAt(Vector2 position)
    {
        Ray ray = inspectionCamera.ScreenPointToRay(position);

        if (!Physics.Raycast(ray, out RaycastHit hit, 100f, inspectionLayers))
            return;

        foreach (Clue clue in clues)
        {
            if (clue.hitbox != hit.collider || discoveredClues.Contains(clue))
                continue;

            discoveredClues.Add(clue);
            if (evidence != null) evidence.RecordObservation(clue.evidenceId, clue.title, clue.description);
            RefreshEvidenceText();
            return;
        }
    }

    private void RefreshEvidenceText()
    {
        if (evidence != null) return;
        List<string> entries = new List<string>();

        foreach (Clue clue in discoveredClues)
            entries.Add($"<b>{clue.title}</b>\n{clue.description}");

        string combinedEvidence = string.Join("\n\n", entries);
        evidenceFoundText.text = combinedEvidence;
        notebookText.text = combinedEvidence;
    }
}
