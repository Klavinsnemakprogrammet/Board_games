using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerScript : MonoBehaviour
{
    private const string PlayerNameTxt = "playernames";
    private const float StepDuration = 0.25f;

    [SerializeField] private GameObject[] playerPrefabs;
    [SerializeField] private GameObject spawnPoint;

    private readonly List<GameObject> players = new List<GameObject>();
    private readonly List<Transform> boardBlocks = new List<Transform>();
    private readonly List<int> playerBlockIndices = new List<int>();
    private DiceRollScript diceRollScript;
    private Canvas characterCanvas;
    private int currentPlayerIndex;
    private int startingBlockIndex;
    private bool hasProcessedCurrentRoll;
    private bool isMoving;

    private void Start()
    {
        diceRollScript = FindFirstObjectByType<DiceRollScript>();
        characterCanvas = FindFirstObjectByType<Canvas>();

        if (playerPrefabs == null || playerPrefabs.Length == 0)
        {
            Debug.LogError("No player prefabs have been assigned.", this);
            enabled = false;
            return;
        }

        FindBoardBlocks();
        if (boardBlocks.Count == 0)
        {
            Debug.LogError("No board blocks named Cube were found.", this);
            enabled = false;
            return;
        }

        startingBlockIndex = FindStartingBlockIndex();
        CreatePlayers();

        if (diceRollScript == null)
        {
            Debug.LogError("DiceRollScript was not found in the scene.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        if (diceRollScript == null)
        {
            return;
        }

        if (!diceRollScript.isLanded)
        {
            hasProcessedCurrentRoll = false;
            return;
        }

        if (hasProcessedCurrentRoll || isMoving)
        {
            return;
        }

        hasProcessedCurrentRoll = true;
        if (!int.TryParse(diceRollScript.diceFaceNumb, out int steps) || steps < 1)
        {
            Debug.LogWarning("The dice landed on an invalid face: " + diceRollScript.diceFaceNumb, this);
            return;
        }

        StartCoroutine(MovePlayer(players[currentPlayerIndex], steps));
    }

    private void FindBoardBlocks()
    {
        Transform[] sceneTransforms = FindObjectsByType<Transform>(FindObjectsSortMode.None);
        foreach (Transform sceneTransform in sceneTransforms)
        {
            string blockName = sceneTransform.name;
            if (blockName != "Cube" && !blockName.StartsWith("Cube ("))
            {
                continue;
            }

            bool duplicatePosition = false;
            foreach (Transform existingBlock in boardBlocks)
            {
                if ((existingBlock.position - sceneTransform.position).sqrMagnitude < 0.01f)
                {
                    duplicatePosition = true;
                    break;
                }
            }

            if (!duplicatePosition)
            {
                boardBlocks.Add(sceneTransform);
            }
        }

        if (boardBlocks.Count < 2)
        {
            return;
        }

        Vector3 center = Vector3.zero;
        foreach (Transform block in boardBlocks)
        {
            center += block.position;
        }
        center /= boardBlocks.Count;

        boardBlocks.Sort((first, second) =>
        {
            float firstAngle = Mathf.Atan2(first.position.z - center.z, first.position.x - center.x);
            float secondAngle = Mathf.Atan2(second.position.z - center.z, second.position.x - center.x);
            return firstAngle.CompareTo(secondAngle);
        });
    }

    private int FindStartingBlockIndex()
    {
        Vector3 startPosition = spawnPoint != null ? spawnPoint.transform.position : boardBlocks[0].position;
        int nearestIndex = 0;
        float nearestDistance = float.MaxValue;

        for (int i = 0; i < boardBlocks.Count; i++)
        {
            float distance = (boardBlocks[i].position - startPosition).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestIndex = i;
            }
        }

        return nearestIndex;
    }

    private void CreatePlayers()
    {
        int selectedCharacter = Mathf.Clamp(
            PlayerPrefs.GetInt("SelectedCharacter", 0),
            0,
            playerPrefabs.Length - 1);
        int playerCount = Mathf.Max(1, PlayerPrefs.GetInt("PlayerCount", 1));
        string[] names = ReadLinesFromFile(PlayerNameTxt);

        for (int i = 0; i < playerCount; i++)
        {
            int prefabIndex = i == 0 ? selectedCharacter : Random.Range(0, playerPrefabs.Length);
            GameObject character = Instantiate(playerPrefabs[prefabIndex]);
            players.Add(character);
            playerBlockIndices.Add(startingBlockIndex);
            PlaceCharacter(character, i);

            NameScript characterName = character.GetComponent<NameScript>();
            if (characterName != null)
            {
                if (i == 0)
                {
                    characterName.SetPlayerName(PlayerPrefs.GetString("PlayerName", "PlayerName"));
                }
                else if (names.Length > 0)
                {
                    characterName.SetPlayerName(names[Random.Range(0, names.Length)]);
                }
            }
        }
    }

    private void PlaceCharacter(GameObject character, int playerIndex)
    {
        RectTransform characterRect = character.GetComponent<RectTransform>();
        if (characterRect != null && characterCanvas != null)
        {
            characterRect.SetParent(characterCanvas.transform, false);
            characterRect.localScale = Vector3.one;
            characterRect.anchoredPosition = GetBlockCanvasPosition(startingBlockIndex, playerIndex);
            return;
        }

        character.transform.position = boardBlocks[startingBlockIndex].position
            + Vector3.up * (0.7f + playerIndex * 0.1f);
    }

    private IEnumerator MovePlayer(GameObject character, int steps)
    {
        isMoving = true;
        diceRollScript.SetRollAllowed(false);

        RectTransform characterRect = character.GetComponent<RectTransform>();
        int playerIndex = players.IndexOf(character);
        for (int step = 0; step < steps; step++)
        {
            playerBlockIndices[playerIndex] = (playerBlockIndices[playerIndex] + 1) % boardBlocks.Count;
            if (characterRect != null && characterCanvas != null)
            {
                Vector2 startPosition = characterRect.anchoredPosition;
                Vector2 targetPosition = GetBlockCanvasPosition(playerBlockIndices[playerIndex], playerIndex);
                float elapsed = 0f;
                while (elapsed < StepDuration)
                {
                    elapsed += Time.deltaTime;
                    characterRect.anchoredPosition = Vector2.Lerp(
                        startPosition,
                        targetPosition,
                        Mathf.Clamp01(elapsed / StepDuration));
                    yield return null;
                }

                characterRect.anchoredPosition = targetPosition;
            }
            else
            {
                Vector3 startPosition = character.transform.position;
                Vector3 targetPosition = boardBlocks[playerBlockIndices[playerIndex]].position
                    + Vector3.up * (0.7f + playerIndex * 0.1f);
                float elapsed = 0f;
                while (elapsed < StepDuration)
                {
                    elapsed += Time.deltaTime;
                    character.transform.position = Vector3.Lerp(
                        startPosition,
                        targetPosition,
                        Mathf.Clamp01(elapsed / StepDuration));
                    yield return null;
                }

                character.transform.position = targetPosition;
            }
        }

        currentPlayerIndex = (currentPlayerIndex + 1) % players.Count;
        isMoving = false;
        diceRollScript.SetRollAllowed(true);
    }

    private Vector2 GetBlockCanvasPosition(int blockIndex, int playerIndex)
    {
        Camera boardCamera = Camera.main;
        if (boardCamera == null)
        {
            Debug.LogError("A MainCamera is required to position characters on board blocks.", this);
            return Vector2.zero;
        }

        Vector3 worldPosition = boardBlocks[blockIndex].position + Vector3.up * 0.7f;
        Vector2 screenPosition = boardCamera.WorldToScreenPoint(worldPosition);
        Camera canvasCamera = characterCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : characterCanvas.worldCamera;

        RectTransform canvasRect = characterCanvas.transform as RectTransform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                screenPosition,
                canvasCamera,
                out Vector2 canvasPosition))
        {
            Debug.LogError("Could not convert a board block position to the character canvas.", this);
            return Vector2.zero;
        }

        const float playerOffset = 16f;
        return canvasPosition + new Vector2(playerIndex % 3 * playerOffset, playerIndex / 3 * playerOffset);
    }

    private string[] ReadLinesFromFile(string resourceName)
    {
        TextAsset textAsset = Resources.Load<TextAsset>(resourceName);
        if (textAsset != null)
        {
            return textAsset.text.Split(new[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
        }

        Debug.LogWarning("Failed to load player names from: " + resourceName, this);
        return new string[0];
    }
}
