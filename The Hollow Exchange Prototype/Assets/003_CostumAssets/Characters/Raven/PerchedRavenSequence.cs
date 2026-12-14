using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

[ExecuteAlways, DisallowMultipleComponent]
public sealed class PerchedRavenSequence : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private AnimationClip idle02;
    [SerializeField] private AnimationClip idle01;
    [SerializeField] private AnimationClip hover;
    [SerializeField] private Transform leftFoot;
    [SerializeField] private Transform rightFoot;
    [SerializeField] private Vector3 leftFootPosition;
    [SerializeField] private Vector3 rightFootPosition;
    [SerializeField] private Quaternion leftFootRotation = Quaternion.identity;
    [SerializeField] private Quaternion rightFootRotation = Quaternion.identity;
    [SerializeField] private Vector3 modelPosition;
    [SerializeField, Min(0.1f)] private float idle02Seconds = 4f;
    [SerializeField, Min(0.1f)] private float idle01Seconds = 4f;
    [SerializeField, Min(0.1f)] private float hoverSeconds = 10f;
    [SerializeField, Min(0f)] private float hoverLift = 0.23f;
    [SerializeField, Range(0.05f, 1f)] private float blendSeconds = 0.4f;

    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    private AnimationClipPlayable[] players;
    private Transform[] bones;
    private Vector3[] positions;
    private Quaternion[] rotations;
    private Vector3[] scales;
    private double epoch;

    private void OnEnable()
    {
        epoch = Application.isPlaying ? Time.timeAsDouble :
#if UNITY_EDITOR
            UnityEditor.EditorApplication.timeSinceStartup;
#else
            0;
#endif
    }

    private void LateUpdate()
    {
        if (Application.isPlaying)
            EvaluateAt(Time.timeAsDouble - epoch);
    }

    private bool Prepare()
    {
        if (graph.IsValid())
            return true;
        if (!animator || !idle02 || !idle01 || !hover || !leftFoot || !rightFoot)
            return false;

        bones = animator.GetComponentsInChildren<Transform>(true);
        positions = new Vector3[bones.Length];
        rotations = new Quaternion[bones.Length];
        scales = new Vector3[bones.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            positions[i] = bones[i].localPosition;
            rotations[i] = bones[i].localRotation;
            scales[i] = bones[i].localScale;
        }

        graph = PlayableGraph.Create("Perched Raven");
        graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        mixer = AnimationMixerPlayable.Create(graph, 3);
        var clips = new[] { idle02, idle01, hover };
        players = new AnimationClipPlayable[3];
        for (int i = 0; i < 3; i++)
        {
            players[i] = AnimationClipPlayable.Create(graph, clips[i]);
            players[i].SetApplyFootIK(false);
            players[i].SetApplyPlayableIK(false);
            players[i].SetSpeed(0);
            graph.Connect(players[i], 0, mixer, i);
        }
        var output = AnimationPlayableOutput.Create(graph, "Raven", animator);
        output.SetSourcePlayable(mixer);
        graph.Play();
        return true;
    }

    public void EvaluateAt(double seconds)
    {
        if (!Prepare())
            return;

        float total = idle02Seconds + idle01Seconds + hoverSeconds;
        float time = (float)(seconds % total);
        int phase = time < idle02Seconds ? 0 : time < idle02Seconds + idle01Seconds ? 1 : 2;
        float start = phase == 0 ? 0 : phase == 1 ? idle02Seconds : idle02Seconds + idle01Seconds;
        float duration = phase == 0 ? idle02Seconds : phase == 1 ? idle01Seconds : hoverSeconds;
        float elapsed = time - start;
        float blend = Mathf.Min(blendSeconds, duration * 0.5f);
        float nextTime = Mathf.Max(0, elapsed - duration + blend);
        float weight = Mathf.SmoothStep(0, 1, nextTime / blend);
        int next = (phase + 1) % 3;
        var clips = new[] { idle02, idle01, hover };
        for (int i = 0; i < 3; i++)
        {
            mixer.SetInputWeight(i, i == phase ? 1 - weight : i == next ? weight : 0);
            double sample = i == phase ? elapsed + blend : i == next ? nextTime : 0;
            players[i].SetTime(sample % clips[i].length);
        }

        float airborne = mixer.GetInputWeight(2);
        animator.transform.localPosition = modelPosition + Vector3.up * (hoverLift * airborne);
        graph.Evaluate(0);
        float planted = 1 - airborne;
        PlaceFoot(leftFoot, leftFootPosition, leftFootRotation, planted);
        PlaceFoot(rightFoot, rightFootPosition, rightFootRotation, planted);
    }

    private void PlaceFoot(Transform foot, Vector3 anchor, Quaternion orientation, float weight)
    {
        if (weight < 0.001f)
            return;

        Transform knee = foot.parent;
        Transform hip = knee.parent;
        Quaternion animatedRotation = foot.rotation;
        Vector3 target = Vector3.Lerp(foot.position, transform.TransformPoint(anchor), weight);
        Vector3 origin = hip.position;
        float upper = Vector3.Distance(origin, knee.position);
        float lower = Vector3.Distance(knee.position, foot.position);
        Vector3 delta = target - origin;
        float distance = Mathf.Clamp(delta.magnitude, 0.0001f, upper + lower - 0.00001f);
        Vector3 direction = delta.normalized;
        Vector3 pole = Vector3.ProjectOnPlane(knee.position - origin, direction);
        if (pole.sqrMagnitude < 0.000001f)
            pole = Vector3.ProjectOnPlane(transform.forward, direction);
        float along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
        float rise = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
        Vector3 kneePosition = origin + direction * along + pole.normalized * rise;
        hip.rotation = Quaternion.FromToRotation(knee.position - origin, kneePosition - origin) * hip.rotation;
        knee.rotation = Quaternion.FromToRotation(foot.position - knee.position, target - knee.position) * knee.rotation;
        foot.rotation = Quaternion.Slerp(animatedRotation, transform.rotation * orientation, weight);
    }

    public void StopPreview()
    {
        if (!graph.IsValid())
            return;
        graph.Destroy();
        for (int i = 0; i < bones.Length; i++)
        {
            if (!bones[i])
                continue;
            bones[i].SetLocalPositionAndRotation(positions[i], rotations[i]);
            bones[i].localScale = scales[i];
        }
    }

    private void OnDisable() => StopPreview();
    private void OnDestroy() => StopPreview();

