using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Jumpscare2 : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject ghostWoman;
    [SerializeField] private Transform teleportPoint;
    [SerializeField] private Transform moveTarget;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip scareSound;

    [Header("Movement")]
    [SerializeField] private float travelTime = 2f;
    [SerializeField] private bool faceMovementDirection = true;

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

        if (ghostWoman == null || teleportPoint == null || moveTarget == null)
            return;

        used = true;

        if (activeRoutine != null)
            StopCoroutine(activeRoutine);

        activeRoutine = StartCoroutine(JumpscareRoutine());
    }

    private IEnumerator JumpscareRoutine()
    {
        ghostWoman.SetActive(true);

        Transform ghostTransform = ghostWoman.transform;
        ghostTransform.position = teleportPoint.position;
        ghostTransform.rotation = teleportPoint.rotation;

        if (audioSource != null && scareSound != null)
            audioSource.PlayOneShot(scareSound);

        Vector3 startPos = teleportPoint.position;
        Vector3 endPos = moveTarget.position;

        if (travelTime <= 0f)
        {
            ghostTransform.position = endPos;
            ghostWoman.SetActive(false);
            activeRoutine = null;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < travelTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / travelTime);

            Vector3 newPosition = Vector3.Lerp(startPos, endPos, t);

            if (faceMovementDirection)
            {
                Vector3 moveDir = newPosition - ghostTransform.position;
                moveDir.y = 0f;

                if (moveDir.sqrMagnitude > 0.0001f)
                    ghostTransform.rotation = Quaternion.LookRotation(moveDir.normalized, Vector3.up);
            }

            ghostTransform.position = newPosition;
            yield return null;
        }

        ghostTransform.position = endPos;
        ghostWoman.SetActive(false);

        activeRoutine = null;
    }
}