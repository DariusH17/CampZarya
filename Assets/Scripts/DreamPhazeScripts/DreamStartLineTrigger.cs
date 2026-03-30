using UnityEngine;

public class DreamStartLineTrigger : MonoBehaviour
{
    [SerializeField] private DreamPhaseController dreamController;
    [SerializeField] private CorridorDarknessEnvelope darknessEnvelope;
    [SerializeField] private string playerTag = "Player";

    private bool dreamStarted;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag))
            return;

        // If the dream is already active and the player crosses this line again
        // before finishing the loop, stop only the corridor sound.
        if (dreamController != null && dreamController.IsDreamPhaseActive)
        {
            dreamController.StopDreamLoopAudio();
            return;
        }

        // Keep original one-time dream start logic.
        if (dreamStarted)
            return;

        dreamStarted = true;

        if (dreamController != null)
            dreamController.StartDreamPhase();

        if (darknessEnvelope != null)
            darknessEnvelope.BeginTracking();
    }
}