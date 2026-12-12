using UnityEngine;

// Where things sit on the 3D checkers board. Positions are local to the "Checkers Board" object.
// The board lies flat on the XZ plane, centred on the board object. Each square is 1 unit.
// Rows and columns go 0-7. Row 0 is Warrior's back row (towards -Z),
// row 7 is Fallen Angel's back row (towards +Z).
public static class CheckersBoardLayout
{
    public const int BoardSize = 8;
    public const float SquareSize = 1f;
    public const float BorderWidth = 0.6f;
    public const float BaseHeight = 0.4f;
    public const float SquareHeight = 0.1f;

    private const float Middle = (BoardSize - 1) * 0.5f;

    // Height of the top of the squares, where pieces stand.
    public static float SurfaceY => BaseHeight + SquareHeight;

    // Centre of a square's top face.
    public static Vector3 GetSquareCenter(int row, int column)
    {
        return new Vector3(
            (column - Middle) * SquareSize,
            SurfaceY,
            (row - Middle) * SquareSize);
    }

    public static Vector3 BoardCenter => new Vector3(0f, SurfaceY, 0f);

    // Which way the camera looks from (degrees around the board) to sit behind this team.
    // 0 = behind Warrior (looking towards +Z), 180 = behind Fallen Angel.
    public static float CameraYawFor(CheckersTeam team)
    {
        return team == CheckersTeam.FallenAngel ? 180f : 0f;
    }
}
