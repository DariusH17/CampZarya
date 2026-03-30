using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DreamPhaseController : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private Transform player;

    [Header("Post Jumpscare Spawn")]
    [SerializeField] private GameObject bathroomKeyObject;

    [Header("Return")]
    [SerializeField] private Transform returnRoomSpawn;

    [Header("Bathroom")]
    [SerializeField] private DoorInteractable bathroomDoor;

    [Header("Darkness Overlay")]
    [SerializeField] private Image darknessOverlay;

    [Header("Corridor Darkness")]
    [SerializeField, Range(0f, 1f)] private float corridorMaxDarkness = 0.5f;

    [Header("Return Sequence Timing")]
    [SerializeField] private float fadeToFullBlackDuration = 2f;
    [SerializeField] private float fadeBackInDuration = 1f;
    [SerializeField] private float postTeleportInputLockDuration = 1f;
    [SerializeField] private float bathroomDoorOpenDelay = 1f;

    [Header("Post Jumpscare Voice Line")]
    [SerializeField] private AudioSource voiceLineSource;
    [SerializeField] private AudioClip postJumpscareVoiceLine;
    [SerializeField] private float postJumpscareVoiceDelay = 0.15f;

    [Header("Dream Audio (Optional)")]
    [SerializeField] private AudioSource dreamLoopSource;

    [Header("Post Jumpscare Return")]
    [SerializeField] private float postJumpscareFadeBackInDuration = 2f;
    [SerializeField] private float postJumpscareInputLockDuration = 2.1f;

    public bool IsDreamPhaseActive { get; private set; }
    public Transform Player => player;

    private CharacterController playerCharacterController;
    private RESurvivalHorrorController playerHorrorController;
    private bool isReturning;

    private void Awake()
    {
        CachePlayerComponents();
        SetOverlayAlpha01(0f);

        if (dreamLoopSource != null)
        {
            dreamLoopSource.playOnAwake = false;
            dreamLoopSource.Stop();
        }

        if (bathroomKeyObject != null)
            bathroomKeyObject.SetActive(false);
    }

    public void StartDreamPhase()
    {
        if (IsDreamPhaseActive || isReturning)
            return;

        IsDreamPhaseActive = true;
        SetOverlayAlpha01(0f);

        if (dreamLoopSource != null && !dreamLoopSource.isPlaying)
            dreamLoopSource.Play();
    }

    public void StopDreamLoopAudio()
    {
        if (dreamLoopSource != null && dreamLoopSource.isPlaying)
            dreamLoopSource.Stop();
    }

    public void PlayDreamReturnSequence()
    {
        if (!IsDreamPhaseActive || isReturning)
            return;

        SnapCorridorDarknessToMax();
        StartCoroutine(DreamReturnSequenceRoutine());
    }

    public void SetCorridorDarknessNormalized(float normalizedAlpha)
    {
        float corridorAlpha = Mathf.Clamp01(normalizedAlpha) * corridorMaxDarkness;
        SetOverlayAlpha01(corridorAlpha);
    }

    public void SnapCorridorDarknessToMax()
    {
        SetOverlayAlpha01(corridorMaxDarkness);
    }

    private IEnumerator DreamReturnSequenceRoutine()
    {
        isReturning = true;

        yield return FadeOverlayExact(GetOverlayAlpha01(), 1f, fadeToFullBlackDuration);

        EndDreamPhaseFlagsOnly();

        if (playerHorrorController != null)
            playerHorrorController.LockInputFor(postTeleportInputLockDuration);

        // Teleport and settle while the screen is still black
        TeleportPlayerAndSettleWhileBlack(returnRoomSpawn);

        if (bathroomDoor != null)
            StartCoroutine(OpenBathroomDoorAfterDelay());

        yield return FadeOverlayExact(1f, 0f, fadeBackInDuration);

        isReturning = false;
    }

    private IEnumerator FadeOverlayExact(float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            SetOverlayAlpha01(to);
            yield break;
        }

        float startTime = Time.unscaledTime;
        float endTime = startTime + duration;

        while (Time.unscaledTime < endTime)
        {
            float t = Mathf.InverseLerp(startTime, endTime, Time.unscaledTime);
            float curved = Mathf.SmoothStep(0f, 1f, t);
            SetOverlayAlpha01(Mathf.Lerp(from, to, curved));
            yield return null;
        }

        SetOverlayAlpha01(to);
    }

    private IEnumerator OpenBathroomDoorAfterDelay()
    {
        if (bathroomDoorOpenDelay > 0f)
            yield return new WaitForSecondsRealtime(bathroomDoorOpenDelay);

        bathroomDoor.UnlockAndOpen();
    }

    private void EndDreamPhaseFlagsOnly()
    {
        if (!IsDreamPhaseActive)
            return;

        IsDreamPhaseActive = false;

        if (dreamLoopSource != null && dreamLoopSource.isPlaying)
            dreamLoopSource.Stop();
    }

    private void TeleportPlayerAndSettleWhileBlack(Transform target)
    {
        if (player == null || target == null)
            return;

        CachePlayerComponents();

        bool hadControllerEnabled = playerCharacterController != null && playerCharacterController.enabled;

        if (hadControllerEnabled)
            playerCharacterController.enabled = false;

        Physics.SyncTransforms();

        player.position = target.position;

        if (playerHorrorController != null)
            playerHorrorController.ForceLookRotation(target.rotation, 0f);
        else
            player.rotation = Quaternion.Euler(0f, target.eulerAngles.y, 0f);

        Physics.SyncTransforms();

        // Re-enable NOW, while still black, so any tiny correction is hidden
        if (hadControllerEnabled)
        {
            playerCharacterController.enabled = true;
            playerCharacterController.Move(Vector3.zero);
        }

        if (playerHorrorController != null)
            playerHorrorController.ClearMovementForNextFrames(3);
    }

    private void SetOverlayAlpha01(float alpha)
    {
        if (darknessOverlay == null)
            return;

        Color c = darknessOverlay.color;
        c.a = Mathf.Clamp01(alpha);
        darknessOverlay.color = c;
    }

    private float GetOverlayAlpha01()
    {
        if (darknessOverlay == null)
            return 0f;

        return darknessOverlay.color.a;
    }

    private void CachePlayerComponents()
    {
        if (player == null)
            return;

        if (playerCharacterController == null)
            playerCharacterController = player.GetComponent<CharacterController>();

        if (playerHorrorController == null)
            playerHorrorController = player.GetComponent<RESurvivalHorrorController>();
    }

    public void PlayPostJumpscareReturnSequence()
    {
        if (isReturning)
            return;

        StartCoroutine(PostJumpscareReturnRoutine());
    }

    private IEnumerator PostJumpscareReturnRoutine()
    {
        isReturning = true;

        // Instant black
        SetOverlayAlpha01(1f);

        EndDreamPhaseFlagsOnly();

        if (playerHorrorController != null)
            playerHorrorController.LockInputFor(postJumpscareInputLockDuration);

        // Teleport while fully black
        TeleportPlayerAndSettleWhileBlack(returnRoomSpawn);

        yield return new WaitForSecondsRealtime(1f);

        // Fade back to normal over 2 seconds
        yield return FadeOverlayExact(1f, 0f, postJumpscareFadeBackInDuration);

        if (bathroomDoor != null)
            bathroomDoor.UnlockDoor();

        if (postJumpscareVoiceDelay > 0f)
            yield return new WaitForSecondsRealtime(postJumpscareVoiceDelay);

        if (voiceLineSource != null && postJumpscareVoiceLine != null)
            voiceLineSource.PlayOneShot(postJumpscareVoiceLine);

        isReturning = false;
    }
}