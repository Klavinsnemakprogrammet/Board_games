using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChooseCharacterScript : MonoBehaviour
{
    public GameObject[] characters;
    int characterIndex;

    [SerializeField] private GameObject inputField;
    [SerializeField] private TMP_InputField characterNameInput;
    string characterName;
    public int playerCount = 3;
    public SceneChangeScript sceneChangeScript;
    [SerializeField] private Slider playerCountSlider;
    [SerializeField] private TMP_Text playerCountText;
    private bool isStartingGame;


    void Awake()
    {
        characterIndex = 0;
        if (characterNameInput == null && inputField != null)
        {
            characterNameInput = inputField.GetComponentInChildren<TMP_InputField>(true);
        }

        if (characters == null || characters.Length == 0)
        {
            Debug.LogError("No characters have been assigned.", this);
        }
        else
        {
            foreach (GameObject character in characters)
            {
                if (character != null)
                {
                    character.SetActive(false);
                }
            }
            if (characters[characterIndex] != null)
            {
                characters[characterIndex].SetActive(true);
            }
        }

        if (playerCountSlider == null)
        {
            Debug.LogError("The player count slider has not been assigned.", this);
        }
        else
        {
            playerCountSlider.onValueChanged.AddListener(SetPlayerCount);
            SetPlayerCount(playerCountSlider.value);
        }

        if (playerCountText == null)
        {
            Debug.LogError("The player count text has not been assigned.", this);
        }
    }

    void OnDestroy()
    {
        if (playerCountSlider != null)
        {
            playerCountSlider.onValueChanged.RemoveListener(SetPlayerCount);
        }
    }

    void SetPlayerCount(float value)
    {
        playerCount = Mathf.RoundToInt(value);
        if (playerCountText != null)
        {
            playerCountText.text = $"Player Count: {playerCount}";
        }
    }

    public void NextCharacter()
    {
        ChangeCharacter(1);
    }

    public void PreviousCharacter()
    {
        ChangeCharacter(-1);
    }

    void ChangeCharacter(int direction)
    {
        if (characters == null || characters.Length == 0)
        {
            Debug.LogError("No characters have been assigned.", this);
            return;
        }

        if (characters[characterIndex] != null)
        {
            characters[characterIndex].SetActive(false);
        }
        characterIndex = (characterIndex + direction + characters.Length) % characters.Length;
        if (characters[characterIndex] != null)
        {
            characters[characterIndex].SetActive(true);
        }
    }

    public void Play()
    {
        if (isStartingGame)
        {
            return;
        }

        if (characterNameInput == null)
        {
            Debug.LogError("The character name input has not been assigned.", this);
            return;
        }

        characterName = characterNameInput.text.Trim();
        if (characterName.Length > 2)
        {
            if (!TryGetSelectedPrefabIndex(out int selectedPrefabIndex))
            {
                return;
            }

            PlayerPrefs.SetInt("SelectedCharacter", selectedPrefabIndex);
            PlayerPrefs.SetString("PlayerName", characterName);
            PlayerPrefs.SetInt("PlayerCount", playerCount);
            PlayerPrefs.Save();

            if (sceneChangeScript == null)
            {
                Debug.LogError("The scene change script has not been assigned.", this);
                return;
            }

            isStartingGame = true;
            StartCoroutine(sceneChangeScript.Delay("play", selectedPrefabIndex, characterName, playerCount));
        }
        else
        {
            characterNameInput.Select();
            characterNameInput.ActivateInputField();
        }
    }

    private bool TryGetSelectedPrefabIndex(out int prefabIndex)
    {
        prefabIndex = -1;
        if (characters == null || characterIndex < 0 || characterIndex >= characters.Length)
        {
            Debug.LogError("The selected menu character is not assigned.", this);
            return false;
        }

        GameObject selectedCharacter = characters[characterIndex];
        if (selectedCharacter == null)
        {
            Debug.LogError("The selected menu character is not assigned.", this);
            return false;
        }

        switch (selectedCharacter.name)
        {
            case "Golem":
                prefabIndex = 3;
                break;
            case "EvilMan":
                prefabIndex = 0;
                break;
            case "FallenAngel(1)":
                prefabIndex = 1;
                break;
            case "FallenAngle(2)":
                prefabIndex = 2;
                break;
            case "Warrior(1)":
                prefabIndex = 5;
                break;
            case "Warrior(2)":
                prefabIndex = 6;
                break;
            case "Orc":
                prefabIndex = 4;
                break;
            default:
                Debug.LogError(
                    $"No in-game prefab mapping exists for menu character '{selectedCharacter.name}'.",
                    selectedCharacter);
                return false;
        }

        return true;
    }
}
