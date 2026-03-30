using UnityEngine;
using UnityEngine.InputSystem;

public class DoorInteractor : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private LayerMask interactMask = ~0;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();

        if (playerCamera == null)
            playerCamera = Camera.main;
    }

    private void Update()
    {
        if (playerCamera == null || Keyboard.current == null)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (!Keyboard.current.eKey.wasPressedThisFrame)
            return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (!Physics.Raycast(ray, out RaycastHit hit, interactDistance, interactMask, QueryTriggerInteraction.Ignore))
            return;

        KeyPickup keyPickup = hit.collider.GetComponentInParent<KeyPickup>();
        if (keyPickup != null)
        {
            keyPickup.TryPickup();
            return;
        }

        DoorInteractable door = hit.collider.GetComponentInParent<DoorInteractable>();
        if (door != null)
        {
            door.Interact();
        }
    }
}