using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Collider))]
public class KeyPickup : MonoBehaviour
{
    [Header("Key")]
    [SerializeField] private string keyId = "DormKey";
    [SerializeField] private bool destroyOnPickup = false;

    [Header("References")]
    [SerializeField] private Transform focusTarget;
    [SerializeField] private GameObject promptUI;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip pickupSound;

    [Header("Interaction")]
    [SerializeField] private float maxDistance = 3f;
    [SerializeField] private float activationAngle = 12f;
    [SerializeField] private bool requireLineOfSight = true;
    [SerializeField] private LayerMask lineOfSightMask = ~0;

    [Header("Optional Delayed Extra Sound")]
    [SerializeField] private bool playDelayedExtraSound = false;
    [SerializeField] private AudioSource delayedExtraSoundSource;
    [SerializeField] private AudioClip delayedExtraSoundClip;
    [SerializeField] private float delayedExtraSoundDelay = 2f;

    [Header("Optional Trigger Activation")]
    [SerializeField] private bool enableTrigger = false;
    [SerializeField] private GameObject triggerObjectToEnable;

    private bool pickedUp;
    private bool pickupInProgress;

    public string KeyId => keyId;
    public bool IsPickedUp => pickedUp;

    private void Awake()
    {
        if (focusTarget == null)
            focusTarget = transform;

        if (playerCamera == null)
            playerCamera = FindPlayerCamera();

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
        if (pickedUp || pickupInProgress)
        {
            SetPromptVisible(false);
            return;
        }

        if (playerCamera == null)
            playerCamera = FindPlayerCamera();

        if (playerCamera == null || Keyboard.current == null)
        {
            SetPromptVisible(false);
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            SetPromptVisible(false);
            return;
        }

        bool canPickup = CanInteract();

        SetPromptVisible(canPickup);

        if (canPickup && Keyboard.current.eKey.wasPressedThisFrame)
            TryPickup();
    }

    public void TryPickup()
    {
        if (pickedUp || pickupInProgress)
            return;

        if (SimpleInventory.Instance == null)
        {
            Debug.LogError("No SimpleInventory found in scene.");
            return;
        }

        StartCoroutine(PickupRoutine());
    }

    private IEnumerator PickupRoutine()
    {
        pickupInProgress = true;
        pickedUp = true;
        SetPromptVisible(false);

        SimpleInventory.Instance.AddKey(keyId);

        float waitBeforeDisable = 0f;

        if (audioSource != null && pickupSound != null)
        {
            audioSource.PlayOneShot(pickupSound);

            if (audioSource.gameObject == gameObject)
                waitBeforeDisable = pickupSound.length;
        }

        if (waitBeforeDisable > 0f)
            yield return new WaitForSeconds(waitBeforeDisable);

        HidePickupObjectImmediately();

        if (playDelayedExtraSound && delayedExtraSoundSource != null && delayedExtraSoundClip != null)
        {
            if (delayedExtraSoundDelay > 0f)
                yield return new WaitForSeconds(delayedExtraSoundDelay);

            delayedExtraSoundSource.PlayOneShot(delayedExtraSoundClip);
        }

        if (enableTrigger && triggerObjectToEnable != null)
            triggerObjectToEnable.SetActive(true);

        if (destroyOnPickup)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }

    private void HidePickupObjectImmediately()
    {
        Collider[] colliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = false;
    }

    private bool CanInteract()
    {
        if (focusTarget == null)
            return false;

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

    private Camera FindPlayerCamera()
    {
        RESurvivalHorrorController controller = FindFirstObjectByType<RESurvivalHorrorController>();
        if (controller != null)
        {
            Camera cam = controller.GetComponentInChildren<Camera>();
            if (cam != null)
                return cam;
        }

        return Camera.main;
    }

    private void SetPromptVisible(bool visible)
    {
        if (promptUI != null && promptUI.activeSelf != visible)
            promptUI.SetActive(visible);
    }
}