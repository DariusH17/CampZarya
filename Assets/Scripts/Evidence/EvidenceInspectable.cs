using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider))]
public class EvidenceInspectable : MonoBehaviour
{
    [Header("Evidence")]
    [SerializeField] private string evidenceId = "Dorm1Evidence";
    [SerializeField] private bool disableObjectAfterInspect = true;

    [Header("References")]
    [SerializeField] private Transform focusTarget;
    [SerializeField] private GameObject promptUI;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip inspectSound;
    [SerializeField] private RESurvivalHorrorController playerController;

    [Header("Detection")]
    [SerializeField] private float maxDistance = 3f;
    [SerializeField] private float activationAngle = 12f;
    [SerializeField] private bool requireLineOfSight = true;
    [SerializeField] private LayerMask lineOfSightMask = ~0;

    [Header("Inspect Camera")]
    [SerializeField] private float inspectHorizontalFov = 70f;
    [SerializeField] private float turnDuration = 0.20f;
    [SerializeField] private float holdDuration = 1.00f;
    [SerializeField] private int clearMovementFrames = 3;

    private Camera playerCamera;
    private Transform playerRoot;
    private Transform cameraPivot;

    private bool inspected;
    private bool routineRunning;

    private void Awake()
    {
        if (focusTarget == null)
            focusTarget = transform;

        if (playerController == null)
            playerController = FindFirstObjectByType<RESurvivalHorrorController>();

        if (playerController != null)
        {
            playerRoot = playerController.transform;
            playerCamera = playerRoot.GetComponentInChildren<Camera>();

            if (playerCamera != null)
                cameraPivot = playerCamera.transform.parent;
        }

        if (promptUI != null)
            promptUI.SetActive(false);
    }

    private void OnDisable()
    {
        if (promptUI != null)
            promptUI.SetActive(false);
    }

    private void Update()
    {
        if (inspected || routineRunning)
        {
            SetPromptVisible(false);
            return;
        }

        if (!HasValidReferences())
        {
            SetPromptVisible(false);
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked || Keyboard.current == null)
        {
            SetPromptVisible(false);
            return;
        }

        bool canInspect = IsPlayerLookingAtThis();

        SetPromptVisible(canInspect);

        if (canInspect && Keyboard.current.eKey.wasPressedThisFrame)
            StartCoroutine(InspectRoutine());
    }

    private bool HasValidReferences()
    {
        if (playerController == null)
            return false;

        if (playerRoot == null)
            playerRoot = playerController.transform;

        if (playerCamera == null && playerRoot != null)
            playerCamera = playerRoot.GetComponentInChildren<Camera>();

        if (cameraPivot == null && playerCamera != null)
            cameraPivot = playerCamera.transform.parent;

        return playerRoot != null && playerCamera != null && cameraPivot != null && focusTarget != null;
    }

    private bool IsPlayerLookingAtThis()
    {
        Vector3 camPos = playerCamera.transform.position;
        Vector3 toTarget = focusTarget.position - camPos;

        float distance = toTarget.magnitude;
        if (distance > maxDistance || distance <= 0.001f)
            return false;

        float angle = Vector3.Angle(playerCamera.transform.forward, toTarget.normalized);
        if (angle > activationAngle)
            return false;

        if (!requireLineOfSight)
            return true;

        if (Physics.Raycast(
                camPos,
                toTarget.normalized,
                out RaycastHit hit,
                distance + 0.05f,
                lineOfSightMask,
                QueryTriggerInteraction.Ignore))
        {
            return hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform);
        }

        return false;
    }

    private IEnumerator InspectRoutine()
    {
        routineRunning = true;
        SetPromptVisible(false);

        float zoomOutDuration = turnDuration;
        float totalLockTime = turnDuration + holdDuration + zoomOutDuration + 0.05f;

        playerController.LockInputFor(totalLockTime);
        playerController.ClearMovementForNextFrames(clearMovementFrames);

        Quaternion startYawRotation = Quaternion.Euler(0f, playerRoot.eulerAngles.y, 0f);
        float startPitch = NormalizeAngle(cameraPivot.localEulerAngles.x);

        GetTargetLook(out Quaternion targetYawRotation, out float targetPitch);

        float defaultFov = playerController.DefaultHorizontalFov;

        // Turn + zoom in
        float elapsed = 0f;
        while (elapsed < turnDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / turnDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            Quaternion currentYaw = Quaternion.Slerp(startYawRotation, targetYawRotation, t);
            float currentPitch = Mathf.Lerp(startPitch, targetPitch, t);
            float currentFov = Mathf.Lerp(defaultFov, inspectHorizontalFov, t);

            playerController.ForceLookRotation(currentYaw, currentPitch);
            playerController.SetTemporaryHorizontalFov(currentFov);

            yield return null;
        }

        playerController.ForceLookRotation(targetYawRotation, targetPitch);
        playerController.SetTemporaryHorizontalFov(inspectHorizontalFov);

        if (audioSource != null && inspectSound != null)
            audioSource.PlayOneShot(inspectSound);

        if (holdDuration > 0f)
            yield return new WaitForSecondsRealtime(holdDuration);

        if (SimpleInventory.Instance != null)
        {
            SimpleInventory.Instance.AddKey(evidenceId);
        }
        else
        {
            Debug.LogError("No SimpleInventory found in scene.");
        }

        // Zoom out smoothly instead of snapping back
        elapsed = 0f;
        while (elapsed < zoomOutDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / zoomOutDuration);
            t = Mathf.SmoothStep(0f, 1f, t);

            float currentFov = Mathf.Lerp(inspectHorizontalFov, defaultFov, t);

            // Keep camera looking at the object during zoom-out
            playerController.ForceLookRotation(targetYawRotation, targetPitch);
            playerController.SetTemporaryHorizontalFov(currentFov);

            yield return null;
        }

        playerController.ForceLookRotation(targetYawRotation, targetPitch);
        playerController.ClearTemporaryHorizontalFov();

        inspected = true;

        if (disableObjectAfterInspect)
            gameObject.SetActive(false);

        routineRunning = false;
    }

    private void GetTargetLook(out Quaternion yawRotation, out float pitch)
    {
        Vector3 origin = cameraPivot.position;
        Vector3 direction = focusTarget.position - origin;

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

    private float NormalizeAngle(float angle)
    {
        angle %= 360f;
        if (angle > 180f)
            angle -= 360f;
        return angle;
    }

    private void SetPromptVisible(bool visible)
    {
        if (promptUI != null && promptUI.activeSelf != visible)
            promptUI.SetActive(visible);
    }
}