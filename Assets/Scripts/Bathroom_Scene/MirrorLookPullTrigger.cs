using System.Collections;
using UnityEngine;

public class MirrorLookPullTrigger : MonoBehaviour
{
    [Header("Mirror Targets")]
    [SerializeField] private Transform mirrorCheckTarget;
    [SerializeField] private Transform mirrorLookTarget;

    [SerializeField] private DreamPhaseController dreamPhaseController;

    [Header("Monster")]
    [SerializeField] private GameObject monsterRoot;
    [SerializeField] private Camera mirrorCamera;
    [SerializeField] private string mirrorMonsterLayerName = "MirrorMonster";
    [SerializeField] private string visibleMonsterLayerName = "Default";

    [Header("Audio")]
    [SerializeField] private AudioSource scareAudioSource;
    [SerializeField] private AudioClip mirrorAppearSound;
    [SerializeField] private AudioClip jumpscareSound;

    [Header("First Mirror Reveal")]
    [SerializeField] private float activationAngle = 18f;
    [SerializeField] private float turnDuration = 0.35f;
    [SerializeField] private float reflectionVisibleDuration = 0.5f;
    [SerializeField] private int clearMovementFrames = 3;

    [Header("Second Jumpscare")]
    [SerializeField] private float secondScareCooldown = 2f;
    [SerializeField] private bool requireLookAwayBeforeSecondScare = true;
    [SerializeField] private float jumpscareVisibleDuration = 0.12f;
    [SerializeField] private float jumpscareLockDuration = 0.18f;
    [SerializeField] private Vector3 jumpscareOffsetFromCamera = new Vector3(0f, -1.05f, 0.75f);
    [SerializeField] private Vector3 jumpscareRotationOffset = new Vector3(0f, 180f, 0f);

    [Header("Post Jumpscare Cleanup")]
    [SerializeField] private GameObject objectToDisableAfterJumpscareLock;
    [SerializeField] private GameObject objectToEnableAfterJumpscareReset1;
    [SerializeField] private GameObject objectToEnableAfterJumpscareReset2;

    private RESurvivalHorrorController horrorController;
    private Transform playerRoot;
    private Camera playerCamera;
    private Transform cameraPivot;

    private int mirrorMonsterLayer = -1;
    private int visibleMonsterLayer = -1;

    private Vector3 monsterStartPosition;
    private Quaternion monsterStartRotation;

    private bool armed;
    private bool firstRevealDone;
    private bool firstRoutineRunning;
    private bool secondRoutineRunning;
    private bool secondScareDone;
    private bool hasLookedAwaySinceFirstReveal;

    private float secondScareReadyTime;

    private void Awake()
    {
        mirrorMonsterLayer = LayerMask.NameToLayer(mirrorMonsterLayerName);
        visibleMonsterLayer = LayerMask.NameToLayer(visibleMonsterLayerName);

        if (mirrorMonsterLayer == -1)
            Debug.LogError($"Layer '{mirrorMonsterLayerName}' does not exist.");

        if (visibleMonsterLayer == -1)
            Debug.LogError($"Layer '{visibleMonsterLayerName}' does not exist.");

        if (monsterRoot != null)
        {
            monsterStartPosition = monsterRoot.transform.position;
            monsterStartRotation = monsterRoot.transform.rotation;

            if (mirrorMonsterLayer != -1)
                SetLayerRecursively(monsterRoot, mirrorMonsterLayer);
        }

        if (mirrorCamera != null && mirrorMonsterLayer != -1)
            SetLayerVisibleOnCamera(mirrorCamera, mirrorMonsterLayer, false);

        if (objectToEnableAfterJumpscareReset1 != null)
            objectToEnableAfterJumpscareReset1.SetActive(false);

        if (objectToEnableAfterJumpscareReset2 != null)
            objectToEnableAfterJumpscareReset2.SetActive(false);
    }

    public void BindPlayer(RESurvivalHorrorController controller)
    {
        horrorController = controller;

        if (horrorController == null)
            return;

        playerRoot = horrorController.transform;
        playerCamera = playerRoot.GetComponentInChildren<Camera>();

        if (playerCamera != null)
            cameraPivot = playerCamera.transform.parent;
    }

    public void Arm()
    {
        armed = true;
    }

    public void Disarm()
    {
        armed = false;
    }

