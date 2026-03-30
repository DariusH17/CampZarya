using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class CreditSceneController : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string mainMenuSceneName = "Main Menu";
    [SerializeField] private float inputEnableDelay = 5f;

    [Header("Music")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip musicClip;

    private bool canAcceptInput;
    private bool isLoadingScene;

    private void Awake()
    {
        if (musicSource == null)
            musicSource = GetComponent<AudioSource>();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Start()
    {
        if (musicSource != null)
        {
            if (musicClip != null)
                musicSource.clip = musicClip;

            musicSource.loop = true;

            if (musicSource.clip != null && !musicSource.isPlaying)
                musicSource.Play();
        }

        StartCoroutine(EnableInputAfterDelay());
    }

    private IEnumerator EnableInputAfterDelay()
    {
        canAcceptInput = false;

        yield return new WaitForSecondsRealtime(inputEnableDelay);

        while (IsAnyInputCurrentlyHeld())
            yield return null;

        canAcceptInput = true;
    }

    private void Update()
    {
        if (isLoadingScene || !canAcceptInput)
            return;

        if (WasAnyInputPressedThisFrame())
            ReturnToMainMenu();
    }

    private bool WasAnyInputPressedThisFrame()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            return true;

        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame ||
                Mouse.current.rightButton.wasPressedThisFrame ||
                Mouse.current.middleButton.wasPressedThisFrame ||
                Mouse.current.forwardButton.wasPressedThisFrame ||
                Mouse.current.backButton.wasPressedThisFrame)
            {
                return true;
            }
        }

        if (Gamepad.current != null)
        {
            if (Gamepad.current.buttonSouth.wasPressedThisFrame ||
                Gamepad.current.buttonNorth.wasPressedThisFrame ||
                Gamepad.current.buttonEast.wasPressedThisFrame ||
                Gamepad.current.buttonWest.wasPressedThisFrame ||
                Gamepad.current.startButton.wasPressedThisFrame ||
                Gamepad.current.selectButton.wasPressedThisFrame ||
                Gamepad.current.leftShoulder.wasPressedThisFrame ||
                Gamepad.current.rightShoulder.wasPressedThisFrame ||
                Gamepad.current.leftTrigger.wasPressedThisFrame ||
                Gamepad.current.rightTrigger.wasPressedThisFrame ||
                Gamepad.current.dpad.up.wasPressedThisFrame ||
                Gamepad.current.dpad.down.wasPressedThisFrame ||
                Gamepad.current.dpad.left.wasPressedThisFrame ||
                Gamepad.current.dpad.right.wasPressedThisFrame)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsAnyInputCurrentlyHeld()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.isPressed)
            return true;

        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.isPressed ||
                Mouse.current.rightButton.isPressed ||
                Mouse.current.middleButton.isPressed ||
                Mouse.current.forwardButton.isPressed ||
                Mouse.current.backButton.isPressed)
            {
                return true;
            }
        }

        if (Gamepad.current != null)
        {
            if (Gamepad.current.buttonSouth.isPressed ||
                Gamepad.current.buttonNorth.isPressed ||
                Gamepad.current.buttonEast.isPressed ||
                Gamepad.current.buttonWest.isPressed ||
                Gamepad.current.startButton.isPressed ||
                Gamepad.current.selectButton.isPressed ||
                Gamepad.current.leftShoulder.isPressed ||
                Gamepad.current.rightShoulder.isPressed ||
                Gamepad.current.leftTrigger.isPressed ||
                Gamepad.current.rightTrigger.isPressed ||
                Gamepad.current.dpad.up.isPressed ||
                Gamepad.current.dpad.down.isPressed ||
                Gamepad.current.dpad.left.isPressed ||
                Gamepad.current.dpad.right.isPressed)
            {
                return true;
            }
        }

        return false;
    }

    private void ReturnToMainMenu()
    {
        isLoadingScene = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SceneManager.LoadScene(mainMenuSceneName);
    }
}