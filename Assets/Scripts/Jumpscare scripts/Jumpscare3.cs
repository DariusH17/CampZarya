using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Jumpscare3 : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject womanObject;
    [SerializeField] private Transform teleportPoint;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip jumpscareSound;

    [Header("Timing")]
    [SerializeField] private float visibleDuration = 0.5f;

    [Header("Options")]
    [SerializeField] private bool oneShot = true;

    private bool used;
    private Coroutine activeRoutine;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
    }

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (oneShot && used)
            return;

        if (other.GetComponentInParent<RESurvivalHorrorController>() == null)
            return;

        if (womanObject == null || teleportPoint == null)
            return;

        used = true;

        if (activeRoutine != null)
            StopCoroutine(activeRoutine);

        activeRoutine = StartCoroutine(JumpscareRoutine());
    }

    private IEnumerator JumpscareRoutine()
    {
        Transform womanTransform = womanObject.transform;

        womanTransform.position = teleportPoint.position;
        womanTransform.rotation = teleportPoint.rotation;
        womanObject.SetActive(true);

        if (audioSource != null && jumpscareSound != null)
            audioSource.PlayOneShot(jumpscareSound);

        if (visibleDuration > 0f)
            yield return new WaitForSeconds(visibleDuration);

        womanObject.SetActive(false);
        activeRoutine = null;
    }
}