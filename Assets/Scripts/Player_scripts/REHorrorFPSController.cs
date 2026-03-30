using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController))]
public class RESurvivalHorrorController : MonoBehaviour
{
    [SerializeField] private string mainMenuSceneName = "Main Menu";

    public const string MouseSensitivityPrefKey = "MouseSensitivity";
    public const float DefaultMouseSensitivity = 0.12f;
    public const float MinMouseSensitivity = 0.03f;
    public const float MaxMouseSensitivity = 0.35f;

    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private AudioSource footstepSource;

    private bool isInCaseBoardState;
    private bool preventCursorRelock;

    public bool IsInCaseBoardState => isInCaseBoardState;

    [Header("Look")]
    [SerializeField] private float targetHorizontalFov = 81f;
    [SerializeField] private float mouseSensitivityX = 0.12f;
    [SerializeField] private float mouseSensitivityY = 0.12f;
    [SerializeField] private float minPitch = -80f;
    [SerializeField] private float maxPitch = 80f;
    [SerializeField] private float lookSmoothTime = 0f;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2.2f;
    [SerializeField] private float runSpeed = 3.9f;
    [SerializeField] private float crouchSpeed = 1.35f;
    [SerializeField] private float backwardMultiplier = 0.80f;
    [SerializeField] private float strafeMultiplier = 0.85f;
    [SerializeField] private float moveSmoothTime = 0.08f;

    [Header("Gravity")]
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float groundedForce = -2f;

    [Header("Stance")]
    [SerializeField] private float standingHeight = 3.0f;
    [SerializeField] private float crouchingHeight = 2.0f;
    [SerializeField] private float standingCameraY = 2.8f;
    [SerializeField] private float crouchingCameraY = 1.8f;
    [SerializeField] private float stanceLerpSpeed = 10f;
    [SerializeField] private LayerMask obstructionMask = ~0;

    [Header("Quick Turn")]
    [SerializeField] private Key quickTurnKey = Key.Q;
    [SerializeField] private float quickTurnDuration = 0.10f;

    [Header("Optional Camera Motion")]
    [SerializeField] private bool useHeadBob = false;
    [SerializeField] private float headBobAmplitude = 0.008f;
    [SerializeField] private float headBobFrequencyWalk = 7f;
    [SerializeField] private float headBobFrequencyRun = 9f;

    [Header("Footsteps")]
    [SerializeField] private AudioClip[] defaultFootstepClips;
    [SerializeField] private float walkStepInterval = 0.52f;
    [SerializeField] private float runStepInterval = 0.36f;
    [SerializeField] private float crouchStepInterval = 0.68f;
    [SerializeField] private float footstepVolume = 0.55f;
    [SerializeField] private float minSpeedForFootsteps = 0.2f;
    [SerializeField] private float resetSequenceAfterStopTime = 0.45f;

    private CharacterController controller;

    private Vector3 planarVelocity;
    private Vector3 planarVelocityRef;
    private float verticalVelocity;

    private float yaw;
    private float pitch;

    private Vector2 smoothedLookDelta;
    private Vector2 lookDeltaVelocity;

    private float currentCameraY;
    private float headBobTimer;
    private float footstepTimer;
    private float footstepStopTimer;

    private int footstepSequenceIndex;

    private bool crouchToggle;
    private bool isCrouched;

    private bool quickTurning;
    private float quickTurnStartYaw;
    private float quickTurnTargetYaw;
    private float quickTurnTimer;

    private float inputLockedUntil;
    private int suppressMovementUntilFrame = -1;

    public bool IsInputLocked => Time.unscaledTime < inputLockedUntil;

    private bool useTemporaryHorizontalFov;
    private float temporaryHorizontalFov;

    public float DefaultHorizontalFov => targetHorizontalFov;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();

        if (cameraPivot == null && playerCamera != null)
            cameraPivot = playerCamera.transform.parent;

        if (footstepSource == null)
            footstepSource = GetComponentInChildren<AudioSource>();

        yaw = transform.eulerAngles.y;
        currentCameraY = standingCameraY;
        LoadSavedMouseSensitivity();