    private void Update()
    {
        if (!HasValidReferences())
            return;

        bool lookingAtMirrorZone = IsLookingAtMirrorZone();

        if (armed && !firstRevealDone && !firstRoutineRunning && lookingAtMirrorZone)
        {
            StartCoroutine(FirstMirrorRevealRoutine());
            return;
        }

        if (!firstRevealDone || secondScareDone || secondRoutineRunning)
            return;

        if (!lookingAtMirrorZone)
            hasLookedAwaySinceFirstReveal = true;

        if (Time.unscaledTime < secondScareReadyTime)
            return;

        if (requireLookAwayBeforeSecondScare && !hasLookedAwaySinceFirstReveal)
            return;

        if (lookingAtMirrorZone)
            StartCoroutine(SecondJumpscareRoutine(true));
    }

    private bool HasValidReferences()
    {
        if (horrorController == null)
            return false;

        if (playerRoot == null)
            playerRoot = horrorController.transform;

        if (playerCamera == null && playerRoot != null)
            playerCamera = playerRoot.GetComponentInChildren<Camera>();

        if (cameraPivot == null && playerCamera != null)
            cameraPivot = playerCamera.transform.parent;

        if (playerRoot == null || playerCamera == null || cameraPivot == null)
            return false;

        if (mirrorCheckTarget == null || mirrorLookTarget == null)
            return false;

        if (monsterRoot == null)
            return false;

        if (mirrorCamera == null)
            return false;

        if (mirrorMonsterLayer == -1 || visibleMonsterLayer == -1)
            return false;

        return true;
    }

    private bool IsLookingAtMirrorZone()
    {
        Vector3 camPos = playerCamera.transform.position;
        Vector3 toCheckTarget = mirrorCheckTarget.position - camPos;

        if (toCheckTarget.sqrMagnitude < 0.0001f)
            return false;

        float angle = Vector3.Angle(playerCamera.transform.forward, toCheckTarget.normalized);
        return angle <= activationAngle;
    }

    private IEnumerator FirstMirrorRevealRoutine()
    {
        firstRoutineRunning = true;
        armed = false;

        float totalLockDuration = turnDuration + reflectionVisibleDuration;

        horrorController.LockInputFor(totalLockDuration);
        horrorController.ClearMovementForNextFrames(clearMovementFrames);

        Quaternion startYawRotation = Quaternion.Euler(0f, playerRoot.eulerAngles.y, 0f);
        float startPitch = NormalizeAngle(cameraPivot.localEulerAngles.x);

        GetTargetLook(out Quaternion targetYawRotation, out float targetPitch);

        float elapsed = 0f;

        while (elapsed < turnDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / turnDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            Quaternion currentYaw = Quaternion.Slerp(startYawRotation, targetYawRotation, t);
            float currentPitch = Mathf.Lerp(startPitch, targetPitch, t);

            horrorController.ForceLookRotation(currentYaw, currentPitch);
            yield return null;
        }

        horrorController.ForceLookRotation(targetYawRotation, targetPitch);

        SetMonsterToMirrorOnlyState();

        if (scareAudioSource != null && mirrorAppearSound != null)
            scareAudioSource.PlayOneShot(mirrorAppearSound);

        SetLayerVisibleOnCamera(mirrorCamera, mirrorMonsterLayer, true);

        if (reflectionVisibleDuration > 0f)
            yield return new WaitForSecondsRealtime(reflectionVisibleDuration);

        SetLayerVisibleOnCamera(mirrorCamera, mirrorMonsterLayer, false);

        horrorController.ClearMovementForNextFrames(clearMovementFrames);

        firstRevealDone = true;
        hasLookedAwaySinceFirstReveal = false;
        secondScareReadyTime = Time.unscaledTime + secondScareCooldown;

        firstRoutineRunning = false;
    }

