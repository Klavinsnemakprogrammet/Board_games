using System;
using UnityEngine;

// Keeps track of whose turn it is. CheckersGame calls EndTurn() when a player finishes a move.
public class CheckersTurnManager : MonoBehaviour
{
    // Fallen Angel always moves first.
    private const CheckersTeam StartingTeam = CheckersTeam.FallenAngel;

    public CheckersTeam CurrentTeam { get; private set; } = StartingTeam;

    public event Action<CheckersTeam> TurnChanged;

    private void Awake()
    {
        // The game rules live next to the turn manager on the board; add them if the scene
        // was set up before they existed.
        if (GetComponent<CheckersGame>() == null)
        {
            gameObject.AddComponent<CheckersGame>();
        }
    }

    public bool HasStarted { get; private set; }

    private void Start()
    {
        // With a start game screen showing, wait for its Play button. Otherwise start straight away.
        if (FindFirstObjectByType<CheckersStartScreen>() == null)
        {
            StartGame();
        }
    }

    public void StartGame()
    {
        if (HasStarted)
        {
            return;
        }

        HasStarted = true;
        CurrentTeam = StartingTeam;
        TurnChanged?.Invoke(CurrentTeam);
    }

    public void EndTurn()
    {
        CurrentTeam = CheckersRules.Opponent(CurrentTeam);
        TurnChanged?.Invoke(CurrentTeam);
    }
}
