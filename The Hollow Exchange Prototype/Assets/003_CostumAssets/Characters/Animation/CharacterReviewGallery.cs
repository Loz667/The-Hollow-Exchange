using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

public sealed class CharacterReviewGallery : MonoBehaviour
{
    [SerializeField] private Animator[] previewAnimators;
    [SerializeField] private AnimationClip[] previewClips;
    [SerializeField] private Camera playCamera;
    [SerializeField] private Camera galleryCamera;
    [SerializeField] private Behaviour playerControls;
    [SerializeField] private Transform characterView;
    [SerializeField] private Transform animationView;
    [SerializeField] private Transform customerAnimationView;
    [SerializeField] private Transform vendorAnimationView;

    private PlayableGraph graph;
    private AnimationClipPlayable[] previews;
    private double elapsed;
    private Vector3 focus;
    private float yaw;
    private float pitch;
    private int currentView;
    private bool gameplayCameraWasEnabled;
    private bool playerControlsWereEnabled;
    private bool originalRunInBackground;

    internal Animator[] PreviewAnimators => previewAnimators;
    internal AnimationClip[] PreviewClips => previewClips;

    private void Start()
    {
        originalRunInBackground = Application.runInBackground;
        Application.runInBackground = true;
        graph = PlayableGraph.Create("Animation gallery");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        previews = new AnimationClipPlayable[previewAnimators.Length];
        for (int i = 0; i < previews.Length; i++)
        {
            previews[i] = AnimationClipPlayable.Create(graph, previewClips[i]);
            previews[i].SetApplyFootIK(false);
            AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, previewClips[i].name, previewAnimators[i]);
            output.SetSourcePlayable(previews[i]);
        }
        graph.Play();
        graph.Evaluate(0f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        for (int i = 0; i < previews.Length; i++)
        {
            previews[i].SetTime(PreviewTime(previewClips[i], elapsed));
        }
        graph.Evaluate(0f);

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.digit1Key.wasPressedThisFrame)
            SelectGallery(1, characterView, 6.6f);
        else if (keyboard.digit2Key.wasPressedThisFrame)
            SelectGallery(2, animationView, 11.8f);
        else if (keyboard.digit3Key.wasPressedThisFrame && customerAnimationView != null)
            SelectGallery(3, customerAnimationView, 11.8f);
        else if (keyboard.digit4Key.wasPressedThisFrame && vendorAnimationView != null)
            SelectGallery(4, vendorAnimationView, 11.8f);
        else if (keyboard.digit0Key.wasPressedThisFrame)
            RestoreGameplay();

        Mouse mouse = Mouse.current;
        if (currentView == 0 || mouse == null)
            return;

        Vector2 delta = mouse.delta.ReadValue();
        if (mouse.rightButton.isPressed)
        {
            yaw += delta.x * 0.24f;
            pitch = Mathf.Clamp(pitch - delta.y * 0.20f, 8f, 85f);
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        if (mouse.middleButton.isPressed)
        {
            float scale = 2f * galleryCamera.orthographicSize / Mathf.Max(Screen.height, 1);
            focus -= rotation * new Vector3(delta.x, delta.y, 0f) * scale;
        }

        float scroll = mouse.scroll.ReadValue().y;
        galleryCamera.orthographicSize = Mathf.Clamp(
            galleryCamera.orthographicSize * Mathf.Exp(-scroll * 0.0026f), 0.75f, 24f);
        PositionCamera(rotation);
    }

    internal static float PreviewTime(AnimationClip clip, double time)
    {
        return clip.length > 0f ? (float)(time % clip.length) : 0f;
    }

    private void SelectGallery(int view, Transform anchor, float size)
    {
        if (currentView == 0)
        {
            gameplayCameraWasEnabled = playCamera.enabled;
            playerControlsWereEnabled = playerControls.enabled;
        }

        currentView = view;
        playCamera.enabled = false;
        playerControls.enabled = false;
        galleryCamera.enabled = true;
        focus = anchor.position;
        pitch = anchor.eulerAngles.x;
        yaw = anchor.eulerAngles.y;
        galleryCamera.orthographicSize = size;
        PositionCamera(anchor.rotation);
    }

