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
    private const string MaterialFolder = AssetFolder + "/Materials";

    private const int BoardSize = CheckersBoardLayout.BoardSize;
    private const string TextFontPath = "Assets/Fonts/Cooper Black Regular.ttf";

    private const string WarriorIdleClipPath = "Assets/Animation/Sprites/Warrior1Idle.anim";
    private const string FallenAngelIdleClipPath = "Assets/Animation/Sprites/FallenAngel1S.anim";
    // Kings turn into the team's second character.
    private const string WarriorKingClipPath = "Assets/Animation/Sprites/Warrior2IdleS.anim";
    private const string FallenAngelKingClipPath = "Assets/Animation/Sprites/FallenAngel2S.anim";
    // Played when a piece captures.
    private const string WarriorAttackClipPath = "Assets/Animation/Sprites/Warrior1AttackS.anim";
    private const string FallenAngelAttackClipPath = "Assets/Animation/Sprites/FallenAngel1KickS.anim";
    private const string WarriorKingAttackClipPath = "Assets/Animation/Sprites/Warrior2Attack.anim";
    private const string FallenAngelKingAttackClipPath = "Assets/Animation/Sprites/FallenAngel2SlashS.anim";
    private const string ShadowSpritePath = AssetFolder + "/CheckersTokenIvory.png";

    // Black and white squares, like a normal board.
    private static readonly Color DarkSquareColor = new Color(0.08f, 0.08f, 0.08f, 1f);
    private static readonly Color LightSquareColor = new Color(0.92f, 0.92f, 0.9f, 1f);
    private static readonly Color FrameColor = new Color32(72, 52, 104, 255);

    // World-space height of a character sprite (the whole image, padding included).
    private const float PieceHeight = 1.5f;
    // How far the sprite's centre sits above the square, as a fraction of PieceHeight,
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

        Camera camera = Object.FindFirstObjectByType<Camera>();
        if (camera == null)
        {
            Debug.LogError("The Checkers scene needs a camera.");
            return;
        }

        GameObject existingBoard = GameObject.Find("Checkers Board");
        if (existingBoard != null)
        {
            Object.DestroyImmediate(existingBoard);
        }

        GameObject board = new GameObject("Checkers Board");
        GameObject squares = new GameObject("Board Squares");
        GameObject pieces = new GameObject("Starting Pieces");
        squares.transform.SetParent(board.transform, false);
        pieces.transform.SetParent(board.transform, false);

        Material darkMaterial = GetOrCreateMaterial("Checkers Dark Square", DarkSquareColor);
        Material lightMaterial = GetOrCreateMaterial("Checkers Light Square", LightSquareColor);
        Material frameMaterial = GetOrCreateMaterial("Checkers Frame", FrameColor);

        // The base slab, including the border round the squares.
        float boardWidth = BoardSize * CheckersBoardLayout.SquareSize +
            CheckersBoardLayout.BorderWidth * 2f;
        GameObject frame = CreateBlock(
            "Board Frame",
            board.transform,
            new Vector3(0f, CheckersBoardLayout.BaseHeight * 0.5f, 0f),
            new Vector3(boardWidth, CheckersBoardLayout.BaseHeight, boardWidth),
            frameMaterial);
        frame.transform.SetAsFirstSibling();

        for (int row = 0; row < BoardSize; row++)
        {
            for (int column = 0; column < BoardSize; column++)
            {
                // Dark squares are the playable ones, with a dark square in each player's
                // bottom-left corner, like a real board.
                bool isDark = ((row + column) & 1) == 0;
                Vector3 top = CheckersBoardLayout.GetSquareCenter(row, column);
                CreateBlock(
                    $"Square {(char)('A' + column)}{row + 1}",
                    squares.transform,
                    top - new Vector3(0f, CheckersBoardLayout.SquareHeight * 0.5f, 0f),
                    new Vector3(
                        CheckersBoardLayout.SquareSize,
                        CheckersBoardLayout.SquareHeight,
                        CheckersBoardLayout.SquareSize),
                    isDark ? darkMaterial : lightMaterial);
            }
        }

        int pieceCount = PlacePieces(pieces.transform);
        if (pieceCount < 0)
        {
            Object.DestroyImmediate(board);
            return;
        }

        camera.orthographic = false;
        camera.fieldOfView = 40f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100f;
        camera.backgroundColor = new Color32(21, 24, 39, 255);
        camera.clearFlags = CameraClearFlags.SolidColor;
        SetUpTurns(board, camera);

        // Put the camera where the opening swing starts (Warrior side); in Play mode it
        // swings round behind Fallen Angel, who moves first.
        Quaternion cameraRotation = Quaternion.Euler(52f, 0f, 0f);
        Vector3 lookAt = CheckersBoardLayout.BoardCenter + new Vector3(0f, 0f, -1.6f);
        camera.transform.SetPositionAndRotation(
            lookAt - cameraRotation * Vector3.forward * 13.5f,
            cameraRotation);

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Built the 3D Checkers board with {pieceCount} pieces.");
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

        Camera camera = Object.FindFirstObjectByType<Camera>();
        if (camera != null)
        {
            SetUpTurns(board, camera);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Placed {pieceCount} Checkers pieces (Warrior1 vs FallenAngel1).");
    }

    // Adds the turn manager to the board and the orbiting controller to the camera.
    private static void SetUpTurns(GameObject board, Camera camera)
    {
        CheckersTurnManager turnManager = board.GetComponent<CheckersTurnManager>();
        if (turnManager == null)
        {
            turnManager = board.AddComponent<CheckersTurnManager>();
        }

        CheckersGame game = board.GetComponent<CheckersGame>();
        if (game == null)
        {
            game = board.AddComponent<CheckersGame>();
        }

        var serializedGame = new SerializedObject(game);
        serializedGame.FindProperty("textFont").objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<Font>(TextFontPath);
        serializedGame.ApplyModifiedPropertiesWithoutUndo();

        CheckersCameraController cameraController =
            camera.GetComponent<CheckersCameraController>();
        if (cameraController == null)
        {
            cameraController = camera.gameObject.AddComponent<CheckersCameraController>();
        }

        var serialized = new SerializedObject(cameraController);
        serialized.FindProperty("turnManager").objectReferenceValue = turnManager;
        serialized.FindProperty("board").objectReferenceValue = board.transform;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject CreateBlock(
        string name,
        Transform parent,
        Vector3 localCenter,
        Vector3 size,
        Material material)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.localPosition = localCenter;
        block.transform.localScale = size;
        block.GetComponent<MeshRenderer>().sharedMaterial = material;
        return block;
    }

    private static Material GetOrCreateMaterial(string name, Color color)
    {
        Directory.CreateDirectory(MaterialFolder);
        string path = $"{MaterialFolder}/{name}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.color = color;
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }

        if (material.HasProperty("_Smoothness"))
        {
            material.SetFloat("_Smoothness", 0.2f);
        }

        EditorUtility.SetDirty(material);
        return material;
    }

    // Returns the number of pieces placed, or -1 if the sprites couldn't be loaded.
    private static int PlacePieces(Transform parent)
    {
        Sprite[] warriorFrames = LoadClipSprites(WarriorIdleClipPath, out float warriorFps);
        Sprite[] angelFrames = LoadClipSprites(FallenAngelIdleClipPath, out float angelFps);
        Sprite[] warriorKingFrames = LoadClipSprites(WarriorKingClipPath, out float warriorKingFps);
        Sprite[] angelKingFrames = LoadClipSprites(FallenAngelKingClipPath, out float angelKingFps);
        if (warriorKingFrames.Length == 0 || angelKingFrames.Length == 0)
        {
            Debug.LogWarning("Could not load the Warrior2 / FallenAngel2 king sprites; kings will be tinted gold instead.");
        }

        Sprite[] warriorAttack = LoadClipSprites(WarriorAttackClipPath, out float warriorAttackFps);
        Sprite[] angelAttack = LoadClipSprites(FallenAngelAttackClipPath, out float angelAttackFps);
        Sprite[] warriorKingAttack = LoadClipSprites(WarriorKingAttackClipPath, out float warriorKingAttackFps);
        Sprite[] angelKingAttack = LoadClipSprites(FallenAngelKingAttackClipPath, out float angelKingAttackFps);
        if (warriorAttack.Length == 0 || angelAttack.Length == 0 ||
            warriorKingAttack.Length == 0 || angelKingAttack.Length == 0)
        {
            Debug.LogWarning("Could not load some attack animations; those pieces will capture without one.");
        }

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

                // Warrior1 starts on rows 1-3, FallenAngel1 on rows 6-8.
                bool isWarrior = row < 3;
                CreatePiece(
                    parent,
                    isWarrior ? CheckersTeam.Warrior : CheckersTeam.FallenAngel,
                    isWarrior ? warriorFrames : angelFrames,
                    isWarrior ? warriorFps : angelFps,
                    isWarrior ? warriorKingFrames : angelKingFrames,
                    isWarrior ? warriorKingFps : angelKingFps,
                    isWarrior ? warriorAttack : angelAttack,
                    isWarrior ? warriorAttackFps : angelAttackFps,
                    isWarrior ? warriorKingAttack : angelKingAttack,
                    isWarrior ? warriorKingAttackFps : angelKingAttackFps,
                    shadowSprite,
                    CheckersBoardLayout.GetSquareCenter(row, column),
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

    private static void CreatePiece(
        Transform parent,
        CheckersTeam team,
        Sprite[] frames,
        float framesPerSecond,
        Sprite[] kingFrames,
        float kingFramesPerSecond,
        Sprite[] attackFrames,
        float attackFramesPerSecond,
        Sprite[] kingAttackFrames,
        float kingAttackFramesPerSecond,
        Sprite shadowSprite,
        Vector3 squareCenter,
        int row,
        int column,
        int number)
    {
        string teamName = team == CheckersTeam.Warrior ? "Warrior" : "Fallen Angel";

        GameObject piece = new GameObject($"{teamName} Piece {number}");
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = squareCenter;

        if (shadowSprite != null)
        {
            // A soft dark circle lying flat on the square.
            GameObject shadow = new GameObject("Shadow");
            shadow.transform.SetParent(piece.transform, false);
            shadow.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadow.transform.localScale = Vector3.one * 0.7f;
            SpriteRenderer shadowRenderer = shadow.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = shadowSprite;
            shadowRenderer.color = new Color(0f, 0f, 0f, 0.4f);
            shadowRenderer.sortingOrder = -1;
        }

        // The character stands upright; CheckersPiece turns it to face the camera.
        GameObject bodyObject = new GameObject("Body");
        bodyObject.transform.SetParent(piece.transform, false);
        bodyObject.transform.localPosition = new Vector3(0f, PieceHeight * PieceLift, 0f);
        float spriteHeight = frames[0].bounds.size.y;
        bodyObject.transform.localScale = Vector3.one * (PieceHeight / spriteHeight);
        SpriteRenderer body = bodyObject.AddComponent<SpriteRenderer>();
        body.sprite = frames[0];

        CheckersPiece checkersPiece = piece.AddComponent<CheckersPiece>();
        checkersPiece.Configure(
            team, row, column, body, frames, framesPerSecond, kingFrames, kingFramesPerSecond,
            attackFrames, attackFramesPerSecond, kingAttackFrames, kingAttackFramesPerSecond);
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
