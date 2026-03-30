using System.Collections;
using UnityEngine;

public class Dorm1DoorInteractable : DoorInteractable
{
    [Header("Dorm 1 Settings")]
    [SerializeField] private string requiredKeyId = "Dorm1Key";
    [SerializeField] private AudioClip unlockSound;
    [SerializeField] private float unlockDelay = 2f;
    [SerializeField] private float dormOpenAngle = 75f;

    [Header("First Missing Key Try")]
    [SerializeField] private AudioClip firstMissingKeyBonusSound;

    private bool hasPlayedFirstMissingKeyBonusSound;

    protected override void Awake()
    {
        openAngle = dormOpenAngle;
        base.Awake();
    }

    public override void Interact()
    {
        if (isOpen || isAnimating)
            return;

        if (!isLocked)
        {
            StartOpenRoutine();
            return;
        }

        if (SimpleInventory.Instance == null || !SimpleInventory.Instance.HasKey(requiredKeyId))
        {
            PlayLockedSound();

            if (!hasPlayedFirstMissingKeyBonusSound)
            {
                hasPlayedFirstMissingKeyBonusSound = true;

                if (audioSource != null && firstMissingKeyBonusSound != null)
                    audioSource.PlayOneShot(firstMissingKeyBonusSound);
            }

            return;
        }

        BeginRoutine(UnlockThenOpenRoutine());
    }

    private IEnumerator UnlockThenOpenRoutine()
    {
        isAnimating = true;

        if (audioSource != null && unlockSound != null)
            audioSource.PlayOneShot(unlockSound);

        if (unlockDelay > 0f)
            yield return new WaitForSeconds(unlockDelay);

        isLocked = false;
        isAnimating = false;
        activeRoutine = null;

        StartOpenRoutine();
    }
}