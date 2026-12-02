using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerScript : MonoBehaviour
{
    private const string PlayerNameTxt = "playernames";
    private const float StepDuration = 0.65f;
    private const float CameraMoveDuration = 0.8f;
    private const float AutomaticRollDelay = 0.75f;

    [SerializeField] private GameObject[] playerPrefabs;

    private readonly List<GameObject> players = new List<GameObject>();
    private readonly List<Transform> boardBlocks = new List<Transform>();
    private readonly List<int> playerBlockIndices = new List<int>();
    private DiceRollScript diceRollScript;
    private Camera boardCamera;
    private Canvas characterCanvas;
    private int currentPlayerIndex;
    private int startingBlockIndex;
    private Vector3 originalCameraPosition;
    private Quaternion originalCameraRotation;
    private Quaternion boardCameraRotation;
    private float followCameraDistance;
    private bool hasProcessedCurrentRoll;
    private bool isMoving;
    private bool isReady;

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

        if (diceRollScript == null)
        {
            Debug.LogError("DiceRollScript was not found in the scene.", this);
            enabled = false;
            return;
        }

        boardCamera = Camera.main;
        if (boardCamera == null)
        {
            Debug.LogError("A MainCamera is required to show the board.", this);
            enabled = false;
            return;
        }

        originalCameraPosition = boardCamera.transform.position;
        originalCameraRotation = boardCamera.transform.rotation;

        startingBlockIndex = boardBlocks.FindIndex(block => block.name == "Cube1");
        if (startingBlockIndex < 0)
        {
            startingBlockIndex = boardBlocks.FindIndex(block => block.name == "Cube");
        }

        if (startingBlockIndex < 0)
        {
            startingBlockIndex = boardBlocks.FindIndex(block => block.name == "Cube (1)");
        }

        if (startingBlockIndex < 0)
        {
            Debug.LogError("The starting board block named Cube1 was not found.", this);
            enabled = false;
            return;
        }

        CalculateBoardCameraView();
        CreatePlayers();
        UpdateCharacterScreenPositions();
        isReady = true;
        diceRollScript.SetRollAllowed(currentPlayerIndex == 0);
    }

    private void Update()
    {
        if (!isReady || diceRollScript == null)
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
            if (!IsBoardBlockName(blockName))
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

    private void CalculateBoardCameraView()
    {
        Bounds boardBounds = new Bounds(boardBlocks[0].position, Vector3.zero);
        foreach (Transform block in boardBlocks)
        {
            boardBounds.Encapsulate(block.position);
        }

        Vector3 boardCenter = boardBounds.center;
        boardCameraRotation = Quaternion.LookRotation(
            new Vector3(0f, -0.8f, 0.6f),
            Vector3.up);
        float verticalTangent = Mathf.Tan(boardCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float horizontalTangent = verticalTangent * boardCamera.aspect;
        Quaternion inverseRotation = Quaternion.Inverse(boardCameraRotation);
        float targetDistance = 0f;

        foreach (Transform block in boardBlocks)
        {
            Vector3 viewOffset = inverseRotation * (block.position - boardCenter);
            targetDistance = Mathf.Max(
                targetDistance,
                Mathf.Abs(viewOffset.x) / horizontalTangent - viewOffset.z);
            targetDistance = Mathf.Max(
                targetDistance,
                Mathf.Abs(viewOffset.y) / verticalTangent - viewOffset.z);
        }

        targetDistance = Mathf.Max(
            targetDistance * 1.25f,
            boardCamera.nearClipPlane + 2f);
        followCameraDistance = Mathf.Max(boardCamera.nearClipPlane + 2f, targetDistance * 0.55f);
    }

    private void UpdateCharacterScreenPositions()
    {
        UpdateCharacterScreenPositions(-1, Vector3.zero);
    }

    private void UpdateCharacterScreenPositions(int movingPlayerIndex, Vector3 movingPlayerPosition)
    {
        if (characterCanvas == null)
        {
            return;
        }

        for (int i = 0; i < players.Count; i++)
        {
            RectTransform characterRect = players[i].GetComponent<RectTransform>();
            if (characterRect == null)
            {
                continue;
            }

            Vector3 worldPosition = boardBlocks[playerBlockIndices[i]].position + Vector3.up * 0.7f;
            if (i == movingPlayerIndex)
            {
                worldPosition = movingPlayerPosition;
            }
            Vector3 viewportPosition = boardCamera.WorldToViewportPoint(worldPosition);
            bool isVisible = viewportPosition.z >= boardCamera.nearClipPlane
                && viewportPosition.z <= boardCamera.farClipPlane
                && viewportPosition.x >= 0f
                && viewportPosition.x <= 1f
                && viewportPosition.y >= 0f
                && viewportPosition.y <= 1f;

            if (players[i].activeSelf != isVisible)
            {
                players[i].SetActive(isVisible);
            }

            if (isVisible)
            {
                characterRect.anchoredPosition = GetBlockCanvasPosition(worldPosition, i);
            }
        }
    }

    private bool IsBoardBlockName(string blockName)
    {
        if (blockName == "Cube")
        {
            return true;
        }

        if (blockName.StartsWith("Cube (") && blockName.EndsWith(")"))
        {
            string number = blockName.Substring(6, blockName.Length - 7);
            return int.TryParse(number, out _);
        }

        return blockName.StartsWith("Cube") && int.TryParse(blockName.Substring(4), out _);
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
        int playerIndex = players.IndexOf(character);
        Vector3 currentPosition = GetBlockWorldPosition(playerBlockIndices[playerIndex], playerIndex);
        yield return MoveCamera(GetFollowCameraPosition(currentPosition), boardCameraRotation);

        RectTransform characterRect = character.GetComponent<RectTransform>();
        for (int step = 0; step < steps; step++)
        {
            int nextBlockIndex = (playerBlockIndices[playerIndex] + 1) % boardBlocks.Count;
            Vector3 startPosition = GetBlockWorldPosition(playerBlockIndices[playerIndex], playerIndex);
            Vector3 targetPosition = GetBlockWorldPosition(nextBlockIndex, playerIndex);
            float elapsed = 0f;
            while (elapsed < StepDuration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / StepDuration);
                float easedProgress = progress * progress * (3f - 2f * progress);
                Vector3 movingPosition = Vector3.Lerp(startPosition, targetPosition, easedProgress);
                boardCamera.transform.SetPositionAndRotation(
                    GetFollowCameraPosition(movingPosition),
                    boardCameraRotation);

                if (characterRect != null && characterCanvas != null)
                {
                    characterRect.anchoredPosition = GetBlockCanvasPosition(movingPosition, playerIndex);
                }
                else
                {
                    character.transform.position = movingPosition;
                }

                UpdateCharacterScreenPositions(playerIndex, movingPosition);
                yield return null;
            }

            playerBlockIndices[playerIndex] = nextBlockIndex;
            if (characterRect == null || characterCanvas == null)
            {
                character.transform.position = targetPosition;
            }
        }

        yield return MoveCamera(originalCameraPosition, originalCameraRotation);
        currentPlayerIndex = (currentPlayerIndex + 1) % players.Count;
        isMoving = false;

        if (currentPlayerIndex == 0)
        {
            diceRollScript.SetRollAllowed(true);
        }
        else
        {
            diceRollScript.SetRollAllowed(false);
            StartCoroutine(RollForAutomaticPlayer());
        }
    }

    private Vector3 GetBlockWorldPosition(int blockIndex, int playerIndex)
    {
        return boardBlocks[blockIndex].position + Vector3.up * (0.7f + playerIndex * 0.1f);
    }

    private Vector3 GetFollowCameraPosition(Vector3 characterPosition)
    {
        return characterPosition - boardCameraRotation * Vector3.forward * followCameraDistance;
    }

    private IEnumerator RollForAutomaticPlayer()
    {
        yield return new WaitForSeconds(AutomaticRollDelay);
        diceRollScript.RollAutomatically();
    }

    private IEnumerator MoveCamera(Vector3 targetPosition, Quaternion targetRotation)
    {
        Vector3 startPosition = boardCamera.transform.position;
        Quaternion startRotation = boardCamera.transform.rotation;
        float elapsed = 0f;

        while (elapsed < CameraMoveDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / CameraMoveDuration);
            float easedProgress = progress * progress * (3f - 2f * progress);
            boardCamera.transform.position = Vector3.Lerp(startPosition, targetPosition, easedProgress);
            boardCamera.transform.rotation = Quaternion.Slerp(startRotation, targetRotation, easedProgress);
            UpdateCharacterScreenPositions();
            yield return null;
        }

        boardCamera.transform.SetPositionAndRotation(targetPosition, targetRotation);
        UpdateCharacterScreenPositions();
    }

    private Vector2 GetBlockCanvasPosition(int blockIndex, int playerIndex)
    {
        return GetBlockCanvasPosition(GetBlockWorldPosition(blockIndex, playerIndex), playerIndex);
    }

    private Vector2 GetBlockCanvasPosition(Vector3 worldPosition, int playerIndex)
    {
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
