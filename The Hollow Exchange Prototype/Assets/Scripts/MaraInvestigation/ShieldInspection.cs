using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ShieldInspection : MonoBehaviour
{
    [Serializable]
    private class Clue
    {
        public Collider hitbox;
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

    [Header("Damage spots")]
    [SerializeField] private Clue[] clues;

    private readonly List<Clue> discoveredClues = new List<Clue>();
    private bool trackingPress;
    private bool dragging;
    private Vector2 pressPosition;
    private Vector2 previousPosition;

    private void OnDisable()
    {
        trackingPress = false;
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
        if (notebookPanel.activeInHierarchy)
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
            RefreshEvidenceText();
            return;
        }
    }

    private void RefreshEvidenceText()
    {
        List<string> entries = new List<string>();

        foreach (Clue clue in discoveredClues)
            entries.Add($"<b>{clue.title}</b>\n{clue.description}");

        string evidence = string.Join("\n\n", entries);
        evidenceFoundText.text = evidence;
        notebookText.text = evidence;
    }
}