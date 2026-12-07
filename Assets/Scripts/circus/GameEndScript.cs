using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GameEndScript : MonoBehaviour
{
    private bool[] finishedPlayers;
    private int[] playerRollCounts;
    private string[] playerNames;
    private readonly List<int> finishOrder = new List<int>();
    private GameObject endScreen;
    private TMP_Text placedText;
    private TMP_Text rollsText;

    public bool AllPlayersFinished { get; private set; }

    private void Awake()
    {
        Canvas gameCanvas = FindFirstObjectByType<Canvas>();
        if (gameCanvas == null)
        {
            Debug.LogError("The Circus scene requires a Canvas for its end screen.", this);
            return;
        }

        Transform endScreenTransform = gameCanvas.transform.Find("GameEndScreen");
        if (endScreenTransform == null)
        {
            Debug.LogError("A GameEndScreen child is required under the Circus Canvas.", this);
            return;
        }

        endScreen = endScreenTransform.gameObject;
        endScreen.SetActive(false);
        placedText = FindEndScreenText(endScreenTransform, "YouPlaced");
        rollsText = FindEndScreenText(endScreenTransform, "Rolls");
    }

    public void Initialize(int playerCount)
    {
        finishedPlayers = new bool[playerCount];
        playerRollCounts = new int[playerCount];
        playerNames = new string[playerCount];
        finishOrder.Clear();
        AllPlayersFinished = false;
        if (endScreen != null)
        {
            endScreen.SetActive(false);
        }
    }

    public void RecordRoll(int playerIndex)
    {
        if (!IsValidPlayerIndex(playerIndex))
        {
            return;
        }

        if (finishedPlayers[playerIndex])
        {
            Debug.LogError("A finished player cannot roll again.", this);
            return;
        }

        playerRollCounts[playerIndex]++;
    }

    public bool HasPlayerFinished(int playerIndex)
    {
        if (!IsValidPlayerIndex(playerIndex))
        {
            return false;
        }

        return finishedPlayers[playerIndex];
    }

    public void MarkPlayerFinished(int playerIndex, string playerName)
    {
        if (!IsValidPlayerIndex(playerIndex))
        {
            return;
        }

        if (finishedPlayers[playerIndex])
        {
            return;
        }

        finishedPlayers[playerIndex] = true;
        playerNames[playerIndex] = string.IsNullOrWhiteSpace(playerName)
            ? "Player " + (playerIndex + 1)
            : playerName.Trim();
        finishOrder.Add(playerIndex);
        AllPlayersFinished = true;
        foreach (bool isFinished in finishedPlayers)
        {
            if (!isFinished)
            {
                AllPlayersFinished = false;
                break;
            }
        }

        Debug.Log(playerName + " finished in place " + finishOrder.Count + ".", this);
        if (AllPlayersFinished)
        {
            LeaderboardScript.RecordScore(playerNames[0], playerRollCounts[0]);
            ShowEndScreen(0);
        }
    }

    private TMP_Text FindEndScreenText(Transform screen, string childName)
    {
        Transform textObject = screen.Find(childName);
        if (textObject == null)
        {
            Debug.LogError("GameEndScreen is missing its " + childName + " text object.", this);
            return null;
        }

        TMP_Text text = textObject.GetComponentInChildren<TMP_Text>(true);
        if (text == null)
        {
            Debug.LogError(childName + " must contain a TextMeshPro component.", textObject);
        }

        return text;
    }

    private void ShowEndScreen(int playerIndex)
    {
        if (!IsValidPlayerIndex(playerIndex))
        {
            return;
        }

        if (!AllPlayersFinished)
        {
            Debug.LogError("The end screen cannot be shown until every player has finished.", this);
            return;
        }

        if (endScreen == null || placedText == null || rollsText == null)
        {
            Debug.LogError("The GameEndScreen UI could not be found or is missing required text.", this);
            return;
        }

        int place = finishOrder.IndexOf(playerIndex) + 1;
        if (place < 1)
        {
            Debug.LogError("The local player has no recorded finish position.", this);
            return;
        }

        placedText.text = "YOU PLACED : " + FormatPlacement(place);
        rollsText.text = "YOU HAD " + playerRollCounts[playerIndex] + " ROLLS:";
        endScreen.SetActive(true);
    }

    private bool IsValidPlayerIndex(int playerIndex)
    {
        if (finishedPlayers == null || playerRollCounts == null
            || playerIndex < 0 || playerIndex >= finishedPlayers.Length)
        {
            Debug.LogError("Invalid player index: " + playerIndex + ".", this);
            return false;
        }

        return true;
    }

    private string FormatPlacement(int place)
    {
        int lastTwoDigits = place % 100;
        if (lastTwoDigits >= 11 && lastTwoDigits <= 13)
        {
            return place + "th";
        }

        switch (place % 10)
        {
            case 1:
                return place + "st";
            case 2:
                return place + "nd";
            case 3:
                return place + "rd";
            default:
                return place + "th";
        }
    }
}
