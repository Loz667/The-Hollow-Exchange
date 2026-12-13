using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public sealed class CharacterAnimationTest : MonoBehaviour
{
    private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
    private static readonly int SadIdle = Animator.StringToHash("Base Layer.Sad Idle");
    private static readonly int Walk = Animator.StringToHash("Base Layer.Walk");
    private static readonly int WalkPlaybackSpeed = Animator.StringToHash("Walk Playback Speed");
    private static readonly int Run = Animator.StringToHash("Base Layer.Run");
    private static readonly int Pickup = Animator.StringToHash("Base Layer.Pickup");
    private static readonly int Give = Animator.StringToHash("Base Layer.Give");
    private static readonly int OpenDoor = Animator.StringToHash("Base Layer.Open Door");
    private static readonly int Talking = Animator.StringToHash("Base Layer.Talking");
    private static readonly int Bow = Animator.StringToHash("Base Layer.Bow");
    private static readonly Vector3 CameraFocusOffset = Vector3.up * 0.95f;

    [SerializeField] private Animator animator;
    [SerializeField] private Transform[] pickupItems;
    [SerializeField] private Transform handoffPoint;
    [SerializeField] private Camera testCamera;
    [SerializeField] private AnimationClip pickupClip;
    [SerializeField] private AnimationClip giveClip;
    [SerializeField] private AnimationClip talkingClip;
    [SerializeField] private AnimationClip bowClip;
    [SerializeField] private Transform conversationPartner;
    [SerializeField] private Vector3 pickupContact;
    [SerializeField] private Vector3 giveContact;
    [SerializeField] private AnimationClip doorClip;
    [SerializeField] private Transform doorStandPoint;
    [SerializeField] private Transform doorHinge;
    [SerializeField] private Collider doorPanelCollider;

    private const float PickupContactTime = 0.32f;
    private const float SadIdleDelay = 5f;
    private const float WalkStopHold = 0.10f;
    private const float WalkStopBlend = 0.55f;
    private const float DoorUseRange = 1.35f;
    private const float DoorHoldTime = 5f;
    private const float DoorCloseDuration = 0.65f;
    private const float DoorSwingStart = 0.12f;
    private const float DoorSwingEnd = 0.33f;
    private const float DoorActionEnd = 0.44f;
    private const float DoorOpenAngle = -94f;

    private CharacterController motor;
    private Vector3 cameraOffset;
    private readonly Stack<Transform> carriedItems = new();
    private Pose[] startingItemPoses;
    private Transform pickupTarget;
    private Transform standItem;
    private Quaternion closedDoorRotation;
    private bool doorOpened;
    private float doorCloseAt;
    private float doorCloseProgress;
    private float stationaryTime;
    private Vector3 actionOrigin;
    private Vector3 actionDestination;
    private Quaternion actionFacing;
    private float actionTime;
    private float actionDuration;
    private int action;
    private int currentState;
    private bool itemTransferred;

    private void Awake()
    {
        motor = GetComponent<CharacterController>();
        cameraOffset = testCamera.transform.position - (transform.position + CameraFocusOffset);
        startingItemPoses = new Pose[pickupItems.Length];
        for (int i = 0; i < pickupItems.Length; i++)
            startingItemPoses[i] = new Pose(pickupItems[i].position, pickupItems[i].rotation);

        closedDoorRotation = doorHinge.localRotation;
        currentState = Idle;
    }

    private void Update()
    {
        UpdateDoorClosing(transform.TransformPoint(motor.center));

        var keyboard = Keyboard.current;
        if (action != 0)
        {
            UpdateAction();
            return;
        }

        if (keyboard == null)
        {
            UpdateIdle();
            return;
        }

        if (keyboard.backspaceKey.wasPressedThisFrame && CanOpenDoor())
        {
            doorOpened = true;
            doorCloseAt = float.PositiveInfinity;
            doorCloseProgress = 0f;
            Vector3 position = doorStandPoint.position;
            position.y = transform.position.y;
            BeginAction(OpenDoor, doorClip.length * DoorActionEnd, position, doorStandPoint.rotation);
            return;
        }

        if (keyboard.tKey.wasPressedThisFrame)
            ResetItems();

        if (keyboard.rKey.wasPressedThisFrame)
        {
            BeginAction(Bow, bowClip.length, transform.position, transform.rotation);
            return;
        }

        if (keyboard.qKey.wasPressedThisFrame && CanTalk())
        {
            Vector3 directionToPartner = Vector3.ProjectOnPlane(
                conversationPartner.position - transform.position, Vector3.up);
            BeginAction(Talking, talkingClip.length, transform.position, Quaternion.LookRotation(directionToPartner));
            return;
        }

        if (keyboard.eKey.wasPressedThisFrame)
        {
            pickupTarget = FindNearbyPickup();
            if (pickupTarget != null)
            {
                BeginItemAction(Pickup, pickupClip.length, pickupTarget.position, pickupContact);
                return;
            }
        }

        if (keyboard.fKey.wasPressedThisFrame && CanGive())
        {
            BeginItemAction(Give, giveClip.length, handoffPoint.position, giveContact);
            return;
        }

        float x = Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed,
            keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
        float z = Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
            keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
        Vector3 forward = Vector3.ProjectOnPlane(testCamera.transform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 direction = Vector3.ClampMagnitude(right * x + forward * z, 1f);
        bool moving = direction.sqrMagnitude > 0.01f;
        bool running = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        if (!moving)
            UpdateIdle();

        float speed = running ? 3.6f : 1.45f;
        if (moving)
        {
            if (!running && (stationaryTime > 0f || currentState != Walk))
                animator.SetFloat(WalkPlaybackSpeed, 1f);

            stationaryTime = 0f;
            SetState(running ? Run : Walk, 0.16f);
            Quaternion facing = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 780f * Time.deltaTime);
        }

        Vector3 destination = transform.position + direction * (speed * Time.deltaTime);
        destination.x = Mathf.Clamp(destination.x, -7f, 7f);
        destination.z = Mathf.Clamp(destination.z, -7f, 7f);
        motor.Move(destination - transform.position + Vector3.down * (3f * Time.deltaTime));
    }

    private void LateUpdate()
    {
        Vector3 focus = transform.position + CameraFocusOffset;
        Transform cameraTransform = testCamera.transform;
        float blend = 1f - Mathf.Exp(-12f * Time.deltaTime);
        cameraTransform.position = Vector3.Lerp(cameraTransform.position, focus + cameraOffset, blend);
        cameraTransform.LookAt(focus);
    }

    private void BeginItemAction(int state, float duration, Vector3 target, Vector3 contact)
    {
        Vector3 direction = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
        Quaternion facing = direction.sqrMagnitude > 0.01f ? Quaternion.LookRotation(direction) : transform.rotation;
        Vector3 position = target - facing * contact;
        position.y = transform.position.y;
        BeginAction(state, duration, position, facing);
    }

    private void BeginAction(int state, float duration, Vector3 destination, Quaternion facing)
    {
        action = state;
        stationaryTime = 0f;
        actionTime = 0f;
        actionDuration = duration;
        actionOrigin = transform.position;
        actionDestination = destination;
        actionFacing = facing;
        itemTransferred = false;
        SetState(state, 0.12f);
    }

    private void UpdateAction()
    {
        actionTime += Time.deltaTime;
        float align = Mathf.SmoothStep(0f, 1f, actionTime / 0.25f);
        Vector3 target = Vector3.Lerp(actionOrigin, actionDestination, align);
        motor.Move(target - transform.position + Vector3.down * (3f * Time.deltaTime));
        transform.rotation = Quaternion.RotateTowards(transform.rotation, actionFacing, 900f * Time.deltaTime);

        if (action == OpenDoor)
        {
            float clipProgress = actionTime / doorClip.length;
            float opening = Mathf.InverseLerp(DoorSwingStart, DoorSwingEnd, clipProgress);
            float angle = Mathf.SmoothStep(0f, DoorOpenAngle, opening);
            doorHinge.localRotation = closedDoorRotation * Quaternion.Euler(0f, angle, 0f);
            doorPanelCollider.enabled = opening <= 0f || opening >= 1f;
            if (opening >= 1f && float.IsPositiveInfinity(doorCloseAt))
                doorCloseAt = Time.time + DoorHoldTime;
        }
        else if (!itemTransferred && actionTime >= actionDuration * (action == Pickup ? PickupContactTime : 0.5f))
        {
            if (action == Pickup)
            {
                pickupTarget.gameObject.SetActive(false);
                carriedItems.Push(pickupTarget);
                pickupTarget = null;
            }
            else if (action == Give)
            {
                if (standItem != null)
                    standItem.gameObject.SetActive(false);

                standItem = carriedItems.Pop();
                standItem.SetPositionAndRotation(handoffPoint.position, handoffPoint.rotation);
                standItem.gameObject.SetActive(true);
            }

            itemTransferred = true;
        }

        if (actionTime >= actionDuration)
        {
            action = 0;
            SetState(Idle, 0.14f);
        }
    }

    private void UpdateIdle()
    {
        stationaryTime += Time.deltaTime;
        if (currentState == Walk)
        {
            animator.SetFloat(WalkPlaybackSpeed, 0f);
            if (stationaryTime >= WalkStopHold)
                SetState(Idle, WalkStopBlend);

            return;
        }

        SetState(stationaryTime >= SadIdleDelay ? SadIdle : Idle, 0.2f);
    }

    private bool CanTalk()
    {
        float distance = HorizontalDistanceSquared(conversationPartner.position);
        return distance > 0.01f && distance <= 1.65f * 1.65f;
    }

    private bool CanOpenDoor()
    {
        Vector3 doorLocalPosition = doorHinge.parent.InverseTransformPoint(transform.position);
        return !doorOpened && doorLocalPosition.z < -0.18f &&
            HorizontalDistanceSquared(doorStandPoint.position) <= DoorUseRange * DoorUseRange;
    }

    private void UpdateDoorClosing(Vector3 playerCenter)
    {
        if (!doorOpened || action == OpenDoor || Time.time < doorCloseAt)
            return;

        // Let the player clear the doorway before restoring the solid panel.
        Vector3 local = doorHinge.parent.InverseTransformPoint(playerCenter);
        if (Mathf.Abs(local.x) < 0.85f && Mathf.Abs(local.z) < 0.36f)
            return;

        doorCloseProgress = Mathf.MoveTowards(doorCloseProgress, 1f, Time.deltaTime / DoorCloseDuration);
        float angle = Mathf.SmoothStep(DoorOpenAngle, 0f, doorCloseProgress);
        doorHinge.localRotation = closedDoorRotation * Quaternion.Euler(0f, angle, 0f);
        doorOpened = doorCloseProgress < 1f;
        doorPanelCollider.enabled = !doorOpened;
    }

    private Transform FindNearbyPickup()
    {
        Transform nearest = null;
        float nearestDistance = 1.35f * 1.35f;
        foreach (Transform item in pickupItems)
        {
            if (!item.gameObject.activeInHierarchy || item == standItem)
                continue;

            float distance = HorizontalDistanceSquared(item.position);
            if (distance < nearestDistance)
            {
                nearest = item;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private bool CanGive()
    {
        return carriedItems.Count > 0 && HorizontalDistanceSquared(handoffPoint.position) <= 1.35f * 1.35f;
    }

    private float HorizontalDistanceSquared(Vector3 target)
    {
        return Vector3.ProjectOnPlane(target - transform.position, Vector3.up).sqrMagnitude;
    }

    private void ResetItems()
    {
        carriedItems.Clear();
        standItem = null;
        for (int i = 0; i < pickupItems.Length; i++)
        {
            Transform item = pickupItems[i];
            Pose start = startingItemPoses[i];
            item.SetPositionAndRotation(start.position, start.rotation);
            item.gameObject.SetActive(true);
        }
    }

    private void SetState(int state, float blendTime)
    {
        if (state == currentState)
            return;

        animator.CrossFadeInFixedTime(state, blendTime);
        currentState = state;
    }

    private static float Axis(bool positive, bool negative)
    {
        return (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }

    private void OnGUI()
    {
        string prompt = action != 0 ? string.Empty :
            CanOpenDoor() ? "Backspace  Open the door" :
            CanTalk() ? "Q  Talk to the test character" :
            FindNearbyPickup() != null ? "E  Pick up the nearest item" :
            CanGive() ? "F  Give an item at the stand" :
            carriedItems.Count > 0 ? "Go to the stand to give an item" : string.Empty;

        GUILayout.BeginArea(new Rect(16, 16, 340, 116), GUI.skin.box);
        GUILayout.Label("WASD / Arrows  Move    Shift  Run");
        GUILayout.Label("E  Pick up    F  Give    Q  Talk    R  Bow");
        GUILayout.Label("Backspace  Open door    T  Reset items");
        if (!string.IsNullOrEmpty(prompt))
            GUILayout.Label(prompt);
        GUILayout.EndArea();
    }
}
