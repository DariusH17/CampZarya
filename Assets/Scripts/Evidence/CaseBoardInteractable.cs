using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class CaseBoardInteractable : MonoBehaviour
{
    [System.Serializable]
    private class CaseBoardEntry
    {
        public string evidenceId;
        public GameObject boardVisual;
        public float waitTime = 0.8f;
        public AudioClip placeSound;
    }

    [Header("References")]
    [SerializeField] private RESurvivalHorrorController playerController;
    [SerializeField] private Transform boardViewPoint;
    [SerializeField] private Transform focusTarget;
    [SerializeField] private GameObject promptUI;
    [SerializeField] private GameObject boardCanvasRoot;
    [SerializeField] private AudioSource audioSource;

    [Header("First Interaction")]
    [SerializeField] private AudioClip firstvoiceline;

    [Header("Board Reveal Order")]
    [SerializeField] private CaseBoardEntry[] boardEntries;

    [Header("Conclusion Reveal")]
    [SerializeField] private CaseBoardEntry conclusionEntry;

    [Header("Ending")]
    [SerializeField] private string creditSceneName = "CREDIT";
    [SerializeField] private float delayBeforeCredits = 10f;

    [Header("Detection")]
    [SerializeField] private float maxDistance = 3f;
    [SerializeField] private float activationAngle = 15f;
    [SerializeField] private bool requireLineOfSight = true;
    [SerializeField] private LayerMask lineOfSightMask = ~0;

    [Header("Keys")]
    [SerializeField] private Key enterKey = Key.E;
    [SerializeField] private Key exitKey = Key.F;

    private Camera playerCamera;
    private Transform playerRoot;

    private bool wasInBoardState;
    private Coroutine revealRoutine;
    private bool isRevealing;

    private bool[] revealedEntries;
    private bool conclusionRevealed;

    private bool firstInteractionConsumed;
    private bool creditsQueued;

    private void Awake()
    {
        if (focusTarget == null)
            focusTarget = transform;

        if (playerController == null)
            playerController = FindFirstObjectByType<RESurvivalHorrorController>();

        if (playerController != null)
        {
            playerRoot = playerController.transform;
            playerCamera = playerRoot.GetComponentInChildren<Camera>();
        }

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (boardEntries != null)
        {
            revealedEntries = new bool[boardEntries.Length];

            for (int i = 0; i < boardEntries.Length; i++)
            {
                CaseBoardEntry entry = boardEntries[i];

                if (entry != null && entry.boardVisual != null)
                    entry.boardVisual.SetActive(false);
            }
        }
        else
        {
            revealedEntries = new bool[0];
        }

        if (conclusionEntry != null && conclusionEntry.boardVisual != null)
            conclusionEntry.boardVisual.SetActive(false);

        conclusionRevealed = false;
        firstInteractionConsumed = false;
        creditsQueued = false;

        SetPromptVisible(false);
        SetBoardCanvasVisible(false);
    }

    private void OnDisable()
    {
        StopRevealRoutine();
        SetPromptVisible(false);
        SetBoardCanvasVisible(false);
        wasInBoardState = false;
    }

    private void Update()
    {
        if (!HasValidReferences() || Keyboard.current == null)
        {
            StopRevealRoutine();
            SetPromptVisible(false);
            SetBoardCanvasVisible(false);
            wasInBoardState = false;
            return;
        }

        if (playerController.IsInCaseBoardState)
        {
            SetPromptVisible(false);
            SetBoardCanvasVisible(true);

            if (!wasInBoardState)
            {
                wasInBoardState = true;
                StartRevealRoutine();
            }

            if (!creditsQueued && Keyboard.current[exitKey].wasPressedThisFrame)
            {
                StopRevealRoutine();
                playerController.ExitCaseBoardState();
                SetBoardCanvasVisible(false);
                wasInBoardState = false;
            }

            return;
        }

        if (wasInBoardState)
        {
            StopRevealRoutine();
            SetBoardCanvasVisible(false);
            wasInBoardState = false;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            SetPromptVisible(false);
            return;
        }

        bool canUseBoard = IsPlayerLookingAtBoard();
        SetPromptVisible(canUseBoard);

        if (canUseBoard && Keyboard.current[enterKey].wasPressedThisFrame)
        {
            if (!firstInteractionConsumed)
            {
                firstInteractionConsumed = true;

                if (audioSource != null && firstvoiceline != null)
                    audioSource.PlayOneShot(firstvoiceline);

                return;
            }

            playerController.EnterCaseBoardState(boardViewPoint);
            SetPromptVisible(false);
            SetBoardCanvasVisible(true);
            wasInBoardState = true;
            StartRevealRoutine();
        }
    }

    private void StartRevealRoutine()
    {
        if (revealRoutine != null || isRevealing)
            return;

        revealRoutine = StartCoroutine(RevealHeldEvidenceRoutine());
    }

    private void StopRevealRoutine()
    {
        if (revealRoutine != null)
        {
            StopCoroutine(revealRoutine);
            revealRoutine = null;
        }

        isRevealing = false;
    }

    private IEnumerator RevealHeldEvidenceRoutine()
    {
        isRevealing = true;

        if (SimpleInventory.Instance == null)
        {
            Debug.LogError("No SimpleInventory found in scene.");
            isRevealing = false;
            revealRoutine = null;
            yield break;
        }

        if (boardEntries != null)
        {
            for (int i = 0; i < boardEntries.Length; i++)
            {
                CaseBoardEntry entry = boardEntries[i];

                if (entry == null || string.IsNullOrWhiteSpace(entry.evidenceId))
                    continue;

                if (i < revealedEntries.Length && revealedEntries[i])
                    continue;

                if (!SimpleInventory.Instance.HasKey(entry.evidenceId))
                    continue;

                RevealEntry(entry);

                SimpleInventory.Instance.RemoveKey(entry.evidenceId);

                if (i < revealedEntries.Length)
                    revealedEntries[i] = true;

                if (entry.waitTime > 0f)
                    yield return new WaitForSecondsRealtime(entry.waitTime);
            }
        }

        if (!conclusionRevealed && AreAllEvidenceEntriesRevealed())
        {
            RevealEntry(conclusionEntry);
            conclusionRevealed = true;

            if (conclusionEntry != null && conclusionEntry.waitTime > 0f)
                yield return new WaitForSecondsRealtime(conclusionEntry.waitTime);

            if (!creditsQueued)
            {
                creditsQueued = true;

                if (delayBeforeCredits > 0f)
                    yield return new WaitForSecondsRealtime(delayBeforeCredits);

                SceneManager.LoadScene(creditSceneName);
                yield break;
            }
        }

        isRevealing = false;
        revealRoutine = null;
    }

    private void RevealEntry(CaseBoardEntry entry)
    {
        if (entry == null)
            return;

        if (entry.boardVisual != null)
            entry.boardVisual.SetActive(true);

        if (audioSource != null && entry.placeSound != null)
            audioSource.PlayOneShot(entry.placeSound);
    }

    private bool AreAllEvidenceEntriesRevealed()
    {
        if (boardEntries == null || boardEntries.Length == 0)
            return false;

        bool foundAnyValidEntry = false;

        for (int i = 0; i < boardEntries.Length; i++)
        {
            CaseBoardEntry entry = boardEntries[i];

            if (entry == null || string.IsNullOrWhiteSpace(entry.evidenceId))
                continue;

            foundAnyValidEntry = true;

            if (i >= revealedEntries.Length || !revealedEntries[i])
                return false;
        }

        return foundAnyValidEntry;
    }

    private bool HasValidReferences()
    {
        if (playerController == null)
            return false;

        if (playerRoot == null)
            playerRoot = playerController.transform;

        if (playerCamera == null && playerRoot != null)
            playerCamera = playerRoot.GetComponentInChildren<Camera>();

        return playerRoot != null &&
               playerCamera != null &&
               focusTarget != null &&
               boardViewPoint != null;
    }

    private bool IsPlayerLookingAtBoard()
    {
        Vector3 camPos = playerCamera.transform.position;
        Vector3 toTarget = focusTarget.position - camPos;

        float distance = toTarget.magnitude;
        if (distance > maxDistance || distance <= 0.001f)
            return false;

        float angle = Vector3.Angle(playerCamera.transform.forward, toTarget.normalized);
        if (angle > activationAngle)
            return false;

        if (!requireLineOfSight)
            return true;

        if (Physics.Raycast(
                camPos,
                toTarget.normalized,
                out RaycastHit hit,
                distance + 0.05f,
                lineOfSightMask,
                QueryTriggerInteraction.Ignore))
        {
            return hit.collider.transform == transform || hit.collider.transform.IsChildOf(transform);
        }

        return false;
    }

    private void SetPromptVisible(bool visible)
    {
        if (promptUI != null && promptUI.activeSelf != visible)
            promptUI.SetActive(visible);
    }

    private void SetBoardCanvasVisible(bool visible)
    {
        if (boardCanvasRoot != null && boardCanvasRoot.activeSelf != visible)
            boardCanvasRoot.SetActive(visible);
    }
}