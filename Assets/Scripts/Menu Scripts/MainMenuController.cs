using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Menu Music")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip menuLoop;

    private void Awake()
    {
        if (musicSource == null)
            musicSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        if (musicSource == null || menuLoop == null)
            return;

        musicSource.clip = menuLoop;
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.Play();
    }

    public void NewGame()
    {
        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
        SceneManager.LoadScene("SampleScene");
    }
}