#if UNITY_EDITOR
    public void PreviewEditor(double now)
    {
        EvaluateAt(now - epoch);
    }
#endif
}

#if UNITY_EDITOR
[UnityEditor.InitializeOnLoad]
internal static class PerchedRavenEditorPreview
{
    private static PerchedRavenSequence[] ravens = System.Array.Empty<PerchedRavenSequence>();
    private static double nextSearch;
    private static double nextFrame;

    static PerchedRavenEditorPreview()
    {
        UnityEditor.EditorApplication.update += Tick;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += (_, _) => Stop();
        UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Stop;
        UnityEditor.EditorApplication.playModeStateChanged += _ => Stop();
    }

    private static void Stop()
    {
        foreach (var raven in ravens)
            if (raven) raven.StopPreview();
    }

    private static void Tick()
    {
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ||
            UnityEditor.EditorApplication.isCompiling || UnityEditor.EditorApplication.isUpdating)
            return;

        double now = UnityEditor.EditorApplication.timeSinceStartup;
        if (now > nextSearch)
        {
            ravens = Object.FindObjectsByType<PerchedRavenSequence>(FindObjectsSortMode.None);
            nextSearch = now + 0.5;
        }
        if (now < nextFrame)
            return;
        nextFrame = now + 1.0 / 24.0;
        foreach (var raven in ravens)
            if (raven && raven.isActiveAndEnabled) raven.PreviewEditor(now);
        if (ravens.Length > 0)
            UnityEditor.SceneView.RepaintAll();
    }
}
#endif
