using UnityEngine;

// Put on the Checkers camera. Looks down at the board from behind the current player,
// and orbits round to the other side when the turn changes.
[RequireComponent(typeof(Camera))]
public class CheckersCameraController : MonoBehaviour
{
    [SerializeField] private CheckersTurnManager turnManager;
    [SerializeField] private Transform board;

    [Tooltip("How steeply the camera looks down at the board (90 = straight down).")]
    [Range(10f, 90f)]
    [SerializeField] private float pitch = 52f;

    [Tooltip("Work out the distance and aim automatically so the board is centred on screen.")]
    [SerializeField] private bool autoFrame = true;
    [Tooltip("With auto frame on: how much of the screen the board fills (1 = touches the edges).")]
    [Range(0.3f, 1f)]
    [SerializeField] private float screenFill = 0.85f;

    [Tooltip("With auto frame off: how far the camera is from the middle of the board.")]
    [SerializeField] private float distance = 13.5f;
    [Tooltip("With auto frame off: moves the aim towards the far side (in squares). Negative = near side.")]
    [SerializeField] private float lookAhead = -1.6f;

    [Tooltip("Seconds it takes to swing round to the other player's side.")]
    [SerializeField] private float turnTime = 1.2f;

    [Header("Game start")]
    [Tooltip("Where the camera starts before swinging behind the first player (0 = Warrior side, 90 = side-on).")]
    [SerializeField] private float introStartYaw = 0f;
    [Tooltip("Seconds to show the starting view before the camera swings round.")]
    [SerializeField] private float introDelay = 0.5f;
    [Tooltip("Seconds the opening swing takes.")]
    [SerializeField] private float introTime = 2f;

    private float yaw;
    private float startYaw;
    private float targetYaw;
    private float turnProgress = 1f;
    private float currentTurnTime;
    private float delayLeft;
    private bool hasFirstTurn;

    private Camera cam;
    private float framedAspect = -1f;
    private float framedPitch;
    private float framedFill;
    private float framedFov;
    private float framedDistance;
    private float framedLookAhead;

