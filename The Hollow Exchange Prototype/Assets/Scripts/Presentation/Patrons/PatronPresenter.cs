using UnityEngine;
using HollowExchange.Core;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// Shows tonight's patron as a capsule: when a new patron arrives it appears at the door and walks to the far
    /// side of the counter, where it waits silently to be talked to. Its name is drawn above it. Shown only while the
    /// patron is in the shop.
    /// </summary>
    public sealed class PatronPresenter : MonoBehaviour
    {
        [SerializeField] GameManager game;
        [SerializeField] Transform patron;
        [SerializeField] Vector3 doorPoint = new Vector3(-4.5f, 1f, 4.2f);
        [SerializeField] Vector3 standPoint = new Vector3(0f, 1f, -0.6f);
        [SerializeField] float walkSeconds = 2.5f;
        [SerializeField] float labelHeight = 1.4f;

        ShopInvestigation investigation;
        Encounter shown;
        float walkStarted;
        bool wasPresent;
        float leaveStarted = float.NegativeInfinity;
        Vector3 leaveFrom;

        void Awake()
        {
            if (game == null) game = FindFirstObjectByType<GameManager>();
            investigation = new ShopInvestigation(() => game != null ? game.Session : null);
            if (patron != null) patron.gameObject.SetActive(false);
        }

        void Update()
        {
            if (patron == null) return;
            var encounter = game != null && game.Session != null ? game.Session.Encounter : null;
            if (encounter != shown)
            {
                shown = encounter;
                walkStarted = Time.time;
                patron.position = doorPoint;
            }

            bool present = investigation.IsPatronPresent;
            if (wasPresent && !present && game.Session != null && game.Session.CurrentState == GameState.RavenReport)
            {
                leaveStarted = Time.time;
                leaveFrom = patron.position;
            }
            wasPresent = present;

            float leaving = walkSeconds <= 0f ? 1f : (Time.time - leaveStarted) / (walkSeconds * 0.6f);
            bool walkingOut = !present && leaving < 1f;
            patron.gameObject.SetActive(present || walkingOut);

            if (walkingOut) Walk(leaveFrom, doorPoint, leaving);
            else if (present) Walk(doorPoint, standPoint, walkSeconds <= 0f ? 1f : (Time.time - walkStarted) / walkSeconds);
        }

        void Walk(Vector3 from, Vector3 to, float progress)
        {
            float t = Mathf.Clamp01(progress);
            patron.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            Vector3 heading = to - from;
            heading.y = 0f;
            if (t < 1f && heading.sqrMagnitude > 0.001f) patron.rotation = Quaternion.LookRotation(heading);
        }

        void OnGUI()
        {
            if (patron == null || !patron.gameObject.activeSelf || shown == null || Camera.main == null) return;
            var template = shown.Patron.Template;
            string name = template.DisplayName + " the " + template.Archetype;
            if (shown.IsReturn) name += " (back again)";

            var matrix = ShopGui.Begin();
            ShopGui.WorldLabel(Camera.main, patron.position + Vector3.up * labelHeight, name,
                ShopGui.SceneLabel(ShopGui.BodySize, Color.white), 460f);
            ShopGui.End(matrix);
        }
    }
}
