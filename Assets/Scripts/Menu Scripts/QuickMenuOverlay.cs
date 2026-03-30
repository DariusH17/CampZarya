using UnityEngine;
using UnityEngine.InputSystem;

public class QuickMenuOverlay : MonoBehaviour
{
    [SerializeField] private GameObject menuRoot;
    [SerializeField] private RESurvivalHorrorController playerController;

    private bool isOpen;

    private void Awake()
    {
        if (menuRoot != null)
            menuRoot.SetActive(false);

        if (playerController == null)
            playerController = FindFirstObjectByType<RESurvivalHorrorController>();
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.tabKey.wasPressedThisFrame)
        {
            if (isOpen)
                CloseMenu();
            else
                OpenMenu();

            return;
        }

        if (isOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            CloseMenu();
    }

    public void OpenMenu()
    {
        if (isOpen)
            return;

        isOpen = true;

        if (menuRoot != null)
            menuRoot.SetActive(true);

        if (playerController != null)
            playerController.SetPreventCursorRelock(true);
    }

    public void CloseMenu()
    {
        if (!isOpen)
            return;

        isOpen = false;

        if (menuRoot != null)
            menuRoot.SetActive(false);

        if (playerController != null)
            playerController.SetPreventCursorRelock(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}