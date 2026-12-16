using UnityEngine;

namespace HollowExchange.Presentation
{
    /// <summary>
    /// Draws every station's name with IMGUI over its world position. Stations usable in the current game state
    /// are drawn bright, the others dimmed. Put it on the camera.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class StationLabels : MonoBehaviour
    {
        [SerializeField] float heightAbove = 1.4f;

        Camera cam;
        Station[] stations = new Station[0];

        void Awake()
        {
            cam = GetComponent<Camera>();
        }

        void Start()
        {
            stations = FindObjectsByType<Station>(FindObjectsSortMode.InstanceID);
        }

        void OnGUI()
        {
            var matrix = ShopGui.Begin();
            var style = ShopGui.SceneLabel(ShopGui.BodySize, Color.white);
            foreach (var station in stations)
            {
                if (station == null) continue;
                style.normal.textColor = station.IsInteractable ? Color.white : new Color(1f, 1f, 1f, 0.4f);
                ShopGui.WorldLabel(cam, station.transform.position + Vector3.up * heightAbove, station.DisplayName, style);
            }
            ShopGui.End(matrix);
        }
    }
}
