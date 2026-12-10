using System.IO;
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

        Sprite redToken = CreateTokenSprite(
            $"{AssetFolder}/CheckersTokenRed.png",
            new Color32(205, 59, 70, 255));
        Sprite ivoryToken = CreateTokenSprite(
            $"{AssetFolder}/CheckersTokenIvory.png",
            new Color32(232, 224, 199, 255));
        if (redToken == null || ivoryToken == null)
        {
            Object.DestroyImmediate(board);
            Debug.LogError("Could not create the Checkers piece sprites.");
            return;
        }

        float boardCenterOffset = -((BoardSize + FrameSize * 2 - 1) * TileHalfHeight +
            TileHalfHeight) * TileScale;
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

                bool isRed = row < 3;
                Sprite token = isRed ? redToken : ivoryToken;
                int boardRow = row + FrameSize;
                int boardColumn = column + FrameSize;
                Vector3 tilePosition = GetTilePosition(
                    boardRow,
                    boardColumn,
                    boardCenterOffset);
                Vector3 piecePosition = new Vector3(
                    tilePosition.x,
                    tilePosition.y + TileHalfHeight * TileScale,
                    -0.1f);

                CreatePiece(pieces.transform, token, piecePosition, pieceCount++, isRed);
            }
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

    private static Vector3 GetTilePosition(int row, int column, float boardCenterOffset)
    {
        return new Vector3(
            (column - row) * TileHalfWidth * TileScale,
            (column + row) * TileHalfHeight * TileScale + boardCenterOffset,
            0f);
    }

    private static void CreatePiece(
        Transform parent,
        Sprite sprite,
        Vector3 position,
        int index,
        bool isRed)
    {
        GameObject shadow = new GameObject($"Piece Shadow {index + 1}");
        shadow.transform.SetParent(parent, false);
        shadow.transform.localPosition = position + new Vector3(0f, -0.035f, 0.02f);
        shadow.transform.localScale = Vector3.one * 0.45f;
        SpriteRenderer shadowRenderer = shadow.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = sprite;
        shadowRenderer.color = new Color(0f, 0f, 0f, 0.38f);
        shadowRenderer.sortingOrder = 99;

        GameObject piece = new GameObject(isRed
            ? $"Red Checker {index + 1}"
            : $"Ivory Checker {index + 1}");
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = position;
        piece.transform.localScale = Vector3.one * 0.45f;
        SpriteRenderer pieceRenderer = piece.AddComponent<SpriteRenderer>();
        pieceRenderer.sprite = sprite;
        pieceRenderer.sortingOrder = 100;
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