    // Tallest a character's head reaches above the board, so far-side heads aren't cut off.
    private const float PieceHeadHeight = 1.3f;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (turnManager == null)
        {
            turnManager = FindFirstObjectByType<CheckersTurnManager>();
        }
    }

    private void OnEnable()
    {
        if (turnManager != null)
        {
            turnManager.TurnChanged += OnTurnChanged;
        }
    }

    private void OnDisable()
    {
        if (turnManager != null)
        {
            turnManager.TurnChanged -= OnTurnChanged;
        }
    }

    private void OnTurnChanged(CheckersTeam team)
    {
        float wanted = CheckersBoardLayout.CameraYawFor(team);

        if (!hasFirstTurn)
        {
            // Start of the game: show the board from introStartYaw, then swing round
            // behind the player who goes first (Fallen Angel).
            hasFirstTurn = true;
            yaw = introStartYaw;
            startYaw = introStartYaw;
            targetYaw = introStartYaw + Mathf.Repeat(wanted - introStartYaw, 360f);
            ApplyYaw(yaw);
            if (!Mathf.Approximately(startYaw, targetYaw))
            {
                turnProgress = 0f;
                currentTurnTime = introTime;
                delayLeft = introDelay;
            }

            return;
        }

        // Keep orbiting the same way each turn instead of swinging back and forth.
        if (!Mathf.Approximately(Mathf.Repeat(targetYaw, 360f), wanted))
        {
            startYaw = yaw;
            targetYaw += 180f;
            turnProgress = 0f;
            currentTurnTime = turnTime;
            delayLeft = 0f;
        }
    }

    private void LateUpdate()
    {
        if (delayLeft > 0f)
        {
            delayLeft -= Time.deltaTime;
        }
        else if (turnProgress < 1f)
        {
            turnProgress = Mathf.Min(1f, turnProgress + Time.deltaTime / Mathf.Max(currentTurnTime, 0.01f));
            yaw = Mathf.Lerp(startYaw, targetYaw, Mathf.SmoothStep(0f, 1f, turnProgress));

            if (turnProgress >= 1f)
            {
                yaw = Mathf.Repeat(targetYaw, 360f);
                targetYaw = yaw;
            }
        }

        ApplyYaw(yaw);
    }

    private void ApplyYaw(float yawDegrees)
    {
        float useDistance = distance;
        float useLookAhead = lookAhead;
        if (autoFrame)
        {
            UpdateFraming();
            useDistance = framedDistance;
            useLookAhead = framedLookAhead;
        }

        Quaternion orbit = Quaternion.Euler(0f, yawDegrees, 0f);
        Vector3 centre = CheckersBoardLayout.BoardCenter + orbit * new Vector3(0f, 0f, useLookAhead);
        if (board != null)
        {
            centre = board.TransformPoint(centre);
        }

        Quaternion rotation = Quaternion.Euler(pitch, yawDegrees, 0f);
        transform.SetPositionAndRotation(
            centre - rotation * Vector3.forward * useDistance,
            rotation);
    }

    // Finds the aim and distance that put the board in the middle of the screen at the
    // chosen size. Only recalculated when the screen shape or settings change.
    private void UpdateFraming()
    {
        if (cam == null)
        {
            cam = GetComponent<Camera>();
        }

        if (Mathf.Approximately(framedAspect, cam.aspect) &&
            Mathf.Approximately(framedPitch, pitch) &&
            Mathf.Approximately(framedFill, screenFill) &&
            Mathf.Approximately(framedFov, cam.fieldOfView))
        {
            return;
        }

        framedAspect = cam.aspect;
        framedPitch = pitch;
        framedFill = screenFill;
        framedFov = cam.fieldOfView;

        // Bigger distance = smaller board on screen, so search for the distance that fills screenFill.
        float near = 1f;
        float far = 200f;
        for (int i = 0; i < 40; i++)
        {
            float mid = (near + far) * 0.5f;
            float lookAt = CentredLookAhead(mid);
            if (ScreenSize(mid, lookAt) > screenFill)
            {
                near = mid;
            }
            else
            {
                far = mid;
            }
        }

        framedDistance = far;
        framedLookAhead = CentredLookAhead(far);
    }

    // For a given distance, the aim (along the board) that puts the board's top and bottom
    // edges the same distance from the middle of the screen.
    private float CentredLookAhead(float cameraDistance)
    {
        float half = BoardHalfSize();
        float low = -half * 2f;
        float high = half * 2f;
        for (int i = 0; i < 40; i++)
        {
            float mid = (low + high) * 0.5f;
            GetVerticalExtent(cameraDistance, mid, out float bottom, out float top);
            // Aiming further towards the far side moves the board down the screen.
            if (top + bottom > 0f)
            {
                low = mid;
            }
            else
            {
                high = mid;
            }
        }

        return (low + high) * 0.5f;
    }

    // How much of the screen the board takes up (the larger of height and width, 1 = full).
    private float ScreenSize(float cameraDistance, float aim)
    {
        GetVerticalExtent(cameraDistance, aim, out float bottom, out float top);
        float height = (top - bottom) * 0.5f;

        // The near corners are the widest part of the board on screen.
        float half = BoardHalfSize();
        Vector2 nearCorner = Project(new Vector3(half, 0f, -half), cameraDistance, aim);
        float width = Mathf.Abs(nearCorner.x);

        return Mathf.Max(height, width);
    }

    private void GetVerticalExtent(float cameraDistance, float aim, out float bottom, out float top)
    {
        float half = BoardHalfSize();
        float headRow = (CheckersBoardLayout.BoardSize - 1) * 0.5f * CheckersBoardLayout.SquareSize;
        bottom = Project(new Vector3(0f, 0f, -half), cameraDistance, aim).y;
        float farEdge = Project(new Vector3(0f, 0f, half), cameraDistance, aim).y;
        float farHeads = Project(new Vector3(0f, PieceHeadHeight, headRow), cameraDistance, aim).y;
        top = Mathf.Max(farEdge, farHeads);
    }

    // Screen position (-1 to 1 on each axis) of a point given relative to the board surface,
    // seen from behind the Warrior side. The board is symmetric, so this works for any side.
    private Vector2 Project(Vector3 point, float cameraDistance, float aim)
    {
        float pitchRadians = pitch * Mathf.Deg2Rad;
        Vector3 forward = new Vector3(0f, -Mathf.Sin(pitchRadians), Mathf.Cos(pitchRadians));
        Vector3 up = new Vector3(0f, Mathf.Cos(pitchRadians), Mathf.Sin(pitchRadians));
        Vector3 cameraPosition = new Vector3(0f, 0f, aim) - forward * cameraDistance;

        Vector3 offset = point - cameraPosition;
        float depth = Mathf.Max(Vector3.Dot(offset, forward), 0.01f);
        float tanHalfFov = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        return new Vector2(
            offset.x / (depth * tanHalfFov * cam.aspect),
            Vector3.Dot(offset, up) / (depth * tanHalfFov));
    }

    private static float BoardHalfSize()
    {
        return CheckersBoardLayout.BoardSize * CheckersBoardLayout.SquareSize * 0.5f +
            CheckersBoardLayout.BorderWidth;
    }
}
