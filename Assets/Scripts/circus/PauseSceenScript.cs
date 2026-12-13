using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseSceenScript : MonoBehaviour
{
    [SerializeField] private GameObject pauseMenu;

    private bool isPaused;
    private float previousTimeScale = 1f;

    private void Start()
    {
        if (pauseMenu == null)
        {
            Debug.LogError("Pause menu is not assigned.", this);
            enabled = false;
            return;
        }

        Canvas menuCanvas = pauseMenu.GetComponentInParent<Canvas>();
        if (menuCanvas != null)
        {
            menuCanvas.overrideSorting = true;
            menuCanvas.sortingOrder = 100;
        }

        pauseMenu.SetActive(false);
    }

    private void Update()
    {
        // Only respond while this game's scene is the one in front (not while Settings or
        // Leaderboard is open on top of it).
        if (SceneManager.GetActiveScene() != gameObject.scene)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TogglePause();
        }
    }

    private void TogglePause()
    {
        isPaused = !isPaused;
        if (isPaused)
        {
            pauseMenu.transform.SetAsLastSibling();
        }

        pauseMenu.SetActive(isPaused);

        if (isPaused)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = previousTimeScale;
        }
    }

    public void ResumeGame()
    {
        if (isPaused)
        {
            TogglePause();
        }
    }

    private void OnDisable()
    {
        if (isPaused)
        {
            Time.timeScale = previousTimeScale;
            isPaused = false;
        }
    }
}
