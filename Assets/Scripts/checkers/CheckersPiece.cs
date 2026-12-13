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
    [Tooltip("Idle frames used once this piece becomes a king (Warrior2 / FallenAngel2).")]
    [SerializeField] private Sprite[] kingFrames;
    [SerializeField] private float kingFramesPerSecond = 12f;
    [Tooltip("Played when this piece captures another (Warrior1 attack / FallenAngel1 kick).")]
    [SerializeField] private Sprite[] attackFrames;
    [SerializeField] private float attackFramesPerSecond = 25f;
    [Tooltip("Attack used once this piece is a king (Warrior2 attack / FallenAngel2 slash).")]
    [SerializeField] private Sprite[] kingAttackFrames;
    [SerializeField] private float kingAttackFramesPerSecond = 25f;
    [Tooltip("How much the character leans back towards the camera. 0 = stands straight up, " +
             "1 = faces the camera fully (flat-on to the view).")]
    [Range(0f, 1f)]
    [SerializeField] private float leanTowardsCamera = 0.5f;

    private float timeOffset;
    private Camera mainCamera;
    private float bodyLift;
    private bool attacking;

    public CheckersTeam Team => team;
    public int Row => row;
    public int Column => column;
    public bool IsKing => isKing;

    // Kings stand a little taller than normal pieces.
    private const float KingScale = 1.15f;
    // Used only if no king sprites were set up.
    private static readonly Color KingTint = new Color(1f, 0.85f, 0.35f, 1f);
    private Color normalColor = Color.white;

    public void SetSquare(int newRow, int newColumn)
    {
        row = newRow;
        column = newColumn;
    }

    // A king turns into the team's other character (Warrior2 / FallenAngel2).
    public void MakeKing()
    {
        if (isKing)
        {
            return;
        }

        isKing = true;
        if (body == null)
        {
            return;
        }

        float scale = KingScale;
        if (kingFrames != null && kingFrames.Length > 0)
        {
            // Keep the new character the same on-screen height as the old one (then a bit taller).
            if (idleFrames != null && idleFrames.Length > 0)
            {
                scale *= idleFrames[0].bounds.size.y / kingFrames[0].bounds.size.y;
            }

            idleFrames = kingFrames;
            framesPerSecond = kingFramesPerSecond;
            body.sprite = kingFrames[0];

            if (kingAttackFrames != null && kingAttackFrames.Length > 0)
            {
                attackFrames = kingAttackFrames;
                attackFramesPerSecond = kingAttackFramesPerSecond;
            }
        }
        else
        {
            normalColor = KingTint;
        }

        body.transform.localScale *= scale;
        bodyLift *= KingScale;
        body.color = normalColor;
    }

    // Plays the attack animation once, then goes back to idle. Use with yield return.
    public System.Collections.IEnumerator PlayAttack()
    {
        if (body == null || attackFrames == null || attackFrames.Length == 0)
        {
            yield break;
        }

        attacking = true;
        float duration = attackFrames.Length / Mathf.Max(attackFramesPerSecond, 1f);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            int frame = Mathf.Min((int)(t * attackFramesPerSecond), attackFrames.Length - 1);
            body.sprite = attackFrames[frame];
            yield return null;
        }

        attacking = false;
    }

    // A piece jumped during a multi-capture fades until the move ends and it is removed.
    public void SetTaken(bool taken)
    {
        if (body == null)
        {
            return;
        }

        Color color = normalColor;
        color.a = taken ? 0.35f : 1f;
        body.color = color;
    }

    public void Configure(
        CheckersTeam pieceTeam,
        int pieceRow,
        int pieceColumn,
        SpriteRenderer bodyRenderer,
        Sprite[] frames,
        float fps,
        Sprite[] kingSprites,
        float kingFps,
        Sprite[] attackSprites,
        float attackFps,
        Sprite[] kingAttackSprites,
        float kingAttackFps)
    {
        team = pieceTeam;
        row = pieceRow;
        column = pieceColumn;
        body = bodyRenderer;
        idleFrames = frames;
        framesPerSecond = fps;
        kingFrames = kingSprites;
        kingFramesPerSecond = kingFps;
        attackFrames = attackSprites;
        attackFramesPerSecond = attackFps;
        kingAttackFrames = kingAttackSprites;
        kingAttackFramesPerSecond = kingAttackFps;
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

            // Lets the player click on the character itself to select it.
            if (body.GetComponent<Collider>() == null && body.sprite != null)
            {
                BoxCollider clickArea = body.gameObject.AddComponent<BoxCollider>();
                Bounds bounds = body.sprite.bounds;
                // The sprite image has empty space round the character, so use the middle part.
                clickArea.center = bounds.center;
                clickArea.size = new Vector3(bounds.size.x * 0.45f, bounds.size.y * 0.6f, 0.05f);
            }
        }
    }

    private void Update()
    {
        if (body == null)
        {
            return;
        }

        if (attacking || idleFrames == null || idleFrames.Length == 0)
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
