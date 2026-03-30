using UnityEngine;
using UnityEngine.InputSystem;

public class BathroomScareDebugController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MirrorLookPullTrigger mirrorSequence;
    [SerializeField] private RESurvivalHorrorController playerController;
    [SerializeField] private DoorInteractable bathroomDoor;

    [Header("Setup")]
    [SerializeField] private bool autoBindPlayerOnStart = true;
    [SerializeField] private bool logActions = true;

    [Header("Keys")]
    [SerializeField] private Key bindPlayerKey = Key.F1;
    [SerializeField] private Key armMirrorSequenceKey = Key.F2;
    [SerializeField] private Key triggerFirstRevealKey = Key.F3;
    [SerializeField] private Key triggerSecondJumpscareKey = Key.F4;
    [SerializeField] private Key resetSequenceKey = Key.F5;
    [SerializeField] private Key slamDoorKey = Key.F6;

    private void Start()
    {
        if (autoBindPlayerOnStart)
            BindPlayer();
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (WasPressed(bindPlayerKey))
            BindPlayer();

        if (WasPressed(armMirrorSequenceKey))
        {
            if (mirrorSequence != null)
            {
                mirrorSequence.Arm();
                Log($"Armed mirror sequence ({armMirrorSequenceKey}).");
            }
        }

        if (WasPressed(triggerFirstRevealKey))
        {
            if (mirrorSequence != null)
            {
                mirrorSequence.TriggerFirstRevealNow();
                Log($"Triggered first reveal ({triggerFirstRevealKey}).");
            }
        }

        if (WasPressed(triggerSecondJumpscareKey))
        {
            if (mirrorSequence != null)
            {
                mirrorSequence.TriggerSecondJumpscareNow();
                Log($"Triggered second jumpscare ({triggerSecondJumpscareKey}).");
            }
        }

        if (WasPressed(resetSequenceKey))
        {
            if (mirrorSequence != null)
            {
                mirrorSequence.ResetSequenceState();
                Log($"Reset scare sequence ({resetSequenceKey}).");
            }
        }

        if (WasPressed(slamDoorKey))
        {
            if (bathroomDoor != null)
            {
                bathroomDoor.CloseAndLockFast();
                Log($"Slammed bathroom door ({slamDoorKey}).");
            }
        }
    }

    private void BindPlayer()
    {
        if (mirrorSequence == null || playerController == null)
        {
            Log("Bind failed: mirrorSequence or playerController missing.");
            return;
        }

        mirrorSequence.BindPlayer(playerController);
        Log("Bound player to mirror sequence.");
    }

    private bool WasPressed(Key key)
    {
        return Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
    }

    private void Log(string message)
    {
        if (logActions)
            Debug.Log($"[BathroomScareDebugController] {message}");
    }
}