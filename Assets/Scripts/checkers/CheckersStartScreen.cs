using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The start game screen: both players type their names, then Play hides the screen and starts the game.
public class CheckersStartScreen : MonoBehaviour
{
    [SerializeField] private TMP_InputField fallenAngelNameInput;
    [SerializeField] private TMP_InputField warriorNameInput;
    [SerializeField] private Button playButton;

    // Remembered so "Play again" starts with the same names filled in.
    private static string lastFallenAngelName = "";
    private static string lastWarriorName = "";

    private void Awake()
    {
        if (fallenAngelNameInput != null && string.IsNullOrEmpty(fallenAngelNameInput.text))
        {
            fallenAngelNameInput.text = lastFallenAngelName;
        }

        if (warriorNameInput != null && string.IsNullOrEmpty(warriorNameInput.text))
        {
            warriorNameInput.text = lastWarriorName;
        }

        if (playButton != null)
        {
            playButton.onClick.AddListener(StartGame);
        }
        else
        {
            Debug.LogError("CheckersStartScreen has no Play button assigned.", this);
        }
    }

    private void StartGame()
    {
        lastFallenAngelName = ReadName(fallenAngelNameInput);
        lastWarriorName = ReadName(warriorNameInput);

        CheckersGame game = FindFirstObjectByType<CheckersGame>();
        if (game != null)
        {
            game.SetPlayerNames(
                string.IsNullOrEmpty(lastFallenAngelName) ? "Player 1" : lastFallenAngelName,
                string.IsNullOrEmpty(lastWarriorName) ? "Player 2" : lastWarriorName);
        }

        gameObject.SetActive(false);

        CheckersTurnManager turns = FindFirstObjectByType<CheckersTurnManager>();
        if (turns != null)
        {
            turns.StartGame();
        }
    }

    private static string ReadName(TMP_InputField input)
    {
        return input != null ? input.text.Trim() : "";
    }
}
