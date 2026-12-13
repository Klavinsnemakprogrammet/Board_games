using System.Collections.Generic;
using UnityEngine;

// One step a piece can make. Squares are (row, column).
public struct CheckersMove
{
    public Vector2Int From;
    public Vector2Int To;
    public bool IsCapture;
    public Vector2Int Captured; // only meaningful when IsCapture is true
}

// Latvian checkers (dambrete) rules:
// - Men move one square diagonally forward.
// - Men capture both forwards and backwards.
// - Capturing is compulsory. If several captures are possible, the player picks which one.
// - After a capture, the same piece must keep capturing while it can (multi-jump).
//   Jumped pieces stay on the board until the move ends: they can't be jumped twice and they block.
// - A man reaching the far row becomes a king. If that happens in the middle of a capture,
//   it carries on capturing as a king straight away.
// - Kings move any distance diagonally ("flying kings"). A king captures a piece any distance
//   away and may land on any empty square behind it, but if some landing squares let it keep
//   capturing, it must pick one of those.
// - A player with no pieces or no legal move loses.
public static class CheckersRules
{
    public const int Size = CheckersBoardLayout.BoardSize;

    private static readonly Vector2Int[] Directions =
    {
        new Vector2Int(1, 1),
        new Vector2Int(1, -1),
        new Vector2Int(-1, 1),
        new Vector2Int(-1, -1),
    };

    private static readonly HashSet<CheckersPiece> NoneCaptured = new HashSet<CheckersPiece>();

    public static bool IsInside(Vector2Int square)
    {
        return square.x >= 0 && square.x < Size && square.y >= 0 && square.y < Size;
    }

    // Which way along the rows is "forward" for this team.
    public static int ForwardRow(CheckersTeam team)
    {
        return team == CheckersTeam.Warrior ? 1 : -1;
    }

    // The far row, where this team's men become kings.
    public static int PromotionRow(CheckersTeam team)
    {
        return team == CheckersTeam.Warrior ? Size - 1 : 0;
    }

    public static CheckersTeam Opponent(CheckersTeam team)
    {
        return team == CheckersTeam.Warrior ? CheckersTeam.FallenAngel : CheckersTeam.Warrior;
    }

    // Moves this piece may make at the start of its turn, with compulsory capture applied.
    public static List<CheckersMove> GetLegalMoves(CheckersPiece[,] grid, CheckersPiece piece)
    {
        if (SideHasCapture(grid, piece.Team))
        {
            return GetCaptures(grid, piece, Square(piece), piece.IsKing, NoneCaptured);
        }

        return GetSimpleMoves(grid, piece, Square(piece), piece.IsKing);
    }

    public static bool SideHasCapture(CheckersPiece[,] grid, CheckersTeam team)
    {
        foreach (CheckersPiece piece in grid)
        {
            if (piece != null && piece.Team == team &&
                GetCaptures(grid, piece, Square(piece), piece.IsKing, NoneCaptured).Count > 0)
            {
                return true;
            }
        }

        return false;
    }

    public static bool SideHasAnyMove(CheckersPiece[,] grid, CheckersTeam team)
    {
        foreach (CheckersPiece piece in grid)
        {
            if (piece != null && piece.Team == team && GetLegalMoves(grid, piece).Count > 0)
            {
                return true;
            }
        }

        return false;
    }

    // Non-capturing moves.
    public static List<CheckersMove> GetSimpleMoves(
        CheckersPiece[,] grid,
        CheckersPiece piece,
        Vector2Int from,
        bool isKing)
    {
        var moves = new List<CheckersMove>();
        foreach (Vector2Int direction in Directions)
        {
            if (!isKing && direction.x != ForwardRow(piece.Team))
            {
                continue;
            }

            Vector2Int square = from + direction;
            while (IsInside(square) && At(grid, square) == null)
            {
                moves.Add(new CheckersMove { From = from, To = square });
                if (!isKing)
                {
                    break;
                }

                square += direction;
            }
        }

        return moves;
    }

