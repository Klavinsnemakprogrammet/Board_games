using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerScript : MonoBehaviour
{
    private const string PlayerNameTxt = "playernames";
    private const float StepDuration = 0.65f;
    private const float CameraMoveDuration = 0.8f;
    private const float AutomaticRollDelay = 0.75f;
    private const float DiceCameraDistance = 12f;
    private const float DiceCameraSmoothTime = 0.12f;

    [SerializeField] private GameObject[] playerPrefabs;
    [SerializeField] private DiceTextScript playerTurnText;

    private readonly List<GameObject> players = new List<GameObject>();
    private readonly List<Animator> playerAnimators = new List<Animator>();
    private readonly List<int> playerIdleStateHashes = new List<int>();
    private readonly List<int> playerWalkStateHashes = new List<int>();
    private readonly List<int> playerAttackStateHashes = new List<int>();
    private readonly List<Transform> boardBlocks = new List<Transform>();
    private readonly List<int> playerBlockIndices = new List<int>();
    private readonly List<HashSet<EnemyScript>> defeatedMedusasByPlayer = new List<HashSet<EnemyScript>>();
    private readonly Dictionary<int, EnemyScript> medusaPlatforms = new Dictionary<int, EnemyScript>();
    private GameEndScript gameEndScript;
    private DiceRollScript diceRollScript;
    private Camera boardCamera;
    private Canvas characterCanvas;
    private int currentPlayerIndex;
    private int startingBlockIndex;
    private Vector3 originalCameraPosition;
    private Quaternion originalCameraRotation;
    private Quaternion boardCameraRotation;
    private float followCameraDistance;
    private Vector3 diceCameraVelocity;
    private bool hasProcessedCurrentRoll;
    private bool isMoving;
    private bool isReady;
    private bool isFollowingDice;
    private bool isMedusaChallengeActive;

    private void Start()
    {
        diceRollScript = FindFirstObjectByType<DiceRollScript>();
        gameEndScript = GetComponent<GameEndScript>();
        characterCanvas = FindFirstObjectByType<Canvas>();

        if (gameEndScript == null)
        {
            Debug.LogError("GameEndScript was not found on the player controller.", this);
            enabled = false;
            return;
        }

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

        FindMedusaPlatforms();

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
        gameEndScript.Initialize(players.Count);
        UpdateCharacterScreenPositions();
        if (playerTurnText == null)
        {
            playerTurnText = FindFirstObjectByType<DiceTextScript>();
        }

        if (playerTurnText == null)
        {
            Debug.LogWarning("DiceTextScript was not found; the current player turn will not be displayed.", this);
        }
        else
        {
            UpdatePlayerTurnText();
        }

        isReady = true;
        diceRollScript.SetRollAllowed(currentPlayerIndex == 0);
    }

    private void Update()
    {
        if (!isReady || diceRollScript == null)
        {
            return;
        }

        if (!diceRollScript.firstThrown || !diceRollScript.isLanded)
        {
            hasProcessedCurrentRoll = false;
            if (diceRollScript.firstThrown && !diceRollScript.isLanded
                && (!isMoving || isMedusaChallengeActive))
            {
                FollowDiceWhileRolling();
            }
            else
            {
                isFollowingDice = false;
                diceCameraVelocity = Vector3.zero;
            }

            return;
        }

        isFollowingDice = false;
        diceCameraVelocity = Vector3.zero;

        if (hasProcessedCurrentRoll || isMoving)
        {
            return;
        }

        hasProcessedCurrentRoll = true;
        gameEndScript.RecordRoll(currentPlayerIndex);
        if (!int.TryParse(diceRollScript.diceFaceNumb, out int steps) || steps < 1)
        {
            Debug.LogWarning("The dice landed on an invalid face: " + diceRollScript.diceFaceNumb, this);
            return;
        }

        StartCoroutine(MovePlayer(players[currentPlayerIndex], steps));
    }

    private void FollowDiceWhileRolling()
    {
        if (!isFollowingDice)
        {
            diceCameraVelocity = Vector3.zero;
            isFollowingDice = true;
        }

        Vector3 dicePosition = diceRollScript.transform.position;
        Vector3 cameraOffset = (Vector3.up - Vector3.forward).normalized * DiceCameraDistance;
        Vector3 targetPosition = dicePosition + cameraOffset;
        boardCamera.transform.position = Vector3.SmoothDamp(
            boardCamera.transform.position,
            targetPosition,
            ref diceCameraVelocity,
            DiceCameraSmoothTime);

        Vector3 directionToDice = dicePosition - boardCamera.transform.position;
        if (directionToDice.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(directionToDice, Vector3.up);
            boardCamera.transform.rotation = Quaternion.Slerp(
                boardCamera.transform.rotation,
                targetRotation,
                Mathf.Clamp01(Time.deltaTime * 8f));
        }

        UpdateCharacterScreenPositions();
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

    private void FindMedusaPlatforms()
    {
        foreach (EnemyScript medusa in FindObjectsByType<EnemyScript>(FindObjectsSortMode.None))
        {
            Vector2 medusaPosition = new Vector2(medusa.transform.position.x, medusa.transform.position.z);
            int closestBlockIndex = -1;
            float closestDistanceSquared = float.MaxValue;

            for (int i = 0; i < boardBlocks.Count; i++)
            {
                Vector2 blockPosition = new Vector2(boardBlocks[i].position.x, boardBlocks[i].position.z);
                float distanceSquared = (medusaPosition - blockPosition).sqrMagnitude;
                if (distanceSquared < closestDistanceSquared)
                {
                    closestDistanceSquared = distanceSquared;
                    closestBlockIndex = i;
                }
            }

            if (closestBlockIndex < 0 || closestDistanceSquared > 1f)
            {
                Debug.LogError("Medusa " + medusa.name + " is not positioned on a board block.", medusa);
                continue;
            }

            if (medusaPlatforms.ContainsKey(closestBlockIndex))
            {
                Debug.LogError("Multiple Medusas are assigned to the same board block.", medusa);
                continue;
            }

            medusaPlatforms.Add(closestBlockIndex, medusa);
        }
    }

    private IEnumerator ResolveMedusaEncounter(EnemyScript medusa, int playerIndex)
    {
        int medusaRoll = Random.Range(1, 7);
        if (playerTurnText != null)
        {
            playerTurnText.SetGameMessage("Medusa rolled " + medusaRoll + ". Roll higher to defeat her!");
        }

        diceRollScript.SetRollAllowed(true);
        diceRollScript.ResetDice();
        diceRollScript.SetRollAllowed(false);

        isMedusaChallengeActive = true;
        Vector3 diceCameraPosition = GetDiceCameraPosition();
        yield return MoveCamera(diceCameraPosition, GetDiceCameraRotation(diceCameraPosition));

        diceRollScript.SetRollAllowed(true);
        if (playerIndex != 0)
        {
            yield return new WaitForSeconds(AutomaticRollDelay);
            diceRollScript.RollAutomatically();
        }

        while (!diceRollScript.isLanded)
        {
            yield return null;
        }

        diceRollScript.SetRollAllowed(false);
        hasProcessedCurrentRoll = true;
        gameEndScript.RecordRoll(playerIndex);
        isMedusaChallengeActive = false;
        isFollowingDice = false;
        if (!int.TryParse(diceRollScript.diceFaceNumb, out int playerRoll))
        {
            Debug.LogError("The dice landed on an invalid face during a Medusa encounter.", this);
            playerRoll = 0;
        }

        bool defeatedMedusa = playerRoll > medusaRoll;
        if (playerTurnText != null)
        {
            playerTurnText.SetGameMessage(
                "You rolled " + playerRoll + "; Medusa rolled " + medusaRoll
                + (defeatedMedusa ? ". Medusa defeated!" : ". Medusa attacks!"));
        }

        int playerBlockIndex = playerBlockIndices[playerIndex];
        Vector3 blockPosition = GetBlockWorldPosition(playerBlockIndex, playerIndex);
        yield return MoveCamera(GetFollowCameraPosition(blockPosition), boardCameraRotation);

        if (defeatedMedusa)
        {
            defeatedMedusasByPlayer[playerIndex].Add(medusa);
            yield return PlayCharacterAttackAnimation(playerIndex);
            yield return medusa.PlayDieAnimation();
            medusa.Respawn();
        }
        else
        {
            yield return medusa.PlayAttackAnimation();
        }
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

        if (blockName.StartsWith("Cube "))
        {
            return int.TryParse(blockName.Substring(5), out _);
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
        List<int> npcPrefabIndices = new List<int>();
        for (int i = 0; i < playerPrefabs.Length; i++)
        {
            if (i != selectedCharacter)
            {
                npcPrefabIndices.Add(i);
            }
        }

        for (int i = npcPrefabIndices.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            int prefabIndex = npcPrefabIndices[i];
            npcPrefabIndices[i] = npcPrefabIndices[swapIndex];
            npcPrefabIndices[swapIndex] = prefabIndex;
        }

        for (int i = 0; i < playerCount; i++)
        {
            int prefabIndex = i == 0
                ? selectedCharacter
                : npcPrefabIndices.Count == 0
                    ? selectedCharacter
                    : npcPrefabIndices[(i - 1) % npcPrefabIndices.Count];
            GameObject character = Instantiate(playerPrefabs[prefabIndex]);
            players.Add(character);
            defeatedMedusasByPlayer.Add(new HashSet<EnemyScript>());
            playerBlockIndices.Add(startingBlockIndex);
            ConfigureCharacterAnimator(character, i);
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
        SetCharacterFacing(character, false);
        if (characterRect != null && characterCanvas != null)
        {
            characterRect.SetParent(characterCanvas.transform, false);
            characterRect.SetAsFirstSibling();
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

        bool canContinueMovement = true;
        if (medusaPlatforms.TryGetValue(playerBlockIndices[playerIndex], out EnemyScript startingMedusa)
            && !defeatedMedusasByPlayer[playerIndex].Contains(startingMedusa))
        {
            SetCharacterWalking(playerIndex, false);
            yield return ResolveMedusaEncounter(startingMedusa, playerIndex);
            canContinueMovement = defeatedMedusasByPlayer[playerIndex].Contains(startingMedusa);
        }

        SetCharacterWalking(playerIndex, canContinueMovement);

        RectTransform characterRect = character.GetComponent<RectTransform>();
        for (int step = 0; canContinueMovement && step < steps; step++)
        {
            int nextBlockIndex = (playerBlockIndices[playerIndex] + 1) % boardBlocks.Count;
            Vector3 startPosition = GetBlockWorldPosition(playerBlockIndices[playerIndex], playerIndex);
            Vector3 targetPosition = GetBlockWorldPosition(nextBlockIndex, playerIndex);
            SetCharacterFacingForMovement(character, startPosition, targetPosition);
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

            if (nextBlockIndex == startingBlockIndex)
            {
                NameScript characterName = character.GetComponent<NameScript>();
                string playerName = characterName != null ? characterName.PlayerName : character.name;
                gameEndScript.MarkPlayerFinished(playerIndex, playerName);
                break;
            }

            if (medusaPlatforms.TryGetValue(nextBlockIndex, out EnemyScript medusa)
                && !defeatedMedusasByPlayer[playerIndex].Contains(medusa))
            {
                SetCharacterWalking(playerIndex, false);
                yield return ResolveMedusaEncounter(medusa, playerIndex);
                if (!defeatedMedusasByPlayer[playerIndex].Contains(medusa))
                {
                    break;
                }

                if (step < steps - 1)
                {
                    SetCharacterWalking(playerIndex, true);
                }
            }
        }

        SetCharacterWalking(playerIndex, false);
        yield return MoveCamera(originalCameraPosition, originalCameraRotation);
        isMoving = false;

        if (gameEndScript.AllPlayersFinished)
        {
            diceRollScript.SetRollAllowed(false);
            isReady = false;
            if (playerTurnText != null)
            {
                playerTurnText.SetGameMessage("Everyone has reached the finish!");
            }
            yield break;
        }

        for (int offset = 1; offset <= players.Count; offset++)
        {
            int nextPlayerIndex = (currentPlayerIndex + offset) % players.Count;
            if (!gameEndScript.HasPlayerFinished(nextPlayerIndex))
            {
                currentPlayerIndex = nextPlayerIndex;
                break;
            }
        }

        UpdatePlayerTurnText();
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

    private void SetCharacterFacingForMovement(GameObject character, Vector3 startPosition, Vector3 targetPosition)
    {
        Vector3 screenDirection = Quaternion.Inverse(boardCameraRotation) * (targetPosition - startPosition);
        if (Mathf.Abs(screenDirection.x) < 0.001f && Mathf.Abs(screenDirection.y) < 0.001f)
        {
            return;
        }

        bool facesLeft = Mathf.Abs(screenDirection.x) >= Mathf.Abs(screenDirection.y)
            ? screenDirection.x < 0f
            : screenDirection.y > 0f;
        SetCharacterFacing(character, facesLeft);
    }

    private void SetCharacterFacing(GameObject character, bool facesLeft)
    {
        Vector3 characterScale = character.transform.localScale;
        characterScale.x = Mathf.Abs(characterScale.x) * (facesLeft ? -1f : 1f);
        character.transform.localScale = characterScale;

        Transform nameField = character.transform.Find("NameField");
        if (nameField != null)
        {
            Vector3 nameScale = nameField.localScale;
            nameScale.x = Mathf.Abs(nameScale.x) * (facesLeft ? -1f : 1f);
            nameField.localScale = nameScale;
        }
    }

    private void ConfigureCharacterAnimator(GameObject character, int playerIndex)
    {
        Animator animator = character.GetComponentInChildren<Animator>(true);
        playerAnimators.Add(animator);

        if (animator == null)
        {
            playerIdleStateHashes.Add(0);
            playerWalkStateHashes.Add(0);
            playerAttackStateHashes.Add(0);
            Debug.LogWarning("No Animator was found on character prefab " + character.name + ".", character);
            return;
        }

        string characterName = character.name.Replace("(Clone)", string.Empty);
        int idleStateHash = FindAnimationState(animator, characterName, false);
        int walkStateHash = FindAnimationState(animator, characterName, true);
        int attackStateHash = FindAttackAnimationState(animator, characterName);
        playerIdleStateHashes.Add(idleStateHash);
        playerWalkStateHashes.Add(walkStateHash);
        playerAttackStateHashes.Add(attackStateHash);

        if (idleStateHash == 0 || walkStateHash == 0)
        {
            Debug.LogWarning(
                "Idle or walking animation state was not found for " + character.name + ".",
                character);
            return;
        }

        if (attackStateHash == 0)
        {
            Debug.LogWarning("An attack or kick animation state was not found for " + character.name + ".", character);
        }

        SetCharacterWalking(playerIndex, false);
    }

    private int FindAttackAnimationState(Animator animator, string characterName)
    {
        string[] stateNames;
        switch (characterName)
        {
            case "FallenAngelPlayer1":
                stateNames = new[] { "FallenAngel1Kick_Sanim" };
                break;
            case "FallenAngelPlayer2":
                stateNames = new[] { "FallenAngel2SlashS" };
                break;
            case "EvilMan":
                stateNames = new[] { "EvilManSlashS" };
                break;
            case "Golem":
                stateNames = new[] { "GolemSlashS" };
                break;
            case "Warrior2":
                stateNames = new[] { "Warrior2Attack" };
                break;
            case "Warrior1":
                stateNames = new[] { "Warrior1AttackS" };
                break;
            case "Orc":
                stateNames = new[] { "OrcKickS" };
                break;
            default:
                stateNames = new[]
                {
                    "FallenAngel1Kick_Sanim",
                    "Warrior1AttackS",
                    "Warrior2Attack",
                    "OrcKickS",
                    "GolemSlashS",
                    "EvilManSlashS",
                    "FallenAngel2SlashS"
                };
                break;
        }

        foreach (string stateName in stateNames)
        {
            int stateHash = Animator.StringToHash("Base Layer." + stateName);
            if (animator.HasState(0, stateHash))
            {
                return stateHash;
            }
        }

        return 0;
    }

    private IEnumerator PlayCharacterAttackAnimation(int playerIndex)
    {
        Animator animator = playerAnimators[playerIndex];
        int attackStateHash = playerAttackStateHashes[playerIndex];
        if (animator == null || attackStateHash == 0)
        {
            yield break;
        }

        animator.Play(attackStateHash, 0, 0f);
        animator.Update(0f);
        yield return new WaitForSeconds(animator.GetCurrentAnimatorStateInfo(0).length);
    }

    private int FindAnimationState(Animator animator, string characterName, bool walking)
    {
        string[] stateNames;
        switch (characterName)
        {
            case "FallenAngelPlayer1":
                stateNames = walking
                    ? new[] { "FallenAngel1WalkS" }
                    : new[] { "FallenAngel1S" };
                break;
            case "FallenAngelPlayer2":
                stateNames = walking
                    ? new[] { "FallenAngel2WalkS" }
                    : new[] { "FallenAngel2S" };
                break;
            case "EvilMan":
                stateNames = walking
                    ? new[] { "EvilManWalkS" }
                    : new[] { "EvilManIdleS" };
                break;
            case "Golem":
                stateNames = walking
                    ? new[] { "GolemWalkingS" }
                    : new[] { "GolemIdleS" };
                break;
            case "Warrior2":
                stateNames = walking
                    ? new[] { "Warrior2WalkS" }
                    : new[] { "Warrior2IdleS" };
                break;
            case "Warrior1":
                stateNames = walking
                    ? new[] { "Warrior1WalkS", "OrcWalkingS" }
                    : new[] { "Warrior1Idle", "OrcIdle" };
                break;
            case "Orc":
                stateNames = walking
                    ? new[] { "OrcWalkingS" }
                    : new[] { "OrcIdle" };
                break;
            default:
                stateNames = walking
                    ? new[] { "Warrior1WalkS", "Warrior2WalkS", "OrcWalkingS", "GolemWalkingS", "EvilManWalkS", "FallenAngel1WalkS", "FallenAngel2WalkS" }
                    : new[] { "Warrior1Idle", "Warrior2IdleS", "OrcIdle", "GolemIdleS", "EvilManIdleS", "FallenAngel1S", "FallenAngel2S" };
                break;
        }

        foreach (string stateName in stateNames)
        {
            int stateHash = Animator.StringToHash("Base Layer." + stateName);
            if (animator.HasState(0, stateHash))
            {
                return stateHash;
            }
        }

        return 0;
    }

    private void SetCharacterWalking(int playerIndex, bool isWalking)
    {
        Animator animator = playerAnimators[playerIndex];
        if (animator == null)
        {
            return;
        }

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.type != AnimatorControllerParameterType.Bool)
            {
                continue;
            }

            if (parameter.name == "walk")
            {
                animator.SetBool(parameter.name, isWalking);
            }
            else if (parameter.name == "idle")
            {
                animator.SetBool(parameter.name, !isWalking);
            }
        }

        int stateHash = isWalking
            ? playerWalkStateHashes[playerIndex]
            : playerIdleStateHashes[playerIndex];
        if (stateHash != 0)
        {
            animator.Play(stateHash, 0, 0f);
        }
    }

    private Vector3 GetFollowCameraPosition(Vector3 characterPosition)
    {
        return characterPosition - boardCameraRotation * Vector3.forward * followCameraDistance;
    }

    private Vector3 GetDiceCameraPosition()
    {
        Vector3 cameraOffset = (Vector3.up - Vector3.forward).normalized * DiceCameraDistance;
        return diceRollScript.transform.position + cameraOffset;
    }

    private Quaternion GetDiceCameraRotation(Vector3 cameraPosition)
    {
        Vector3 directionToDice = diceRollScript.transform.position - cameraPosition;
        return Quaternion.LookRotation(directionToDice, Vector3.up);
    }

    private IEnumerator RollForAutomaticPlayer()
    {
        yield return new WaitForSeconds(AutomaticRollDelay);
        diceRollScript.RollAutomatically();
    }

    private void UpdatePlayerTurnText()
    {
        if (playerTurnText == null)
        {
            return;
        }

        NameScript characterName = players[currentPlayerIndex].GetComponent<NameScript>();
        if (characterName == null)
        {
            Debug.LogError("NameScript was not found on the current player.", players[currentPlayerIndex]);
            return;
        }

        playerTurnText.SetPlayerTurn(characterName.PlayerName);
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
