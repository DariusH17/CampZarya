using System.Collections;
using UnityEngine;

public class DoorInteractable : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] protected AudioSource audioSource;
    [SerializeField] protected AudioClip openSound;
    [SerializeField] protected AudioClip lockedSound;
    [SerializeField] protected AudioClip slamCloseSound;

    [Header("Open Settings")]
    [SerializeField] protected float openAngle = -75f;
    [SerializeField] protected float openDuration = 4f;
    [SerializeField] protected float openLocalZ = -0.045f;

    [Header("Close Settings")]
    [SerializeField] protected float fastCloseDuration = 0.35f;

    [Header("Lock")]
    [SerializeField] protected bool startsLocked = false;

    protected Quaternion closedRotation;
    protected Quaternion openRotation;

    protected Vector3 closedLocalPosition;
    protected Vector3 openLocalPosition;

    protected bool isOpen;
    protected bool isAnimating;
    protected bool isLocked;

    protected Coroutine activeRoutine;

    public bool IsLocked => isLocked;
    public bool IsOpen => isOpen;
    public bool IsAnimating => isAnimating;

    protected virtual void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        RebuildDoorPoseData();
        isLocked = startsLocked;
    }

    protected void RebuildDoorPoseData()
    {
        closedRotation = transform.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);

        closedLocalPosition = transform.localPosition;
        openLocalPosition = new Vector3(
            closedLocalPosition.x,
            closedLocalPosition.y,
            openLocalZ
        );
    }

    public virtual void Interact()
    {
        if (isOpen || isAnimating)
            return;

        if (isLocked)
        {
            PlayLockedSound();
            return;
        }

        StartOpenRoutine();
    }

    public virtual void LockDoor()
    {
        isLocked = true;
    }

    public virtual void UnlockDoor()
    {
        isLocked = false;
    }

    public virtual void UnlockAndOpen()
    {
        if (isOpen || isAnimating)
            return;

        isLocked = false;
        StartOpenRoutine();
    }

    public virtual void CloseAndLockFast()
    {
        CloseAndLock(fastCloseDuration);
    }

    public virtual void CloseAndLock(float duration)
    {
        BeginRoutine(CloseDoorRoutine(duration));
    }

    protected void BeginRoutine(IEnumerator routine)
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        activeRoutine = StartCoroutine(routine);
    }

    protected void StartOpenRoutine()
    {
        BeginRoutine(OpenDoorRoutine());
    }

    protected void PlayLockedSound()
    {
        if (audioSource != null && lockedSound != null)
            audioSource.PlayOneShot(lockedSound);
    }

    protected void PlayOpenSound()
    {
        if (audioSource != null && openSound != null)
            audioSource.PlayOneShot(openSound);
    }

    protected void PlaySlamCloseSound()
    {
        if (audioSource != null && slamCloseSound != null)
            audioSource.PlayOneShot(slamCloseSound);
    }

    protected virtual IEnumerator OpenDoorRoutine()
    {
        isAnimating = true;
        isLocked = false;

        PlayOpenSound();

        Quaternion startRotation = transform.localRotation;
        Vector3 startPosition = transform.localPosition;

        float elapsed = 0f;

        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / openDuration);

            transform.localRotation = Quaternion.Slerp(startRotation, openRotation, t);
            transform.localPosition = Vector3.Lerp(startPosition, openLocalPosition, t);

            yield return null;
        }

        transform.localRotation = openRotation;
        transform.localPosition = openLocalPosition;

        isAnimating = false;
        isOpen = true;
        activeRoutine = null;
    }

    protected virtual IEnumerator CloseDoorRoutine(float duration)
    {
        isAnimating = true;
        isLocked = true;

        PlaySlamCloseSound();

        if (duration <= 0f)
        {
            transform.localRotation = closedRotation;
            transform.localPosition = closedLocalPosition;

            isAnimating = false;
            isOpen = false;
            activeRoutine = null;
            yield break;
        }

        Quaternion startRotation = transform.localRotation;
        Vector3 startPosition = transform.localPosition;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            transform.localRotation = Quaternion.Slerp(startRotation, closedRotation, t);
            transform.localPosition = Vector3.Lerp(startPosition, closedLocalPosition, t);

            yield return null;
        }

        transform.localRotation = closedRotation;
        transform.localPosition = closedLocalPosition;

        isAnimating = false;
        isOpen = false;
        activeRoutine = null;
    }
}