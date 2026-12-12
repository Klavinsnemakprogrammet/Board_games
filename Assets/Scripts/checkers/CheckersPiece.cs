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
    [Tooltip("How much the character leans back towards the camera. 0 = stands straight up, " +
             "1 = faces the camera fully (flat-on to the view).")]
    [Range(0f, 1f)]
    [SerializeField] private float leanTowardsCamera = 0.5f;

    private float timeOffset;
    private Camera mainCamera;
    private float bodyLift;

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

        // How high the sprite's centre sits above the piece's feet. The lean pivots round the feet
        // so the character stays standing on its square.
        if (body != null)
        {
            bodyLift = body.transform.localPosition.y;
        }
    }

    private void Update()
    {
        if (body == null)
        {
            return;
        }

        if (idleFrames == null || idleFrames.Length == 0)
        {
            return;
        }

        int frame = (int)((Time.time + timeOffset) * framesPerSecond) % idleFrames.Length;
        body.sprite = idleFrames[frame];
    }

    private void LateUpdate()
    {
        // The characters are flat sprites, so keep them standing upright and facing the camera
        // as it swings round the board.
        if (body == null)
        {
            return;
        }

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                return;
            }
        }

        Vector3 cameraForward = mainCamera.transform.forward;
        Vector3 facing = cameraForward;
        facing.y = 0f;
        if (facing.sqrMagnitude < 0.0001f)
        {
            return;
        }

        // Tilt back by part of the camera's downward angle.
        float cameraPitch = Vector3.Angle(facing, cameraForward);
        Quaternion rotation = Quaternion.LookRotation(facing, Vector3.up) *
            Quaternion.Euler(cameraPitch * leanTowardsCamera, 0f, 0f);

        body.transform.rotation = rotation;
        body.transform.position = transform.position + rotation * new Vector3(0f, bodyLift, 0f);
    }
}
