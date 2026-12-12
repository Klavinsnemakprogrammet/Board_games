using System;
using UnityEngine;

// Keeps track of whose turn it is. Call EndTurn() after a player finishes a move.
public class CheckersTurnManager : MonoBehaviour
{
    // Fallen Angel always moves first.
    private const CheckersTeam StartingTeam = CheckersTeam.FallenAngel;

    [Tooltip("Until moving pieces is implemented, press this key to pass the turn.")]
    [SerializeField] private bool debugEndTurnKey = true;
    [SerializeField] private KeyCode endTurnKey = KeyCode.Space;

    public CheckersTeam CurrentTeam { get; private set; }

    public event Action<CheckersTeam> TurnChanged;

    private void Start()
    {
        CurrentTeam = StartingTeam;
        TurnChanged?.Invoke(CurrentTeam);
    }

    private void Update()
    {
        if (debugEndTurnKey && Input.GetKeyDown(endTurnKey))
        {
            EndTurn();
        }
    }

    public void EndTurn()
    {
        CurrentTeam = CurrentTeam == CheckersTeam.Warrior
            ? CheckersTeam.FallenAngel
            : CheckersTeam.Warrior;
        TurnChanged?.Invoke(CurrentTeam);
    }
}