    private void PositionCamera(Quaternion rotation)
    {
        galleryCamera.transform.SetPositionAndRotation(focus - rotation * Vector3.forward * 38f, rotation);
    }

    private void RestoreGameplay()
    {
        if (currentView == 0)
            return;

        currentView = 0;
        galleryCamera.enabled = false;
        playCamera.enabled = gameplayCameraWasEnabled;
        playerControls.enabled = playerControlsWereEnabled;
    }

    private void OnGUI()
    {
        if (currentView == 0)
        {
            GUI.Box(new Rect(16f, Screen.height - 39f, 322f, 25f), "1  Characters    2  D2    3  D1    4  D3");
            return;
        }

        string title = currentView switch
        {
            2 => "D2 animation library",
            3 => "D1 animation library",
            4 => "D3 animation library",
            _ => "Characters & shields"
        };
        GUI.Box(new Rect(16f, 16f, 420f, 73f), title);
        GUI.Label(new Rect(27f, 41f, 396f, 23f), "1  Characters    2  D2    3  D1    4  D3    0  Playable test");
        GUI.Label(new Rect(27f, 61f, 396f, 23f), "Scroll  Zoom    Middle drag  Pan    Right drag  Orbit");
    }

    private void OnDestroy()
    {
        RestoreGameplay();
        if (graph.IsValid())
        {
            graph.Destroy();
            Application.runInBackground = originalRunInBackground;
        }
    }
}

#if UNITY_EDITOR
[UnityEditor.InitializeOnLoad]
internal static class CharacterReviewScenePreview
{
    private static readonly UnityEditor.AnimationModeDriver Driver =
        ScriptableObject.CreateInstance<UnityEditor.AnimationModeDriver>();
    private static CharacterReviewGallery gallery;
    private static double nextSearch;
    private static double nextSample;
    private static double startTime;

    static CharacterReviewScenePreview()
    {
        Driver.hideFlags = HideFlags.HideAndDontSave;
        UnityEditor.EditorApplication.update += Tick;
        UnityEditor.EditorApplication.playModeStateChanged += _ => ResetPreview();
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += (_, _) => Stop();
        UnityEditor.SceneManagement.EditorSceneManager.sceneClosing += (_, _) => Stop();
        UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Stop;
    }

    private static void Tick()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ||
            UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating)
        {
            Stop();
            return;
        }

        double now = UnityEditor.EditorApplication.timeSinceStartup;
        if (now >= nextSearch)
        {
            nextSearch = now + 0.4;
            var candidate = Object.FindFirstObjectByType<CharacterReviewGallery>();
            if (!ReferenceEquals(candidate, gallery))
            {
                Stop();
                gallery = candidate;
                startTime = now;
            }
        }

        if (gallery == null || !gallery.isActiveAndEnabled ||
            gallery.PreviewAnimators == null || gallery.PreviewAnimators.Length == 0)
        {
            Stop();
            return;
        }

        if (now < nextSample)
            return;

        if (!UnityEditor.AnimationMode.InAnimationMode(Driver))
        {
            if (UnityEditor.AnimationMode.InAnimationMode())
                return;

            UnityEditor.AnimationMode.StartAnimationMode(Driver);
        }

        nextSample = now + 1.0 / 24.0;
        UnityEditor.AnimationMode.BeginSampling();
        try
        {
            Animator[] animators = gallery.PreviewAnimators;
            AnimationClip[] clips = gallery.PreviewClips;
            for (int i = 0; i < animators.Length; i++)
            {
                if (animators[i] == null || clips[i] == null || !animators[i].gameObject.activeInHierarchy)
                    continue;

                var clip = clips[i];
                UnityEditor.AnimationMode.SampleAnimationClip(
                    animators[i].gameObject, clip, CharacterReviewGallery.PreviewTime(clip, now - startTime));
            }
        }
        finally
        {
            UnityEditor.AnimationMode.EndSampling();
        }

        UnityEditor.SceneView.RepaintAll();
    }

    private static void ResetPreview()
    {
        Stop();
        gallery = null;
        nextSearch = 0.0;
        nextSample = 0.0;
    }

    private static void Stop()
    {
        if (UnityEditor.AnimationMode.InAnimationMode(Driver))
            UnityEditor.AnimationMode.StopAnimationMode(Driver);
    }
}
#endif
