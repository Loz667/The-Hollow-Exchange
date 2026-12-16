using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// The close-up of the patron's gear on the bench. The camera moves in; the player turns the gear (drag with the
    /// mouse, or the right stick) and points at details on it (the mouse, or a cursor moved with the left stick).
    /// A detail under the pointer lights up; clicking it (left mouse, or E / the south button) adds that clue to the
    /// notebook through ShopInvestigation and a note says so. Decoy details are found the same way; telling them apart
    /// is the player's job. Esc or Done puts the gear back. Holds no rules.
    /// </summary>
    public sealed class InspectionView : ShopPanel
    {
        const float DragThreshold = 6f;
        const float DragDegreesPerPixel = 0.35f;
        const float StickDegreesPerSecond = 140f;
        const float CursorPixelsPerSecond = 900f;
        const float NoteSeconds = 4.5f;

        [SerializeField] GearDisplay gear;
        [SerializeField] CloseUpCamera closeUp;
        [SerializeField] Transform cameraAnchor;

        ClueDetail hovered;
        Vector2 pressAt, cursor;
        bool pressing, dragging, usingStickCursor;
        string note = string.Empty, noteDetail = string.Empty;
        float noteUntil;
        GUIStyle hint, noteTitle, noteBody, hoverStyle;

        protected override string Title => "Inspect the gear";

        protected override bool IsOverlay => true;

        public override bool CanOpen => gear != null && gear.Pivot != null && gear.Investigation.IsInvestigating;

        protected override void OnOpened()
        {
            if (closeUp != null) closeUp.Focus(cameraAnchor);
            cursor = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            usingStickCursor = false;
            note = noteDetail = string.Empty;
            if (Controls != null) Controls.OnInteract += SelectAtPointer;
        }

        protected override void OnClosed()
        {
            if (Controls != null) Controls.OnInteract -= SelectAtPointer;
            SetHovered(null);
            pressing = dragging = false;
            if (closeUp != null) closeUp.Release();
            if (gear != null) gear.ResetRotation();
        }

        protected override void Update()
        {
            base.Update();
            if (!IsOpen || Controls == null || gear == null || gear.Pivot == null) return;

            TurnWithStick();
            MoveStickCursor();
            HandleMouse();
            Hover();
        }

        void TurnWithStick()
        {
            var look = Controls.Look;
            if (look.sqrMagnitude < 0.04f) return;
            Turn(look * StickDegreesPerSecond * Time.unscaledDeltaTime);
        }

        void MoveStickCursor()
        {
            var move = Controls.Move;
            if (move.sqrMagnitude > 0.04f)
            {
                usingStickCursor = true;
                cursor += move * CursorPixelsPerSecond * Time.unscaledDeltaTime;
                cursor.x = Mathf.Clamp(cursor.x, 0f, Screen.width);
                cursor.y = Mathf.Clamp(cursor.y, 0f, Screen.height);
            }
            if (Controls.PointerDelta.sqrMagnitude > 0.5f) usingStickCursor = false;
        }

        /// <summary>Drag past a few pixels turns the gear; a press and release without dragging selects.</summary>
        void HandleMouse()
        {
            if (Controls.ClickPressed)
            {
                pressing = true;
                dragging = false;
                pressAt = Controls.PointerPosition;
                usingStickCursor = false;
            }
            if (pressing && Controls.ClickHeld)
            {
                if (!dragging && (Controls.PointerPosition - pressAt).magnitude > DragThreshold) dragging = true;
                if (dragging)
                {
                    var delta = Controls.PointerDelta;
                    Turn(new Vector2(delta.x, delta.y) * DragDegreesPerPixel);
                }
            }
            if (pressing && Controls.ClickReleased)
            {
                pressing = false;
                if (!dragging) SelectAtPointer();
                dragging = false;
            }
        }

        /// <summary>Turns the gear about the camera's up and right axes (x turns it left/right, y tips it).</summary>
        void Turn(Vector2 degrees)
        {
            var view = closeUp != null ? closeUp.transform : Camera.main.transform;
            gear.Pivot.Rotate(view.up, -degrees.x, Space.World);
            gear.Pivot.Rotate(view.right, degrees.y, Space.World);
        }

        Vector2 Pointer => usingStickCursor ? cursor : Controls.PointerPosition;

        void Hover()
        {
            if (dragging) { SetHovered(null); return; }
            var cam = closeUp != null ? closeUp.Camera : Camera.main;
            if (cam == null) return;
            Physics.SyncTransforms();
            ClueDetail found = null;
            if (Physics.Raycast(cam.ScreenPointToRay(Pointer), out var hit, 5f, ~0, QueryTriggerInteraction.Collide))
                found = hit.collider.GetComponent<ClueDetail>();
            SetHovered(found);
        }

        void SetHovered(ClueDetail detail)
        {
            if (hovered == detail) return;
            if (hovered != null) hovered.SetHovered(false);
            hovered = detail;
            if (hovered != null) hovered.SetHovered(true);
        }

        void SelectAtPointer()
        {
            if (!IsOpen) return;
            Hover();
            if (hovered == null) return;
            var evidence = hovered.Evidence;
            if (!gear.Investigation.IsInspectable(evidence))
            {
                ShowNote(evidence.DisplayName, "Already in your notebook.");
                return;
            }
            string found = gear.Investigation.Inspect(evidence);
            ShowNote("Added to your notebook: " + evidence.DisplayName, found);
        }

        void ShowNote(string title, string detail)
        {
            note = title;
            noteDetail = detail;
            noteUntil = Time.unscaledTime + NoteSeconds;
        }

        // ---------- overlay ----------

        protected override void DrawOverlay()
        {
            hint = hint ?? ShopGui.SceneLabel(ShopGui.SmallSize, new Color(0.95f, 0.92f, 0.85f));
            hint.wordWrap = true;
            hoverStyle = hoverStyle ?? ShopGui.SceneLabel(ShopGui.BodySize, new Color(1f, 0.9f, 0.55f));
            var book = BookStyle.Get(BookLook.Tome);
            noteTitle = noteTitle ?? new GUIStyle(book.Heading) { alignment = TextAnchor.UpperLeft };
            noteBody = noteBody ?? new GUIStyle(book.Label);

            float w = ShopGui.Width, h = ShopGui.Height;
            GUI.Label(new Rect(w * 0.5f - 600f, 24f, 1200f, 70f),
                "Drag to turn the gear (right stick). Click a mark that looks wrong to note it (left stick and E on a gamepad). " +
                "Some marks are on the back.", hint);

            if (hovered != null)
            {
                var p = ShopGui.FromScreen(Pointer);
                bool known = !gear.Investigation.IsInspectable(hovered.Evidence);
                GUI.Label(new Rect(p.x - 220f, p.y - 64f, 440f, 34f), known ? hovered.Evidence.DisplayName + " (noted)" : "Something here...", hoverStyle);
            }

            if (usingStickCursor)
            {
                var c = ShopGui.FromScreen(cursor);
                GUI.Label(new Rect(c.x - 20f, c.y - 20f, 40f, 40f), "+", hoverStyle);
            }

            if (Time.unscaledTime < noteUntil && !string.IsNullOrEmpty(note))
            {
                var area = new Rect(w - 640f, 120f, 600f, 260f);
                var inner = book.DrawPage(area);
                GUILayout.BeginArea(inner);
                GUILayout.Label(note, noteTitle);
                GUILayout.Label(noteDetail, noteBody);
                GUILayout.EndArea();
            }

            if (GUI.Button(new Rect(w * 0.5f - 130f, h - 100f, 260f, 56f), "Done (Esc)")) Close();
        }

        protected override void DrawContents() { }
    }
}
