using UnityEngine;

public enum CheckersTeam
{
    Warrior,
    FallenAngel
}

// One checkers piece on the board. Plays its idle sprite frames on a loop.
public class CheckersPiece : MonoBehaviour
{
    [SerializeField] private CheckersTeam team;
    [SerializeField] private int row;
    [SerializeField] private int column;
    [SerializeField] private bool isKing;

    [Header("Visuals")]
    [SerializeField] private SpriteRenderer body;
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private float framesPerSecond = 12f;

    private float timeOffset;

    public CheckersTeam Team => team;
    public int Row => row;
    public int Column => column;
    public bool IsKing => isKing;

    public void Configure(
        CheckersTeam pieceTeam,
        int pieceRow,
        int pieceColumn,
        SpriteRenderer bodyRenderer,
        Sprite[] frames,
        float fps)
    {
        team = pieceTeam;
        row = pieceRow;
        column = pieceColumn;
        body = bodyRenderer;
        idleFrames = frames;
        framesPerSecond = fps;
    }

    private void Awake()
    {
        // Offset each piece so the whole army doesn't blink in sync.
        timeOffset = Random.value * 10f;
    }

    private void Update()
    {
        if (body == null || idleFrames == null || idleFrames.Length == 0)
        {
            return;
        }

        int frame = (int)((Time.time + timeOffset) * framesPerSecond) % idleFrames.Length;
        body.sprite = idleFrames[frame];
    }
}