        controller.height = standingHeight;
        controller.center = Vector3.up * (standingHeight * 0.5f);
    }

    private void LoadSavedMouseSensitivity()
    {
        float savedSensitivity = PlayerPrefs.GetFloat(
            MouseSensitivityPrefKey,
            DefaultMouseSensitivity
        );

        ApplyMouseSensitivity(savedSensitivity);
    }

    public void SetMouseSensitivity(float sensitivity)
    {
        ApplyMouseSensitivity(sensitivity);

        PlayerPrefs.SetFloat(MouseSensitivityPrefKey, mouseSensitivityX);
        PlayerPrefs.Save();
    }

    public float GetMouseSensitivity()
    {
        return mouseSensitivityX;
    }

    private void ApplyMouseSensitivity(float sensitivity)
    {
        float clamped = Mathf.Clamp(sensitivity, MinMouseSensitivity, MaxMouseSensitivity);

        mouseSensitivityX = clamped;
        mouseSensitivityY = clamped;
    }

    private void Start()
    {
        if (playerCamera == null)
            Debug.LogError("Player Camera is not assigned.");

        if (cameraPivot == null)
            Debug.LogError("Camera Pivot is not assigned.");

        if (footstepSource == null)
            Debug.LogWarning("Footstep AudioSource is not assigned. Footsteps will not play.");

        ApplyHorizontalFov();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        ApplyHorizontalFov();
        HandleCursor();

        if (IsInputLocked || isInCaseBoardState)
        {
            planarVelocity = Vector3.zero;
            planarVelocityRef = Vector3.zero;
            verticalVelocity = 0f;

            footstepTimer = 0f;
            footstepStopTimer = resetSequenceAfterStopTime;

            ApplyCameraHeightAndBob();
            return;
        }

        HandleCrouchInput();
        HandleQuickTurnInput();
        HandleLook();
        HandleStance();
        HandleMovement();
        HandleFootsteps();
        ApplyCameraHeightAndBob();
    }

    private void ApplyHorizontalFov()
    {
        if (playerCamera == null)
            return;

        float horizontalFov = useTemporaryHorizontalFov
            ? temporaryHorizontalFov
            : targetHorizontalFov;

        playerCamera.fieldOfView =
            Camera.HorizontalToVerticalFieldOfView(horizontalFov, playerCamera.aspect);
    }

    private void HandleCursor()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            bool cursorIsUnlocked =
                Cursor.lockState != CursorLockMode.Locked || Cursor.visible;

            if (cursorIsUnlocked)
            {
                SceneManager.LoadScene(mainMenuSceneName);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            return;
        }

        if (preventCursorRelock)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void HandleCrouchInput()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.cKey.wasPressedThisFrame)
            crouchToggle = !crouchToggle;
    }

    private void HandleQuickTurnInput()
    {
        if (Keyboard.current == null || Cursor.lockState != CursorLockMode.Locked)
            return;

        if (!quickTurning && Keyboard.current[quickTurnKey].wasPressedThisFrame)
        {
            quickTurning = true;
            quickTurnTimer = 0f;
            quickTurnStartYaw = yaw;
            quickTurnTargetYaw = yaw + 180f;
        }
    }

    private void HandleLook()
    {
        if (Cursor.lockState != CursorLockMode.Locked || cameraPivot == null)
            return;

        Vector2 rawDelta = Vector2.zero;

        if (Mouse.current != null)
            rawDelta = Mouse.current.delta.ReadValue();

        Vector2 finalDelta;

        if (lookSmoothTime > 0f)
        {
            smoothedLookDelta = Vector2.SmoothDamp(
                smoothedLookDelta,
                rawDelta,
                ref lookDeltaVelocity,
                lookSmoothTime
            );
            finalDelta = smoothedLookDelta;
        }
        else
        {
            finalDelta = rawDelta;
        }

        pitch -= finalDelta.y * mouseSensitivityY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        if (quickTurning)
        {
            quickTurnTimer += Time.deltaTime;
            float t = Mathf.Clamp01(quickTurnTimer / quickTurnDuration);
            yaw = Mathf.LerpAngle(quickTurnStartYaw, quickTurnTargetYaw, t);

            if (t >= 1f)
                quickTurning = false;
        }
        else
        {
            yaw += finalDelta.x * mouseSensitivityX;
        }

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void HandleMovement()
    {
        Vector2 rawInput = ReadMoveInput();

        bool runHeld = Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
        bool movingForward = rawInput.y > 0.1f;

        Vector2 weightedInput = rawInput;
        weightedInput.x *= strafeMultiplier;

        if (weightedInput.y < 0f)
            weightedInput.y *= backwardMultiplier;

        weightedInput = Vector2.ClampMagnitude(weightedInput, 1f);

        float targetSpeed;

        if (isCrouched)
        {
            targetSpeed = crouchSpeed;
        }
        else if (runHeld && movingForward)
        {
            targetSpeed = runSpeed;
        }
        else
        {
            targetSpeed = walkSpeed;
        }

        Vector3 desiredPlanarVelocity =
            (transform.right * weightedInput.x + transform.forward * weightedInput.y) * targetSpeed;

        planarVelocity = Vector3.SmoothDamp(
            planarVelocity,
            desiredPlanarVelocity,
            ref planarVelocityRef,
            moveSmoothTime
        );

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = groundedForce;
        else
            verticalVelocity += gravity * Time.deltaTime;

        Vector3 fullVelocity = planarVelocity + Vector3.up * verticalVelocity;
        CollisionFlags flags = controller.Move(fullVelocity * Time.deltaTime);

        if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            verticalVelocity = 0f;
    }

    private void HandleFootsteps()
    {
        if (footstepSource == null)
            return;

        if (defaultFootstepClips == null || defaultFootstepClips.Length == 0)
            return;

        Vector3 horizontalVelocity = new Vector3(planarVelocity.x, 0f, planarVelocity.z);
        float horizontalSpeed = horizontalVelocity.magnitude;

        bool canPlayFootsteps = controller.isGrounded && horizontalSpeed >= minSpeedForFootsteps;

        if (!canPlayFootsteps)
        {
            footstepTimer = 0f;
            footstepStopTimer += Time.deltaTime;

            if (footstepStopTimer >= resetSequenceAfterStopTime)
                footstepSequenceIndex = 0;

            return;
        }

        footstepStopTimer = 0f;

        float stepInterval = walkStepInterval;

        bool isMovingForward = ReadMoveInput().y > 0.1f;
        bool isRunning = !isCrouched &&
                         Keyboard.current != null &&
                         Keyboard.current.leftShiftKey.isPressed &&
                         isMovingForward;

        if (isCrouched)
            stepInterval = crouchStepInterval;
        else if (isRunning)
            stepInterval = runStepInterval;

        footstepTimer += Time.deltaTime;

        if (footstepTimer >= stepInterval)
        {
            PlayFootstepInSequence();
            footstepTimer = 0f;
        }
    }

    private void PlayFootstepInSequence()
    {
        if (defaultFootstepClips == null || defaultFootstepClips.Length == 0)
            return;

        if (footstepSequenceIndex >= defaultFootstepClips.Length)
            footstepSequenceIndex = 0;

        AudioClip clip = defaultFootstepClips[footstepSequenceIndex];
        footstepSequenceIndex = (footstepSequenceIndex + 1) % defaultFootstepClips.Length;

        if (clip == null)
            return;

        footstepSource.pitch = 1f;
        footstepSource.PlayOneShot(clip, footstepVolume);
    }

    private void HandleStance()
    {
        bool wantsCrouch = crouchToggle;

        if (!wantsCrouch && !HasRoomToStand())
            wantsCrouch = true;

        isCrouched = wantsCrouch;

        float targetHeight = isCrouched ? crouchingHeight : standingHeight;
        controller.height = Mathf.Lerp(controller.height, targetHeight, stanceLerpSpeed * Time.deltaTime);
        controller.center = Vector3.up * (controller.height * 0.5f);
    }

    private void ApplyCameraHeightAndBob()
    {
        if (cameraPivot == null)
            return;

        float targetCameraY = isCrouched ? crouchingCameraY : standingCameraY;
        currentCameraY = Mathf.Lerp(currentCameraY, targetCameraY, stanceLerpSpeed * Time.deltaTime);

        float bobOffset = 0f;
        float horizontalSpeed = new Vector3(planarVelocity.x, 0f, planarVelocity.z).magnitude;

        if (useHeadBob && controller != null && controller.enabled && controller.isGrounded && horizontalSpeed > 0.15f)
        {
            bool isRunning = horizontalSpeed > (walkSpeed + runSpeed) * 0.5f;
            float bobFrequency = isRunning ? headBobFrequencyRun : headBobFrequencyWalk;

            headBobTimer += Time.deltaTime * bobFrequency;
            bobOffset = Mathf.Sin(headBobTimer) * headBobAmplitude;
        }
        else
        {
            headBobTimer = 0f;
        }

        cameraPivot.localPosition = new Vector3(0f, currentCameraY + bobOffset, 0f);
    }

    private Vector2 ReadMoveInput()
    {
        if (Keyboard.current == null)
            return Vector2.zero;

        if (IsInputLocked || Time.frameCount <= suppressMovementUntilFrame)
            return Vector2.zero;

        Vector2 input = Vector2.zero;

        if (Keyboard.current.wKey.isPressed) input.y += 1f;
        if (Keyboard.current.sKey.isPressed) input.y -= 1f;
        if (Keyboard.current.aKey.isPressed) input.x -= 1f;
        if (Keyboard.current.dKey.isPressed) input.x += 1f;

        return Vector2.ClampMagnitude(input, 1f);
    }

    private bool HasRoomToStand()
    {
        if (controller.height >= standingHeight - 0.02f)
            return true;

        float extraHeightNeeded = standingHeight - controller.height;
        float radius = controller.radius * 0.9f;

        Vector3 origin = transform.position + Vector3.up * controller.height;

        return !Physics.SphereCast(
            origin,
            radius,
            Vector3.up,
            out _,
            extraHeightNeeded,
            obstructionMask,
            QueryTriggerInteraction.Ignore
        );
    }

    public void LockInputFor(float duration)
    {
        if (duration <= 0f)
            return;

        inputLockedUntil = Mathf.Max(inputLockedUntil, Time.unscaledTime + duration);

        planarVelocity = Vector3.zero;
        planarVelocityRef = Vector3.zero;
        verticalVelocity = 0f;

        quickTurning = false;
        quickTurnTimer = 0f;

        smoothedLookDelta = Vector2.zero;
        lookDeltaVelocity = Vector2.zero;

        footstepTimer = 0f;
        footstepStopTimer = resetSequenceAfterStopTime;
    }

    public void ClearMovementForNextFrames(int frameCount = 2)
    {
        int frames = Mathf.Max(1, frameCount);
        suppressMovementUntilFrame = Mathf.Max(suppressMovementUntilFrame, Time.frameCount + frames);

        planarVelocity = Vector3.zero;
        planarVelocityRef = Vector3.zero;
        verticalVelocity = 0f;
    }

    public void ForceLookRotation(Quaternion worldRotation, float newPitch = 0f)
    {
        yaw = worldRotation.eulerAngles.y;
        pitch = Mathf.Clamp(newPitch, minPitch, maxPitch);

        quickTurning = false;
        quickTurnTimer = 0f;

        smoothedLookDelta = Vector2.zero;
        lookDeltaVelocity = Vector2.zero;

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    public void SetTemporaryHorizontalFov(float horizontalFov)
    {
        useTemporaryHorizontalFov = true;
        temporaryHorizontalFov = Mathf.Max(1f, horizontalFov);
    }

    public void ClearTemporaryHorizontalFov()
    {
        useTemporaryHorizontalFov = false;
    }

    public void EnterCaseBoardState(Transform boardViewPoint)
    {
        if (isInCaseBoardState || boardViewPoint == null)
            return;

        isInCaseBoardState = true;
        preventCursorRelock = true;

        planarVelocity = Vector3.zero;
        planarVelocityRef = Vector3.zero;
        verticalVelocity = 0f;

        quickTurning = false;
        quickTurnTimer = 0f;

        smoothedLookDelta = Vector2.zero;
        lookDeltaVelocity = Vector2.zero;

        bool hadControllerEnabled = controller != null && controller.enabled;

        if (hadControllerEnabled)
            controller.enabled = false;

        Physics.SyncTransforms();

        transform.position = boardViewPoint.position;

        float targetPitch = boardViewPoint.eulerAngles.x;
        if (targetPitch > 180f)
            targetPitch -= 360f;

        ForceLookRotation(boardViewPoint.rotation, targetPitch);

        Physics.SyncTransforms();

        if (hadControllerEnabled)
        {
            controller.enabled = true;
            controller.Move(Vector3.zero);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ExitCaseBoardState()
    {
        if (!isInCaseBoardState)
            return;

        isInCaseBoardState = false;
        preventCursorRelock = false;

        planarVelocity = Vector3.zero;
        planarVelocityRef = Vector3.zero;
        verticalVelocity = 0f;

        quickTurning = false;
        quickTurnTimer = 0f;

        smoothedLookDelta = Vector2.zero;
        lookDeltaVelocity = Vector2.zero;

        ClearMovementForNextFrames(2);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void SetPreventCursorRelock(bool blocked)
    {
        preventCursorRelock = blocked;

        if (blocked)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}