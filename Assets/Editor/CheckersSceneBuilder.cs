using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CheckersSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/Checkers.unity";
    private const string AssetFolder = "Assets/Checkers";
    private const string LightTilePath =
        "Assets/2D_Blocks_DevilsWorkShop_v04-1/Prefabs/isometric_0001.prefab";
    private const string DarkTilePath =
        "Assets/2D_Blocks_DevilsWorkShop_v04-1/Prefabs/isometric_0050.prefab";

    private const int BoardSize = 8;
    private const int FrameSize = 1;
    private const float TileScale = 0.1f;
    private const float TileHalfWidth = 4.32f;
    private const float TileHalfHeight = 2.48f;

    private const string WarriorIdleClipPath = "Assets/Animation/Sprites/Warrior1Idle.anim";
    private const string FallenAngelIdleClipPath = "Assets/Animation/Sprites/FallenAngel1S.anim";
    private const string ShadowSpritePath = AssetFolder + "/CheckersTokenIvory.png";

    // World-space height of a character sprite (the whole image, padding included).
    private const float PieceHeight = 1.1f;
    // How far the sprite's centre sits above the tile centre, as a fraction of PieceHeight,
    // so the character's feet land on the square.
    private const float PieceLift = 0.3f;

    [MenuItem("Tools/Board Games/Build Checkers Scene")]
    private static void BuildScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            Debug.LogError($"Open '{ScenePath}' before building the Checkers scene.");
            return;
        }

        GameObject lightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LightTilePath);
        GameObject darkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DarkTilePath);
        if (lightPrefab == null || darkPrefab == null)
        {
            Debug.LogError("Could not load the 2D Blocks tile prefabs for the Checkers board.");
            return;
        }

        GameObject existingBoard = GameObject.Find("Checkers Board");
        if (existingBoard != null)
        {
            Object.DestroyImmediate(existingBoard);
        }

        GameObject board = new GameObject("Checkers Board");
        GameObject tiles = new GameObject("Board Tiles");
        GameObject pieces = new GameObject("Starting Pieces");
        tiles.transform.SetParent(board.transform);
        pieces.transform.SetParent(board.transform);

        float boardCenterOffset = GetBoardCenterOffset();
        int tileCount = BoardSize + FrameSize * 2;

        for (int row = 0; row < tileCount; row++)
        {
            for (int column = 0; column < tileCount; column++)
            {
                bool isPlayableBoardSquare =
                    row >= FrameSize && row < FrameSize + BoardSize &&
                    column >= FrameSize && column < FrameSize + BoardSize;

                GameObject prefab = darkPrefab;
                if (isPlayableBoardSquare &&
                    ((row + column) & 1) != 0)
                {
                    prefab = lightPrefab;
                }

                GameObject tile = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                tile.name = isPlayableBoardSquare
                    ? $"Square {column - FrameSize + 1}-{row - FrameSize + 1}"
                    : $"Frame {column}-{row}";
                tile.transform.SetParent(tiles.transform, false);
                tile.transform.localScale = Vector3.one * TileScale;
                tile.transform.localPosition = GetTilePosition(row, column, boardCenterOffset);

                SpriteRenderer spriteRenderer = tile.GetComponent<SpriteRenderer>();
                if (spriteRenderer != null)
                {
                    spriteRenderer.sortingOrder = 20 - row - column;
                }
            }
        }

        int pieceCount = PlacePieces(pieces.transform);
        if (pieceCount < 0)
        {
            Object.DestroyImmediate(board);
            return;
        }

        Camera camera = Object.FindFirstObjectByType<Camera>();
        if (camera == null)
        {
            Debug.LogError("The Checkers scene needs a camera.");
            Object.DestroyImmediate(board);
            return;
        }

        camera.orthographic = true;
        camera.orthographicSize = 4f;
        camera.transform.SetPositionAndRotation(
            new Vector3(0f, -0.5f, -15f),
            Quaternion.identity);
        camera.backgroundColor = new Color32(21, 24, 39, 255);
        camera.clearFlags = CameraClearFlags.SolidColor;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Built the Checkers board with {tileCount * tileCount} block tiles and {pieceCount} pieces.");
    }

    [MenuItem("Tools/Board Games/Place Checkers Pieces")]
    private static void RebuildPieces()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            Debug.LogError($"Open '{ScenePath}' before placing the Checkers pieces.");
            return;
        }

        GameObject board = GameObject.Find("Checkers Board");
        if (board == null)
        {
            Debug.LogError("No 'Checkers Board' in the scene. Run Tools/Board Games/Build Checkers Scene first.");
            return;
        }

        Transform oldPieces = board.transform.Find("Starting Pieces");
        if (oldPieces != null)
        {
            Object.DestroyImmediate(oldPieces.gameObject);
        }

        GameObject pieces = new GameObject("Starting Pieces");
        pieces.transform.SetParent(board.transform, false);

        int pieceCount = PlacePieces(pieces.transform);
        if (pieceCount < 0)
        {
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Placed {pieceCount} Checkers pieces (Warrior1 vs FallenAngel1).");
    }

    // Returns the number of pieces placed, or -1 if the sprites couldn't be loaded.
    private static int PlacePieces(Transform parent)
    {
        Sprite[] warriorFrames = LoadClipSprites(WarriorIdleClipPath, out float warriorFps);
        Sprite[] angelFrames = LoadClipSprites(FallenAngelIdleClipPath, out float angelFps);
        if (warriorFrames.Length == 0 || angelFrames.Length == 0)
        {
            Debug.LogError("Could not load the Warrior1 / FallenAngel1 idle sprites for the Checkers pieces.");
            return -1;
        }

        Sprite shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShadowSpritePath);
        if (shadowSprite == null)
        {
            shadowSprite = CreateTokenSprite(ShadowSpritePath, new Color32(232, 224, 199, 255));
        }

        float boardCenterOffset = GetBoardCenterOffset();
        int pieceCount = 0;
        for (int row = 0; row < BoardSize; row++)
        {
            for (int column = 0; column < BoardSize; column++)
            {
                if (((row + column) & 1) != 0 ||
                    (row >= 3 && row <= 4))
                {
                    continue;
                }

                // Player 1 (Warrior1) starts on the near rows, player 2 (FallenAngel1) on the far rows.
                bool isWarrior = row < 3;
                Vector3 tilePosition = GetTilePosition(
                    row + FrameSize,
                    column + FrameSize,
                    boardCenterOffset);
                Vector3 squareCenter = new Vector3(
                    tilePosition.x,
                    tilePosition.y + TileHalfHeight * TileScale,
                    -0.1f);

                CreatePiece(
                    parent,
                    isWarrior ? CheckersTeam.Warrior : CheckersTeam.FallenAngel,
                    isWarrior ? warriorFrames : angelFrames,
                    isWarrior ? warriorFps : angelFps,
                    shadowSprite,
                    squareCenter,
                    row,
                    column,
                    ++pieceCount);
            }
        }

        return pieceCount;
    }

    private static Sprite[] LoadClipSprites(string clipPath, out float framesPerSecond)
    {
        framesPerSecond = 12f;
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null)
        {
            return new Sprite[0];
        }

        foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
        {
            if (binding.propertyName != "m_Sprite")
            {
                continue;
            }

            ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            Sprite[] frames = keys.Select(key => key.value as Sprite).Where(s => s != null).ToArray();
            if (frames.Length > 0 && clip.length > 0f)
            {
                framesPerSecond = frames.Length / clip.length;
            }

            return frames;
        }

        return new Sprite[0];
    }

    private static float GetBoardCenterOffset()
    {
        return -((BoardSize + FrameSize * 2 - 1) * TileHalfHeight +
            TileHalfHeight) * TileScale;
    }

    private static Vector3 GetTilePosition(int row, int column, float boardCenterOffset)
    {
        return new Vector3(
            (column - row) * TileHalfWidth * TileScale,
            (column + row) * TileHalfHeight * TileScale + boardCenterOffset,
            0f);
    }

    private static void CreatePiece(
        Transform parent,
        CheckersTeam team,
        Sprite[] frames,
        float framesPerSecond,
        Sprite shadowSprite,
        Vector3 squareCenter,
        int row,
        int column,
        int number)
    {
        string teamName = team == CheckersTeam.Warrior ? "Warrior" : "Fallen Angel";
        // Squares further up the screen are further away, so they draw behind nearer ones.
        int sortingOrder = 1000 - (row + column) * 10;

        GameObject piece = new GameObject($"{teamName} Piece {number}");
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = squareCenter;

        if (shadowSprite != null)
        {
            GameObject shadow = new GameObject("Shadow");
            shadow.transform.SetParent(piece.transform, false);
            shadow.transform.localPosition = new Vector3(0f, -0.02f, 0.01f);
            shadow.transform.localScale = new Vector3(0.45f, 0.24f, 1f);
            SpriteRenderer shadowRenderer = shadow.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = shadowSprite;
            shadowRenderer.color = new Color(0f, 0f, 0f, 0.35f);
            shadowRenderer.sortingOrder = sortingOrder - 1;
        }

        GameObject bodyObject = new GameObject("Body");
        bodyObject.transform.SetParent(piece.transform, false);
        bodyObject.transform.localPosition = new Vector3(0f, PieceHeight * PieceLift, 0f);
        float spriteHeight = frames[0].bounds.size.y;
        bodyObject.transform.localScale = Vector3.one * (PieceHeight / spriteHeight);
        SpriteRenderer body = bodyObject.AddComponent<SpriteRenderer>();
        body.sprite = frames[0];
        body.sortingOrder = sortingOrder;

        CheckersPiece checkersPiece = piece.AddComponent<CheckersPiece>();
        checkersPiece.Configure(team, row, column, body, frames, framesPerSecond);
    }

    private static Sprite CreateTokenSprite(string assetPath, Color32 faceColor)
    {
        Directory.CreateDirectory(AssetFolder);

        const int textureSize = 256;
        const float outerRadius = 122f;
        const float faceRadius = 96f;
        var texture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false);
        texture.name = Path.GetFileNameWithoutExtension(assetPath);

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float dx = x - (textureSize - 1) * 0.5f;
                float dy = y - (textureSize - 1) * 0.5f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01(outerRadius + 0.5f - distance);
                if (alpha <= 0f)
                {
                    texture.SetPixel(x, y, Color.clear);
                    continue;
                }

                float verticalLight = Mathf.Clamp01((dy / outerRadius + 1f) * 0.5f);
                Color color;
                if (distance > faceRadius)
                {
                    color = Color.Lerp(
                        new Color32(150, 100, 37, 255),
                        new Color32(246, 207, 111, 255),
                        verticalLight);
                }
                else
                {
                    float faceLight = Mathf.Lerp(0.76f, 1.12f, verticalLight);
                    color = new Color(
                        faceColor.r / 255f * faceLight,
                        faceColor.g / 255f * faceLight,
                        faceColor.b / 255f * faceLight,
                        1f);

                    float highlightX = (dx + 30f) / 22f;
                    float highlightY = (dy - 37f) / 14f;
                    float highlight = Mathf.Clamp01(1f - (highlightX * highlightX +
                        highlightY * highlightY));
                    color = Color.Lerp(color, new Color(1f, 1f, 1f, 1f), highlight * 0.18f);
                }

                color.a = alpha;
                texture.SetPixel(x, y, color);
            }
        }

        texture.Apply();
        File.WriteAllBytes(assetPath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.Refresh();
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            return null;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = textureSize;
        importer.alphaIsTransparency = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }
}