    private IEnumerator SecondJumpscareRoutine(bool markSequenceAsUsed)
    {
        secondRoutineRunning = true;

        if (markSequenceAsUsed)
            secondScareDone = true;

        float lockTime = Mathf.Max(jumpscareLockDuration, jumpscareVisibleDuration);

        horrorController.LockInputFor(lockTime);
        horrorController.ClearMovementForNextFrames(clearMovementFrames);

        PlaceMonsterInFrontOfPlayer();
        SetLayerRecursively(monsterRoot, visibleMonsterLayer);

        if (scareAudioSource != null && jumpscareSound != null)
            scareAudioSource.PlayOneShot(jumpscareSound);

        if (objectToDisableAfterJumpscareLock != null)
            StartCoroutine(DisableObjectAfterDelay(jumpscareLockDuration));

        if (jumpscareVisibleDuration > 0f)
            yield return new WaitForSecondsRealtime(jumpscareVisibleDuration);

        SetMonsterToMirrorOnlyState();
        SetLayerVisibleOnCamera(mirrorCamera, mirrorMonsterLayer, false);

        if (objectToEnableAfterJumpscareReset1 != null)
            objectToEnableAfterJumpscareReset1.SetActive(true);

        if (objectToEnableAfterJumpscareReset2 != null)
            objectToEnableAfterJumpscareReset2.SetActive(true);

        if (dreamPhaseController != null)
            dreamPhaseController.PlayPostJumpscareReturnSequence();

        secondRoutineRunning = false;
    }

    private IEnumerator DisableObjectAfterDelay(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        if (objectToDisableAfterJumpscareLock != null)
            objectToDisableAfterJumpscareLock.SetActive(false);
    }

    private void PlaceMonsterInFrontOfPlayer()
    {
        Transform cam = playerCamera.transform;

        Vector3 spawnPosition =
            cam.position +
            cam.right * jumpscareOffsetFromCamera.x +
            cam.up * jumpscareOffsetFromCamera.y +
            cam.forward * jumpscareOffsetFromCamera.z;

        monsterRoot.transform.position = spawnPosition;

        Quaternion faceCameraRotation = Quaternion.LookRotation(
            (cam.position - spawnPosition).normalized,
            Vector3.up
        );

        monsterRoot.transform.rotation =
            faceCameraRotation * Quaternion.Euler(jumpscareRotationOffset);
    }

    private void SetMonsterToMirrorOnlyState()
    {
        monsterRoot.transform.position = monsterStartPosition;
        monsterRoot.transform.rotation = monsterStartRotation;
        SetLayerRecursively(monsterRoot, mirrorMonsterLayer);
    }

    private void GetTargetLook(out Quaternion yawRotation, out float pitch)
    {
        Vector3 origin = cameraPivot.position;
        Vector3 direction = mirrorLookTarget.position - origin;

        if (direction.sqrMagnitude < 0.0001f)
        {
            yawRotation = Quaternion.Euler(0f, playerRoot.eulerAngles.y, 0f);
            pitch = 0f;
            return;
        }

        Quaternion fullLook = Quaternion.LookRotation(direction.normalized, Vector3.up);

        float yaw = fullLook.eulerAngles.y;
        pitch = NormalizeAngle(fullLook.eulerAngles.x);

        yawRotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private void SetLayerVisibleOnCamera(Camera cam, int layer, bool visible)
    {
        int bit = 1 << layer;

        if (visible)
            cam.cullingMask |= bit;
        else
            cam.cullingMask &= ~bit;
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        if (obj == null)
            return;

        obj.layer = layer;

        foreach (Transform child in obj.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    private float NormalizeAngle(float angle)
    {
        angle %= 360f;
        if (angle > 180f)
            angle -= 360f;
        return angle;
    }

    public void TriggerFirstRevealNow()
    {
        if (!HasValidReferences())
            return;

        if (firstRoutineRunning || secondRoutineRunning || firstRevealDone)
            return;

        StartCoroutine(FirstMirrorRevealRoutine());
    }

    public void TriggerSecondJumpscareNow()
    {
        if (!HasValidReferences())
            return;

        if (firstRoutineRunning || secondRoutineRunning)
            return;

        StartCoroutine(SecondJumpscareRoutine(false));
    }

    public void ResetSequenceState()
    {
        StopAllCoroutines();

        armed = false;
        firstRevealDone = false;
        firstRoutineRunning = false;
        secondRoutineRunning = false;
        secondScareDone = false;
        hasLookedAwaySinceFirstReveal = false;
        secondScareReadyTime = 0f;

        if (monsterRoot != null)
            SetMonsterToMirrorOnlyState();

        if (mirrorCamera != null && mirrorMonsterLayer != -1)
            SetLayerVisibleOnCamera(mirrorCamera, mirrorMonsterLayer, false);

        if (objectToEnableAfterJumpscareReset1 != null)
            objectToEnableAfterJumpscareReset1.SetActive(false);

        if (objectToEnableAfterJumpscareReset2 != null)
            objectToEnableAfterJumpscareReset2.SetActive(false);
    }
}