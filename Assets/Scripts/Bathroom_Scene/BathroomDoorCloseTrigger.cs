using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BathroomDoorCloseTrigger : MonoBehaviour
{
    [SerializeField] private DoorInteractable bathroomDoor;
    [SerializeField] private bool oneShot = true;

    private bool used;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (oneShot && used)
            return;

        if (other.GetComponentInParent<RESurvivalHorrorController>() == null)
            return;

        used = true;

        if (bathroomDoor != null)
            bathroomDoor.CloseAndLockFast();
    }
}