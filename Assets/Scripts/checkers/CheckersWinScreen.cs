using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The "Player X wins!" window. Hidden during the game; CheckersGame shows it with the winner's
// name and character when the game ends.
public class CheckersWinScreen : MonoBehaviour
{
    private const string MainMenuScene = "MainMenu";

    [SerializeField] private TMP_Text winnerText;
    [SerializeField] private Image winnerCharacter;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button homeButton;

    [Header("Characters")]
    [SerializeField] private Sprite warriorSprite;
    [SerializeField] private RuntimeAnimatorController warriorAnimation;
    [SerializeField] private Sprite fallenAngelSprite;
    [SerializeField] private RuntimeAnimatorController fallenAngelAnimation;

    private bool buttonsHooked;

    public void Hide()
    {
        HookButtons();
        gameObject.SetActive(false);
    }

    public void Show(string winnerName, CheckersTeam winnerTeam)
    {
        HookButtons();
        gameObject.SetActive(true);

        if (winnerText != null)
        {
            winnerText.text = $"{winnerName} wins!";
        }

        if (winnerCharacter != null)
        {
            bool isWarrior = winnerTeam == CheckersTeam.Warrior;
            Sprite sprite = isWarrior ? warriorSprite : fallenAngelSprite;
            if (sprite != null)
            {
                winnerCharacter.sprite = sprite;
            }

            // Play the winner's idle animation on the picture.
            RuntimeAnimatorController animation = isWarrior ? warriorAnimation : fallenAngelAnimation;
            if (animation != null)
            {
                Animator animator = winnerCharacter.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = winnerCharacter.gameObject.AddComponent<Animator>();
                }

                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.runtimeAnimatorController = animation;
                animator.Rebind();
            }
        }
    }

    private void HookButtons()
    {
        if (buttonsHooked)
        {
            return;
        }

        buttonsHooked = true;
        if (restartButton != null)
        {
            restartButton.onClick.AddListener(Restart);
        }

        if (homeButton != null)
        {
            homeButton.onClick.AddListener(GoHome);
        }
    }

    private void Restart()
    {
        StartCoroutine(LoadAfterFade(SceneManager.GetActiveScene().name));
    }

    private void GoHome()
    {
        StartCoroutine(LoadAfterFade(MainMenuScene));
    }

    // Fades the screen out (like the other menus) before changing scene.
    private System.Collections.IEnumerator LoadAfterFade(string sceneName)
    {
        Time.timeScale = 1f;
        FadeScript fade = FindFirstObjectByType<FadeScript>();
        if (fade != null)
        {
            yield return fade.FadeOut(0.3f);
        }

        SceneManager.LoadScene(sceneName);
    }
}
