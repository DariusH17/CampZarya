using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Collider))]
public class DestroyPlank : MonoBehaviour
{
    [Header("Required Item")]
    [SerializeField] private string requiredItemId = "axe";

    [Header("What Gets Removed")]
    [SerializeField] private GameObject objectToDisable;
    [SerializeField] private bool destroyInsteadOfDisable = false;

    [Header("Prompt")]
    [SerializeField] private Transform focusTarget;
    [SerializeField] private GameObject promptUI;

    [Header("Detection")]
    [SerializeField] private float maxDistance = 3f;
    [SerializeField] private float activationAngle = 12f;
    [SerializeField] private bool requireLineOfSight = true;
    [SerializeField] private LayerMask lineOfSightMask = ~0;

    [Header("Fade")]
    [SerializeField] private Image blackScreenOverlay;
    [SerializeField] private float fadeToBlackDuration = 0.5f;
    [SerializeField] private float blackHoldDuration = 1f;
    [SerializeField] private float fadeFromBlackDuration = 0.5f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip blockedSound;
    [SerializeField] private AudioClip breakingSound;

    [Header("Optional Trigger Activation")]
    [SerializeField] private bool enableTriggerOnSuccess = false;
    [SerializeField] private GameObject triggerObjectToEnable;

    private RESurvivalHorrorController playerController;
    private Camera playerCamera;

    private bool used;
    private bool blockedSoundPlayed;
    private bool interactionRunning;

    private void Awake()
    {
        if (focusTarget == null)
            focusTarget = transform;

        if (objectToDisable == null)
            objectToDisable = gameObject;

        playerController = FindFirstObjectByType<RESurvivalHorrorController>();

        if (playerController != null && playerCamera == null)
            playerCamera = playerController.GetComponentInChildren<Camera>();

        if (promptUI != null)
            promptUI.SetActive(false);

        SetOverlayAlpha(0f);
    }

    private void OnDisable()
    {
        SetPromptVisible(false);
    }

    private void Update()
    {
        if (used || interactionRunning)
        {
            SetPromptVisible(false);
            return;
        }

        if (playerController == null)
            playerController = FindFirstObjectByType<RESurvivalHorrorController>();

        if (playerController != null && playerCamera == null)
            playerCamera = playerController.GetComponentInChildren<Camera>();

        if (playerController == null || playerCamera == null || Keyboard.current == null)
        {
            SetPromptVisible(false);
            return;
        }

        if (playerController.IsInputLocked)
        {
            SetPromptVisible(false);
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            SetPromptVisible(false);
            return;
        }

        bool canInteract = IsPlayerLookingAtThis();
        SetPromptVisible(canInteract);

        if (!canInteract)
            return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
            TryInteract();
    }

    private void TryInteract()
    {
        if (SimpleInventory.Instance == null)
        {
            Debug.LogError("No SimpleInventory found in scene.");
            return;
        }

        if (SimpleInventory.Instance.HasKey(requiredItemId))
        {
            StartCoroutine(SuccessRoutine());
            return;
        }

        if (blockedSoundPlayed)
            return;

        blockedSoundPlayed = true;

        if (audioSource != null && blockedSound != null)
            audioSource.PlayOneShot(blockedSound);
    }

    private IEnumerator SuccessRoutine()
    {
        interactionRunning = true;
        used = true;
        SetPromptVisible(false);

        float totalLockTime = fadeToBlackDuration + blackHoldDuration + fadeFromBlackDuration + 0.05f;

        if (playerController != null)
            playerController.LockInputFor(totalLockTime);

        if (audioSource != null && breakingSound != null)
            audioSource.PlayOneShot(breakingSound);

        yield return FadeOverlay(0f, 1f, fadeToBlackDuration);
        yield return new WaitForSecondsRealtime(blackHoldDuration);
        yield return FadeOverlay(1f, 0f, fadeFromBlackDuration);

        if (enableTriggerOnSuccess && triggerObjectToEnable != null)
            triggerObjectToEnable.SetActive(true);

        if (objectToDisable != null)
        {
            if (destroyInsteadOfDisable)
                Destroy(objectToDisable);
            else
                objectToDisable.SetActive(false);
        }

        interactionRunning = false;
    }

    private bool IsPlayerLookingAtThis()
    {
        if (focusTarget == null || playerCamera == null)
            return false;

        Vector3 cameraPosition = playerCamera.transform.position;
        Vector3 toTarget = focusTarget.position - cameraPosition;

        float distance = toTarget.magnitude;
        if (distance > maxDistance || distance <= 0.001f)
            return false;

        float angle = Vector3.Angle(playerCamera.transform.forward, toTarget.normalized);
        if (angle > activationAngle)
            return false;

        if (!requireLineOfSight)
            return true;

        if (Physics.Raycast(
                cameraPosition,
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

    private IEnumerator FadeOverlay(float from, float to, float duration)
    {
        if (blackScreenOverlay == null)
            yield break;

        if (duration <= 0f)
        {
            SetOverlayAlpha(to);
            yield break;
        }

        float startTime = Time.unscaledTime;
        float endTime = startTime + duration;

        while (Time.unscaledTime < endTime)
        {
            float t = Mathf.InverseLerp(startTime, endTime, Time.unscaledTime);
            float curved = Mathf.SmoothStep(0f, 1f, t);
            SetOverlayAlpha(Mathf.Lerp(from, to, curved));
            yield return null;
        }

        SetOverlayAlpha(to);
    }

    private void SetOverlayAlpha(float alpha)
    {
        if (blackScreenOverlay == null)
            return;

        Color c = blackScreenOverlay.color;
        c.a = Mathf.Clamp01(alpha);
        blackScreenOverlay.color = c;
    }

    private void SetPromptVisible(bool visible)
    {
        if (promptUI != null && promptUI.activeSelf != visible)
            promptUI.SetActive(visible);
    }
}