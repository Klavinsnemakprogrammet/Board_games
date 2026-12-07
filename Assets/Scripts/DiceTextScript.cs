using TMPro;
using UnityEngine;

public class DiceTextScript : MonoBehaviour
{
    [SerializeField] private TMP_Text playerTurnText;

    private void Awake()
    {
        if (playerTurnText == null)
        {
            playerTurnText = GetComponent<TMP_Text>();
        }

        if (playerTurnText == null)
        {
            Debug.LogError("A TextMeshPro text component is required to display the player turn.", this);
        }
    }

    public void SetPlayerTurn(string playerName)
    {
        if (playerTurnText == null)
        {
            return;
        }

        playerTurnText.text = playerName + " turn";
    }

    public void SetGameMessage(string message)
    {
        if (playerTurnText == null)
        {
            return;
        }

        playerTurnText.text = message;
    }
}
