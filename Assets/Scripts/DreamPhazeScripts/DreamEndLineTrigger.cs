using UnityEngine;

public class DreamEndLineTrigger : MonoBehaviour
{
    [SerializeField] private DreamPhaseController dreamController;
    [SerializeField] private CorridorDarknessEnvelope darknessEnvelope;
    [SerializeField] private string playerTag = "Player";

    private bool used;

    private void OnTriggerEnter(Collider other)
    {
        if (used)
            return;

        if (!other.CompareTag(playerTag))
            return;

        used = true;

        if (darknessEnvelope != null)
            darknessEnvelope.StopTracking();

        if (dreamController != null)
            dreamController.PlayDreamReturnSequence();
    }
}