    // Capturing jumps from a square. `captured` holds pieces already jumped this move:
    // they still block, but can't be jumped again.
    public static List<CheckersMove> GetCaptures(
        CheckersPiece[,] grid,
        CheckersPiece piece,
        Vector2Int from,
        bool isKing,
        ICollection<CheckersPiece> captured)
    {
        var captures = new List<CheckersMove>();
        foreach (Vector2Int direction in Directions)
        {
            if (isKing)
            {
                AddKingCaptures(grid, piece, from, direction, captured, captures);
            }
            else
            {
                // Men capture in all four directions, backwards included.
                Vector2Int over = from + direction;
                Vector2Int landing = over + direction;
                if (!IsInside(landing))
                {
                    continue;
                }

                CheckersPiece victim = At(grid, over);
                if (IsEnemy(victim, piece.Team) && !captured.Contains(victim) &&
                    At(grid, landing) == null)
                {
                    captures.Add(new CheckersMove
                    {
                        From = from,
                        To = landing,
                        IsCapture = true,
                        Captured = over,
                    });
                }
            }
        }

        return captures;
    }

    private static void AddKingCaptures(
        CheckersPiece[,] grid,
        CheckersPiece piece,
        Vector2Int from,
        Vector2Int direction,
        ICollection<CheckersPiece> captured,
        List<CheckersMove> captures)
    {
        // Slide over empty squares to the first piece in this direction.
        Vector2Int square = from + direction;
        while (IsInside(square) && At(grid, square) == null)
        {
            square += direction;
        }

        if (!IsInside(square))
        {
            return;
        }

        CheckersPiece victim = At(grid, square);
        if (!IsEnemy(victim, piece.Team) || captured.Contains(victim))
        {
            return;
        }

        // Every empty square behind the victim is a possible landing.
        var landings = new List<Vector2Int>();
        Vector2Int landing = square + direction;
        while (IsInside(landing) && At(grid, landing) == null)
        {
            landings.Add(landing);
            landing += direction;
        }

        // If some landings let the king keep capturing, only those are allowed.
        var continuing = new List<Vector2Int>();
        foreach (Vector2Int option in landings)
        {
            if (CanContinueAfter(grid, piece, from, option, victim, captured))
            {
                continuing.Add(option);
            }
        }

        foreach (Vector2Int option in continuing.Count > 0 ? continuing : landings)
        {
            captures.Add(new CheckersMove
            {
                From = from,
                To = option,
                IsCapture = true,
                Captured = square,
            });
        }
    }

    // Would a king landing here after jumping `victim` have another capture?
    private static bool CanContinueAfter(
        CheckersPiece[,] grid,
        CheckersPiece piece,
        Vector2Int from,
        Vector2Int landing,
        CheckersPiece victim,
        ICollection<CheckersPiece> captured)
    {
        var capturedAfter = new HashSet<CheckersPiece>(captured) { victim };

        // Try the jump on the board, look for another capture, then undo it.
        CheckersPiece atFrom = At(grid, from);
        grid[from.x, from.y] = null;
        grid[landing.x, landing.y] = piece;

        bool canContinue = false;
        foreach (Vector2Int direction in Directions)
        {
            Vector2Int square = landing + direction;
            while (IsInside(square) && At(grid, square) == null)
            {
                square += direction;
            }

            if (!IsInside(square))
            {
                continue;
            }

            CheckersPiece next = At(grid, square);
            Vector2Int behind = square + direction;
            if (IsEnemy(next, piece.Team) && !capturedAfter.Contains(next) &&
                IsInside(behind) && At(grid, behind) == null)
            {
                canContinue = true;
                break;
            }
        }

        grid[landing.x, landing.y] = null;
        grid[from.x, from.y] = atFrom;
        return canContinue;
    }

    private static bool IsEnemy(CheckersPiece other, CheckersTeam team)
    {
        return other != null && other.Team != team;
    }

    private static CheckersPiece At(CheckersPiece[,] grid, Vector2Int square)
    {
        return grid[square.x, square.y];
    }

    private static Vector2Int Square(CheckersPiece piece)
    {
        return new Vector2Int(piece.Row, piece.Column);
    }
}
