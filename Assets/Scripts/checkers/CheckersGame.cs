using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs a game of checkers on the "Checkers Board": click one of your pieces, then click a
// highlighted square to move it. Rules are in CheckersRules.
[RequireComponent(typeof(CheckersTurnManager))]
public class CheckersGame : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float stepTime = 0.35f;
    [SerializeField] private float hopHeight = 0.5f;

    [Header("Sound")]
    [Tooltip("Played each time a piece lands on a square.")]
    [SerializeField] private AudioClip moveSound;

    [Header("On-screen text")]
    [Tooltip("Font for the turn text at the top of the screen.")]
    [SerializeField] private Font textFont;

    [Header("Square highlights")]
    [SerializeField] private Color movableColor = new Color32(150, 92, 205, 255);
    [SerializeField] private Color selectedColor = new Color32(240, 196, 80, 255);
    [SerializeField] private Color targetColor = new Color32(90, 200, 120, 255);

    private readonly CheckersPiece[,] grid = new CheckersPiece[CheckersRules.Size, CheckersRules.Size];
    private readonly MeshRenderer[,] squares = new MeshRenderer[CheckersRules.Size, CheckersRules.Size];
    private readonly List<CheckersPiece> capturedThisMove = new List<CheckersPiece>();

    private CheckersTurnManager turns;
    private Camera mainCamera;
    private MaterialPropertyBlock highlightBlock;
    private AudioSource moveAudio;

    private CheckersPiece selected;
    private List<CheckersMove> selectedMoves = new List<CheckersMove>();
    // Set while a piece is in the middle of a multi-capture and must keep jumping.
    private CheckersPiece capturingPiece;
    private bool busy;
    private bool gameOver;
    private string winnerName;

    private CheckersWinScreen winScreen;

    private string fallenAngelName = "Player 1";
    private string warriorName = "Player 2";

    // Names typed on the start game screen; shown in the turn and winner text.
    public void SetPlayerNames(string fallenAngel, string warrior)
    {
        fallenAngelName = fallenAngel;
        warriorName = warrior;
    }

    private void Awake()
    {
        turns = GetComponent<CheckersTurnManager>();
        highlightBlock = new MaterialPropertyBlock();

        moveAudio = gameObject.AddComponent<AudioSource>();
        moveAudio.playOnAwake = false;
        moveAudio.spatialBlend = 0f;

        // The win window stays hidden until someone wins.
        winScreen = FindFirstObjectByType<CheckersWinScreen>(FindObjectsInactive.Include);
        if (winScreen != null)
        {
            winScreen.Hide();
        }

        foreach (CheckersPiece piece in GetComponentsInChildren<CheckersPiece>())
        {
            grid[piece.Row, piece.Column] = piece;
        }

        // Find each board square from where it sits on the board.
        foreach (MeshRenderer meshRenderer in GetComponentsInChildren<MeshRenderer>())
        {
            if (!meshRenderer.name.StartsWith("Square "))
            {
                continue;
            }

            if (TryGetSquareAt(meshRenderer.transform.position, out Vector2Int square))
            {
                squares[square.x, square.y] = meshRenderer;
            }
        }
    }

    private void OnEnable()
    {
        turns.TurnChanged += OnTurnChanged;
    }

    private void OnDisable()
    {
        turns.TurnChanged -= OnTurnChanged;
    }

    private void OnTurnChanged(CheckersTeam team)
    {
        selected = null;
        selectedMoves.Clear();

        if (!CheckersRules.SideHasAnyMove(grid, team))
        {
            // No pieces left, or every piece is stuck: the other side wins.
            gameOver = true;
            CheckersTeam winner = CheckersRules.Opponent(team);
            winnerName = TeamName(winner);
            LeaderboardScript.RecordCheckersWin(winnerName);
            ClearHighlights();
            if (winScreen != null)
            {
                winScreen.Show(winnerName, winner);
            }

            return;
        }

        RefreshHighlights();
    }

    private void Update()
    {
        if (!turns.HasStarted || busy || gameOver || !Input.GetMouseButtonDown(0))
        {
            return;
        }

        // Paused, or clicking on a menu/button: don't move pieces underneath it.
        if (Time.timeScale == 0f ||
            (UnityEngine.EventSystems.EventSystem.current != null &&
             UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()))
        {
            return;
        }

        if (TryGetClickedSquare(out Vector2Int square))
        {
            HandleClick(square);
        }
    }

    private void HandleClick(Vector2Int square)
    {
        // Clicked one of the highlighted target squares: make that move.
        foreach (CheckersMove move in selectedMoves)
        {
            if (move.To == square)
            {
                StartCoroutine(MakeMove(selected, move));
                return;
            }
        }

        // In the middle of a multi-capture the same piece has to keep going.
        if (capturingPiece != null)
        {
            return;
        }

        CheckersPiece piece = grid[square.x, square.y];
        if (piece != null && piece.Team == turns.CurrentTeam)
        {
            List<CheckersMove> moves = CheckersRules.GetLegalMoves(grid, piece);
            if (moves.Count > 0)
            {
                selected = piece;
                selectedMoves = moves;
                RefreshHighlights();
                return;
            }
        }

        // Clicked something else: drop the selection.
        selected = null;
        selectedMoves.Clear();
        RefreshHighlights();
    }

    private IEnumerator MakeMove(CheckersPiece piece, CheckersMove move)
    {
        busy = true;
        ClearHighlights();

        // Swing at the piece being taken before jumping over it.
        if (move.IsCapture)
        {
            yield return piece.PlayAttack();
        }

        grid[move.From.x, move.From.y] = null;
        grid[move.To.x, move.To.y] = piece;
        piece.SetSquare(move.To.x, move.To.y);

        yield return Slide(piece, move.From, move.To, move.IsCapture ? hopHeight : hopHeight * 0.4f);

        if (moveSound != null)
        {
            // Uses the sound effects volume from Settings.
            moveAudio.PlayOneShot(moveSound, GameAudioSettings.SfxVolume);
        }

        if (move.IsCapture)
        {
            CheckersPiece victim = grid[move.Captured.x, move.Captured.y];
            capturedThisMove.Add(victim);
            victim.SetTaken(true);
        }

        // Reaching the far row makes a king, even halfway through a capture.
        if (!piece.IsKing && move.To.x == CheckersRules.PromotionRow(piece.Team))
        {
            piece.MakeKing();
        }

        if (move.IsCapture)
        {
            List<CheckersMove> more = CheckersRules.GetCaptures(
                grid, piece, move.To, piece.IsKing, capturedThisMove);
            if (more.Count > 0)
            {
                // Must keep capturing with the same piece.
                capturingPiece = piece;
                selected = piece;
                selectedMoves = more;
                busy = false;
                RefreshHighlights();
                yield break;
            }
        }

        // The move is over: take the jumped pieces off the board.
        foreach (CheckersPiece victim in capturedThisMove)
        {
            grid[victim.Row, victim.Column] = null;
            Destroy(victim.gameObject);
        }

        capturedThisMove.Clear();
        capturingPiece = null;
        selected = null;
        selectedMoves = new List<CheckersMove>();
        busy = false;

        turns.EndTurn();
    }

    private IEnumerator Slide(CheckersPiece piece, Vector2Int from, Vector2Int to, float height)
    {
        Vector3 start = SquareWorldPosition(from);
        Vector3 end = SquareWorldPosition(to);
        float distance = Vector2Int.Distance(from, to);
        // Longer king slides take a bit longer, but not much.
        float duration = stepTime * Mathf.Lerp(1f, 1.8f, Mathf.InverseLerp(1.4f, 9.9f, distance));

        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            float eased = Mathf.SmoothStep(0f, 1f, t);
            Vector3 position = Vector3.Lerp(start, end, eased);
            position.y += Mathf.Sin(eased * Mathf.PI) * height;
            piece.transform.position = position;
            yield return null;
        }

        piece.transform.position = end;
    }

    private void RefreshHighlights()
    {
        ClearHighlights();

        if (capturingPiece == null)
        {
            // Show which pieces can move this turn (only the ones that can capture, if any can).
            foreach (CheckersPiece piece in grid)
            {
                if (piece != null && piece.Team == turns.CurrentTeam &&
                    CheckersRules.GetLegalMoves(grid, piece).Count > 0)
                {
                    Highlight(new Vector2Int(piece.Row, piece.Column), movableColor);
                }
            }
        }

        if (selected != null)
        {
            Highlight(new Vector2Int(selected.Row, selected.Column), selectedColor);
            foreach (CheckersMove move in selectedMoves)
            {
                Highlight(move.To, targetColor);
            }
        }
    }

    private void Highlight(Vector2Int square, Color color)
    {
        MeshRenderer meshRenderer = squares[square.x, square.y];
        if (meshRenderer == null)
        {
            return;
        }

        highlightBlock.Clear();
        highlightBlock.SetColor("_BaseColor", color);
        highlightBlock.SetColor("_Color", color);
        meshRenderer.SetPropertyBlock(highlightBlock);
    }

    private void ClearHighlights()
    {
        foreach (MeshRenderer meshRenderer in squares)
        {
            if (meshRenderer != null)
            {
                meshRenderer.SetPropertyBlock(null);
            }
        }
    }

    private bool TryGetClickedSquare(out Vector2Int square)
    {
        square = default;
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return false;
            }
        }

        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, 500f);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        // If the click passes through a highlighted target square, that wins, even when a
        // character is standing in front of it on screen.
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<CheckersPiece>() == null &&
                TryGetSquareAt(hit.point, out Vector2Int hitSquare) && IsTargetSquare(hitSquare))
            {
                square = hitSquare;
                return true;
            }
        }

        foreach (RaycastHit hit in hits)
        {
            CheckersPiece piece = hit.collider.GetComponentInParent<CheckersPiece>();
            if (piece != null)
            {
                // Clicking one of your own characters selects it. Other characters stand in front
                // of squares, so look past them to the square that was clicked.
                if (piece.Team == turns.CurrentTeam && capturingPiece == null)
                {
                    square = new Vector2Int(piece.Row, piece.Column);
                    return true;
                }

                continue;
            }

            if (TryGetSquareAt(hit.point, out square))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsTargetSquare(Vector2Int square)
    {
        foreach (CheckersMove move in selectedMoves)
        {
            if (move.To == square)
            {
                return true;
            }
        }

        return false;
    }

    private bool TryGetSquareAt(Vector3 worldPosition, out Vector2Int square)
    {
        Vector3 local = transform.InverseTransformPoint(worldPosition);
        float middle = (CheckersRules.Size - 1) * 0.5f;
        square = new Vector2Int(
            Mathf.RoundToInt(local.z / CheckersBoardLayout.SquareSize + middle),
            Mathf.RoundToInt(local.x / CheckersBoardLayout.SquareSize + middle));
        return CheckersRules.IsInside(square);
    }

    private Vector3 SquareWorldPosition(Vector2Int square)
    {
        return transform.TransformPoint(CheckersBoardLayout.GetSquareCenter(square.x, square.y));
    }

    private string TeamName(CheckersTeam team)
    {
        return team == CheckersTeam.Warrior ? warriorName : fallenAngelName;
    }

    // Simple on-screen text for whose turn it is and who won.
    private void OnGUI()
    {
        // Hidden before the game starts and while paused (so it isn't drawn over the pause menu).
        if (!turns.HasStarted || Time.timeScale == 0f)
        {
            return;
        }

        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = Mathf.RoundToInt(Screen.height * 0.035f),
            alignment = TextAnchor.UpperCenter,
            fontStyle = textFont != null ? FontStyle.Normal : FontStyle.Bold,
        };
        if (textFont != null)
        {
            style.font = textFont;
        }
        style.normal.textColor = Color.white;

        if (gameOver && winScreen != null)
        {
            return;
        }

        // Fallback if the scene has no win window.
        if (gameOver)
        {
            var big = new GUIStyle(style) { fontSize = Mathf.RoundToInt(Screen.height * 0.07f) };
            big.normal.textColor = Color.white;
            GUI.Label(new Rect(0f, Screen.height * 0.3f, Screen.width, Screen.height * 0.12f),
                $"{winnerName} wins!", big);

            float buttonWidth = Screen.width * 0.18f;
            float buttonHeight = Screen.height * 0.07f;
            var buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = style.fontSize };
            if (GUI.Button(new Rect((Screen.width - buttonWidth) * 0.5f, Screen.height * 0.45f,
                    buttonWidth, buttonHeight), "Play again", buttonStyle))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }

            return;
        }

        string text = $"{TeamName(turns.CurrentTeam)}'s turn";
        if (capturingPiece != null)
        {
            text += " - keep capturing!";
        }
        else if (CheckersRules.SideHasCapture(grid, turns.CurrentTeam))
        {
            text += " - you must capture";
        }

        GUI.Label(new Rect(0f, Screen.height * 0.02f, Screen.width, Screen.height * 0.08f), text, style);
    }
}
