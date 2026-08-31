using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.UI;

public class SandManager : MonoBehaviour
{
    [Header("UI & References")]
    public TMP_Text scoreText;
    public TMP_Text gameOverText;
    public TMP_Text comboText;
    public TMP_Text LineClearedText;
    public TMP_Text highScoreText;
    public Image startPanel;
    public RawImage targetImage;
    public ComboUI Combo;            // Unity-side script for combo logic
    public Grid grid;
    public AudioManager AudioManager;
    public Dictionary<string, int[,]> _SHAPES = TETRIS_SHAPES.Shapes;
    public GameObject datasenderUI;
    // public Leaderboard Leaderboard; // Removed as per request

    [Header("Timers & Intervals")]
    public float moveTimer = 0f;
    public float moveDelay = 0.1f;
    public float sandFallAudioTime = 0.02f;
    public float lineClearCheckTime = 0.5f;
    public float textureUpdateTimer = 0f;
    public float textureUpdateInterval = 1f / 30f; // ~60 FPS update
    public float startTimer = -1f;
    public float blockSpeedTimer = 0f;
    public float lineClearCheckTimer = 0f;
    public float lineClearTimer = 1f;
    public float blinkAnimTimer = 0f;
    public float sandFallAudioTimer = 0f;
    //public float comboTimer = 0f;

    [Header("Gameplay Stats")]
    public int score = 0;
    //public int combo = 0;
    public int maxCombo = 0;
    public int totalCombos = 0;
    public int LineCleared = 0; // Tracks lines cleared count
    public float comboTime = 15f;
    public int gravityInverse = -12;
    public bool gameOver = false;
    public bool start = false;
    public bool nearGameOver = false;
    private int highScore;
    private const string HIGH_SCORE_KEY = "HIGH_SCORE";

    [Header("Grid Configuration")]
    public int width = 86;
    public int height = 150;
    public int cellPixelSize = 4;
    public int BLOCK_SIZE = 7;
    public int blockSpawnHeight = 5;
    public float gameoverLinePercentage = .82f;
    public int gameOverLine = 115;
    public int touchSpeed = 5;
    public int breakPerFrame = 45;

    [Header("Internal State")]
    public Block currentBlock = null;
    public int noOfBlocks = 0;
    public float blockSpeedInverse = 0.05f;
    public int globalCellVisitID = 0;
    public bool recheckStability = false;
    public bool clearLine = false;
    public float lineClearTime = 0.1f;
    public int skippedFrames = 0;
    public int[] maxYatX;
    public int targetGridX;

    [Header("Texture & Data")]
    public Texture2D texture;
    Color32[] pixelData;
    public List<Sand> cachedBreakableCells = new List<Sand>();
    List<string> tetrisShapeKeys = new List<string> {
        "a", "b", "c", "d", "e", "f", "g", "h", "i", "j", "k", "l", "m", "n", "o", "p", "q", "r", "s", "t", "u", "V"
    };

    [Header("Color Palette")]
    // RGB Values synced from your colorRGB lookup
    public Color yellowColor = new Color(0.92f, 0.82f, 0.35f, 1f); // [235, 210, 90]
    public Color redColor = new Color(0.78f, 0.24f, 0.20f, 1f);    // [200, 60, 50]
    public Color blueColor = new Color(0.24f, 0.43f, 0.78f, 1f);   // [60, 110, 200]
    public Color greenColor = new Color(0.27f, 0.70f, 0.39f, 1f);  // [70, 180, 100]
    public Color backgroundColor = new Color(0.27f, 0.70f, 0.39f, 1f);  // [70, 180, 100]


    #region UNITY INIT


    private void Awake()
    {
        CalculateGridSize();

        // ---- Grid ----
        grid = new Grid(width, height);
        maxYatX = new int[width];

        //if (Leaderboard == null)
        //    Debug.Log("ERROR: LeaderboardComponent not found on object");
        //else
        //    Debug.Log("Leaderboard ready");

        // ---- UI Setup ----
        if (gameOverText != null)
            gameOverText.enabled = false;

        if (comboText != null)
            comboText.enabled = false;

        if (LineClearedText != null)
            LineClearedText.enabled = false;

        // ---- Create Texture ----
        texture = new Texture2D(width, height, TextureFormat.RGBA32, false);

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        pixelData = new Color32[width * height];

        // ---- Assign Texture to UI ----
        if (targetImage != null)
        {
            targetImage.texture = texture;
        }
        else
        {
            Debug.Log("ERROR: Target Image is EMPTY!");
        }
    }

    void Start()
    {
        highScore = PlayerPrefs.GetInt(HIGH_SCORE_KEY, 0);

        highScoreText.text = $"High Score - {highScore}";
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        HandleInput();

        // ---- Start Delay Logic ----
        if (startTimer >= 0f)
            startTimer += dt;

        if (startTimer > 0f)
        {
            startTimer = -1f;
            start = true;

            if (startPanel != null)
                Destroy(startPanel.gameObject);

            Debug.Log("Game Started!");
            SpawnTetrisBlock();
        }

        // Stop update if game not active
        if (gameOver || !start)
            return;

        // ---- Timers ----
        blockSpeedTimer -= dt;
        lineClearCheckTimer -= dt;
        sandFallAudioTimer -= dt;
        textureUpdateTimer -= dt;

        // ---- Block Falling ----
        if (blockSpeedTimer <= 0f)
        {
            blockSpeedTimer = blockSpeedInverse;
            UpdateBlockMovement();
        }

        // ---- Line Detection ----
        if (lineClearCheckTimer <= 0f)
        {
            lineClearCheckTimer = lineClearCheckTime;
            CheckLineClear();
        }

        // ---- Line Clear Trigger ----
        if (clearLine)
        {
            lineClearTimer -= dt;

            if (lineClearTimer <= 0f)
            {
                lineClearTimer = lineClearTime;
                ClearLine();
                clearLine = false;
            }
        }

        // ---- Texture Update ----
        if (textureUpdateTimer <= 0f)
        {
            textureUpdateTimer = textureUpdateInterval;
            DrawGridToTexture();
        }

        // ---- Touch / Horizontal Control ----
        if (Input.GetMouseButton(0))
        {
            UpdateTargetTouchMovement();
        }

        // ---- Sand Gravity ----
        UpdateSandGravity(grid, 4);

        // ---- Combo Timer ----
        if (Combo.comboTimer > 0f)
            Combo.comboTimer -= dt;

        // ---- Clear Animation ----
        ClearAnimation();
        Combo.UpdateComboAnimation();
        Combo.UpdateComboLineUI();

        // ---- Near Game Over Blink ----
        if (nearGameOver)
        {
            blinkAnimTimer += dt;

            if (blinkAnimTimer > 5f)
            {
                nearGameOver = false;
                blinkAnimTimer = 0f;
            }
        }
    }

    void CalculateGridSize()
    {
        //float screenWidth = Screen.width;
        //float screenHeight = Screen.height;

        ////cellPixelSize = 4; // your desired pixel size

        //width = Mathf.FloorToInt(screenWidth / cellPixelSize);
        //height = Mathf.FloorToInt(screenHeight / cellPixelSize);

        //gameOverLine = Mathf.FloorToInt(height * gameoverLinePercentage);


        float baseWidth = width;
        float baseHeight = height;
        float baseCellSize = cellPixelSize;

        // Current device resolution
        float screenWidth = Screen.width;
        float screenHeight = Screen.height;

        // Calculate scale relative to design resolution
        float scaleX = screenWidth / baseWidth;
        float scaleY = screenHeight / baseHeight;

        // Use the smaller scale to maintain aspect ratio
        float scale = Mathf.Min(scaleX, scaleY);

        // Scale cell size
        cellPixelSize = (int)(baseCellSize * scale);

        // Calculate grid size
        width = Mathf.FloorToInt(screenWidth / cellPixelSize);
        height = Mathf.FloorToInt(screenHeight / cellPixelSize);

        gameOverLine = Mathf.FloorToInt(height * gameoverLinePercentage);
    }

    #endregion
    public void DrawGridToTexture()
    {
        if (texture == null)
            return;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Sand cell = grid.cells[x][y];

                if (cell.y != gameOverLine && !cell.textureRedraw)
                    continue;

                cell.textureRedraw = false;

                int index = y * width + x;

                if (cell.value == 1 || cell.y == gameOverLine)
                {
                    Color selectedColor = yellowColor;

                    switch (cell.color)
                    {
                        case CellColor.Red:
                            selectedColor = redColor;
                            break;

                        case CellColor.Blue:
                            selectedColor = blueColor;
                            break;

                        case CellColor.Green:
                            selectedColor = greenColor;
                            break;
                    }

                    // ---- Game Over Line Pulse ----
                    if (cell.y == gameOverLine)
                    {
                        float pulse = 0.2f * Mathf.Sin(Time.time * 6f);
                        selectedColor *= (1f + pulse);
                    }

                    // ---- Alpha ----
                    float alpha = nearGameOver ? 1f : 0.5f;
                    //selectedColor.a = alpha;

                    pixelData[index] = (Color32)selectedColor;

                    //Debug.Log($"Drawing... {selectedColor}");
                }
                else
                {
                    //Debug.LogWarning($"Removing {}");
                    pixelData[index] = backgroundColor;
                }
            }
        }

        texture.SetPixels32(pixelData);
        texture.Apply(false);
    }

    #region INPUT

    float AfterGameOver = 0f;
    void HandleInput()
    {
        if (Input.GetMouseButtonUp(0) && gameOver)
        {
            AfterGameOver = 1f;
        }
        if (Input.GetMouseButton(0))
        {
            if (!start)
            {
                startTimer = 0.01f;
            }
            if (gameOver && AfterGameOver == 1)
            {
                //SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            if (currentBlock == null) return;

            float normalizedX = Input.mousePosition.x / Screen.width;
            targetGridX = Mathf.FloorToInt(normalizedX * width);

            if (currentBlock.iterator < targetGridX)
                MoveBlockHorizontal(1);
            else if (currentBlock.iterator > targetGridX)
                MoveBlockHorizontal(-1);
        }
    }

    #endregion

    #region BLOCK LOGIC

    public void SpawnTetrisBlock()
    {
        int id = noOfBlocks++;

        // Random shape
        string randomKey = tetrisShapeKeys[UnityEngine.Random.Range(0, tetrisShapeKeys.Count)];
        int[,] shapeData = _SHAPES[randomKey];

        // Random color
        CellColor[] possibleColors =
        {
            CellColor.Yellow,
            CellColor.Red,
            CellColor.Blue,
            CellColor.Green
        };

        CellColor randomColor =
            possibleColors[Random.Range(0, possibleColors.Length)];


        int[,] matrix = shapeData;

        int matrixRows = matrix.GetLength(0);
        int matrixCols = matrix.GetLength(1);

        // Calculate size in grid units
        int shapeWidthPx = matrixCols * BLOCK_SIZE;
        int shapeHeightPx = matrixRows * BLOCK_SIZE;

        // Center spawn
        int startX = Mathf.FloorToInt(width / 2f) - Mathf.FloorToInt(shapeWidthPx / 2f);
        int startY = height - blockSpawnHeight;

        Block block = new Block(id, shapeData);

        // Loop matrix
        for (int row = 0; row < matrixRows; row++)
        {
            for (int col = 0; col < matrixCols; col++)
            {
                if (matrix[row, col] == 1)
                {
                    // Fill BLOCK_SIZE x BLOCK_SIZE sand chunk
                    for (int bx = 0; bx < BLOCK_SIZE; bx++)
                    {
                        for (int by = 0; by < BLOCK_SIZE; by++)
                        {
                            int gridX = startX + (col * BLOCK_SIZE) + bx;
                            int gridY = startY - (row * BLOCK_SIZE) - by;

                            if (gridX >= 0 && gridX < width &&
                                gridY >= 0 && gridY < height)
                            {
                                Sand cell = grid.cells[gridX][gridY];

                                cell.value = 1;
                                cell.color = randomColor;
                                cell.rigid = true;
                                cell.blockID = id;
                                cell.textureRedraw = true;

                                block.cells.Add(cell);

                                // Track highest Y per column
                                if (!block.xthTop.ContainsKey(gridX))
                                {
                                    block.xthTop[gridX] = gridY;
                                }
                                else
                                {
                                    int existingY = block.xthTop[gridX];
                                    if (gridY > existingY)
                                        block.xthTop[gridX] = gridY;
                                }
                            }
                        }
                    }
                }
            }
        }

        //Debug.Log("Spawned Block ID: " + id + " with " + block.cells.Count + " cells.");

        currentBlock = block;

        blockSpeedTimer = blockSpeedInverse;

        // Sort cells by Y ascending
        currentBlock.cells.Sort((a, b) => a.y.CompareTo(b.y));

        currentBlock.iterator = startX;
    }

    public void MoveBlockHorizontal(int dir)
    {
        if (currentBlock == null)
            return;

        if (!currentBlock.rigid)
            return;

        if (!CanMoveSide(dir))
            return;

        // Create sorted copy to prevent self-collision
        List<Sand> sortedCells = new List<Sand>(currentBlock.cells);

        sortedCells.Sort((a, b) =>
        {
            return dir > 0
                ? b.x.CompareTo(a.x)   // Moving Right → rightmost first
                : a.x.CompareTo(b.x);  // Moving Left → leftmost first
        });

        foreach (Sand cell in sortedCells)
        {
            int targetX = cell.x + dir;

            if (targetX < 0 || targetX >= width)
                return;

            MoveCell(grid, cell.x, cell.y, dir, 0);
        }

        currentBlock.iterator += dir;

        // OPTIONAL (recommended): rebuild xthTop after move
        //RebuildBlockTopMap(currentBlock);
    }

    public void UpdateBlockMovement()
    {
        if (currentBlock == null)
            return;

        // 1. Check if whole block can move down
        if (CanBlockMove(currentBlock))
        {
            List<Sand> sortedCells = currentBlock.cells;

            // 2. Move every cell down by 1
            foreach (Sand cell in sortedCells)
            {
                MoveCell(grid, cell.x, cell.y, 0, -1);

                // Update xthTop if needed
                if (currentBlock.xthTop.ContainsKey(cell.x))
                {
                    currentBlock.xthTop[cell.x] =
                        currentBlock.xthTop[cell.x] - 1;
                }
            }
        }
        else
        {
            // 3. Solidify block
            RemoveCurrentBlockRigidity();
        }
    }

    public float gravityInterval = 0.01f;
    private float gravityTimer;
    public void UpdateSandGravity(Grid grid, int down)
    {
        //if (skippedFrames < 0)
        //{
        //    skippedFrames++;
        //    return;
        //}
        //skippedFrames = -gravityInverse;

        gravityTimer += Time.deltaTime;
        if (gravityTimer < gravityInterval)
            return;

        gravityTimer = 0f;


        Sand[][] cells = grid.cells;

        int width = this.width;
        int height = this.height;
        int iterator = currentBlock != null ? currentBlock.iterator : 0;

        // ===============================
        // PASS 1 — Reset + Stability Check
        // ===============================
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Sand cell = cells[x][y];

                cell.moved = false;

                if (!recheckStability && cell.stable)
                    continue;

                if (cell.value == 0)
                {
                    cell.stable = false;
                    continue;
                }

                if (y == 0)
                {
                    cell.stable = true;
                    continue;
                }

                if (cell.value == 1)
                {
                    int yMinus1 = y - 1;

                    Sand below = yMinus1 >= 0 ? cells[x][yMinus1] : null;
                    Sand leftBelow = (x > 0 && yMinus1 >= 0) ? cells[x - 1][yMinus1] : null;
                    Sand rightBelow = (x < width - 1 && yMinus1 >= 0) ? cells[x + 1][yMinus1] : null;

                    if (below != null && below.value == 1 && below.stable &&
                        leftBelow != null && leftBelow.value == 1 && leftBelow.stable &&
                        rightBelow != null && rightBelow.value == 1 && rightBelow.stable)
                    {
                        cell.stable = true;
                        maxYatX[x] = y;
                        continue;
                    }
                }

                cell.stable = false;
            }
        }

        // ===============================
        // PASS 2 — Gravity Right Side
        // ===============================
        for (int x = width - 1; x > iterator; x--)
        {
            if (iterator > width) continue;

            for (int y = height - 1; y >= 0; y--)
            {
                Sand cell = cells[x][y];

                if (cell.stable || cell.rigid)
                    continue;

                if (cell.value == 1 && !cell.moved)
                {
                    ApplyGravity(grid, x, y, down);
                }
            }
        }

        // ===============================
        // PASS 3 — Gravity Left Side
        // ===============================
        for (int x = 0; x <= iterator; x++)
        {
            if (iterator > width) continue;

            for (int y = height - 1; y >= 0; y--)
            {
                Sand cell = cells[x][y];

                if (cell.stable || cell.rigid)
                    continue;

                if (cell.value == 1 && !cell.moved)
                {
                    ApplyGravity(grid, x, y, down);
                }
            }
        }


    }


    public void ClearAnimation()
    {
        int count = Mathf.Min(
            breakPerFrame + Combo.combo * 2,
            cachedBreakableCells.Count
        );

        for (int i = 0; i < count; i++)
        {
            if (cachedBreakableCells.Count == 0)
                break;

            // Pop from end (same behavior as JS pop())
            int lastIndex = cachedBreakableCells.Count - 1;
            Sand cell = cachedBreakableCells[lastIndex];
            cachedBreakableCells.RemoveAt(lastIndex);

            if (cell == null)
                break;

            // Reset cell state
            cell.value = 0;
            cell.breakable = false;
            cell.stable = false;
            cell.leftConnected = false;
            cell.rightConnected = false;
            cell.blockID = 0;
            cell.isBreaking = false;
            cell.textureRedraw = true;

            // Score increment
            score++;
            scoreText.text = "Score: " + score;

            recheckStability = true;

            // Play sound once per frame batch
            if (i == 0)
            {
                AudioManager.Instance.PlayClear();
            }
        }
    }

    public void CheckLineClear()
    {
        int width = this.width;
        int height = this.height;

        clearLine = false;
        globalCellVisitID++;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Sand start = grid.cells[x][y];

                // Skip invalid start points
                if (start.value != 1 || start.visitedID == globalCellVisitID)
                    continue;

                // Only start from left or right edges
                if (start.x != 0 && start.x != width - 1)
                    continue;

                CellColor color = start.color;
                bool touchesLeft = false;
                bool touchesRight = false;

                Stack<Sand> stack = new Stack<Sand>();
                List<Sand> breakIt = new List<Sand>();

                stack.Push(start);

                while (stack.Count > 0)
                {
                    Sand cell = stack.Pop();

                    if (cell.visitedID == globalCellVisitID)
                        continue;

                    cell.visitedID = globalCellVisitID;
                    breakIt.Add(cell);

                    if (cell.x == 0)
                        touchesLeft = true;

                    if (cell.x == width - 1)
                        touchesRight = true;

                    // 4-direction neighbors
                    Sand[] neighbors =
                    {
                        grid.getCell(cell.x - 1, cell.y),
                        grid.getCell(cell.x + 1, cell.y),
                        grid.getCell(cell.x, cell.y - 1),
                        grid.getCell(cell.x, cell.y + 1)
                    };

                    foreach (Sand n in neighbors)
                    {
                        if (n == null)
                            continue;

                        if (n.visitedID == globalCellVisitID)
                            continue;

                        if (n.value == 1 && n.color.Equals(color))
                        {
                            stack.Push(n);
                        }
                    }
                }

                // If connected from left edge to right edge
                if (touchesLeft && touchesRight)
                {
                    bool alreadyBreaking = false;

                    foreach (Sand cell in breakIt)
                    {
                        if (cell.isBreaking)
                            alreadyBreaking = true;

                        cell.breakable = true;
                    }

                    if (!alreadyBreaking)
                    {
                        clearLine = true;
                    }
                }
            }
        }
    }

    public void ClearLine()
    {
        int width = this.width;
        int height = this.height;

        if (clearLine)
        {
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Sand cell = grid.cells[x][y];

                    if (cell.breakable && !cell.isBreaking)
                    {
                        cachedBreakableCells.Add(cell);
                        cell.isBreaking = true;
                    }
                    else if (cell.breakable && cell.isBreaking)
                    {
                        continue;
                    }
                }
            }
        }

        LineCleared++;

        // Combo logic
        if (Combo.comboTimer > 0f)
        {
            Combo.combo++;
            totalCombos++;
            Debug.Log("Combo added to: " + Combo.combo);

            AudioManager.Instance.PlayCombo(Combo.combo);
        }
        else
        {
            Combo.combo = 1;
            Debug.Log("Combo reset");
        }

        if (Combo.combo > maxCombo)
        {
            maxCombo = Combo.combo - 1;
        }

        // Score calculation
        score += (int)(Mathf.Pow(2f, Combo.combo) * 1000f);

        Combo.comboTimer = comboTime;

        // Combo UI values
        Combo.comboLineVisible = true;
        Combo.comboLinePunch = Mathf.Min(0.25f + Combo.combo * 0.08f, 0.8f);
        Combo.comboLineAnimTime = 0f;

        Combo.StartComboAnimation();
    }



    public void UpdateTargetTouchMovement()
    {
        if (currentBlock == null)
            return;

        int till = Mathf.FloorToInt(targetGridX);

        int t = touchSpeed;

        while (t-- > 0)
        {
            // Block center approximation
            int blockX = currentBlock.iterator + 10;

            if (blockX < till)
            {
                MoveBlockHorizontal(1);
            }
            else if (blockX > till)
            {
                MoveBlockHorizontal(-1);
            }
            else
            {
                break;
            }
        }
    }

    private void ApplyGravity(Grid grid, int x, int y, int down)
    {
        Sand[][] cells = grid.cells;
        int width = cells.GetLength(0);

        int yMinus1 = y - 1;
        if (yMinus1 < 0)
            return;

        Sand below = cells[x][yMinus1];

        // ======================
        // Straight Fall
        // ======================
        int targetY = y;
        int steps = down;

        while (steps > 0)
        {
            int nextY = targetY - 1;
            if (nextY < 0)
                break;

            if (cells[x][nextY].value != 0)
                break;

            targetY = nextY;
            steps--;
        }

        int dy = targetY - y;

        if (below != null && below.value == 0)
        {
            MoveCell(grid, x, y, 0, dy);
            UpdateTop(grid, x, y);
            return;
        }

        // ======================
        // Diagonal Fall
        // ======================
        int xMinus1 = x - 1;
        int xPlus1 = x + 1;

        Sand downLeft = (xMinus1 >= 0 && yMinus1 >= 0)
            ? cells[xMinus1][yMinus1]
            : null;

        Sand downRight = (xPlus1 < width && yMinus1 >= 0)
            ? cells[xPlus1][yMinus1]
            : null;

        bool canLeft = downLeft != null && downLeft.value == 0;
        bool canRight = downRight != null && downRight.value == 0;

        if (canLeft || canRight)
        {
            if (canLeft && canRight)
            {
                if (UnityEngine.Random.value > 0.5f)
                    MoveCell(grid, x, y, -1, -1);
                else
                    MoveCell(grid, x, y, 1, -1);
            }
            else if (canLeft)
            {
                MoveCell(grid, x, y, -1, -1);
            }
            else if (canRight)
            {
                MoveCell(grid, x, y, 1, -1);
            }

            if (sandFallAudioTimer < 0f)
            {
                AudioManager.PlaySand();
                sandFallAudioTimer = sandFallAudioTime + UnityEngine.Random.value * 0.07f;
            }
        }
    }

    public bool CanMoveSide(int dir)
    {
        if (currentBlock == null)
            return false;

        Sand[][] cells = grid.cells;

        foreach (Sand cell in currentBlock.cells)
        {
            int targetX = cell.x + dir;

            // 1. Bounds check
            if (targetX < 0 || targetX >= width)
                return false;

            // 2. Collision check
            Sand targetCell = cells[targetX][cell.y];

            if (targetCell.value == 1 &&
                targetCell.blockID != currentBlock.id)
            {
                return false;
            }
        }

        return true;
    }

    public bool CanBlockMove(Block block)
    {
        foreach (Sand cell in block.cells)
        {
            int myX = cell.x;
            int myY = cell.y;

            Sand cellBelow = grid.getCell(myX, myY - 1);

            // If something solid is below (not part of same block)
            if (cellBelow != null && cellBelow.value == 1 && cellBelow.blockID != block.id)
            {
                block.iterator = myX;
                return false;
            }

            // If below is out of bounds (bottom of grid)
            if (cellBelow == null)
            {
                block.iterator = myX;
                return false;
            }
        }

        return true;
    }

    public void MoveCell(Grid grid, int x, int y, int changeX, int changeY)
    {
        Sand[][] cells = grid.cells;

        int width = cells.Length;
        int height = cells[0].Length;

        int newX = x + changeX;
        int newY = y + changeY;

        // Bounds check
        if (newX < 0 || newY < 0 || newX >= width || newY >= height)
            return;

        Sand fromCell = cells[x][y];
        Sand toCell = cells[newX][newY];

        // Only move into empty cell
        if (toCell.value != 0)
            return;

        // Update logical coordinates
        fromCell.x = newX;
        fromCell.y = newY;
        fromCell.textureRedraw = true;

        toCell.x = x;
        toCell.y = y;
        toCell.textureRedraw = true;

        // Swap in grid
        cells[newX][newY] = fromCell;
        cells[x][y] = toCell;

        // Reset values
        cells[x][y].value = 0;
        cells[x][y].moved = false;

        cells[newX][newY].moved = true;
    }


    public void UpdateTop(Grid grid, int x, int Y)
    {
        int width = grid.cells.Length;
        int height = grid.cells[0].Length;

        // Bounds check
        if (x < 0 || x >= width || Y + 1 >= height)
            return;

        // Get block ID from cell above
        Sand aboveCell = grid.cells[x][Y + 1];
        if (aboveCell == null)
            return;

        int id = aboveCell.blockID;

        int maxY = Mathf.Min(Y + 30, height);

        for (int y = Y; y < maxY; y++)
        {
            Sand cell = grid.cells[x][ y];

            if (cell != null && cell.value == 1)
            {
                if (cell.blockID != id)
                    continue;

                int yMinus1 = y - 1;

                Sand below = (yMinus1 >= 0) ? grid.cells[x][ yMinus1] : null;

                if (below != null && below.value == 0)
                {
                    MoveCell(grid, x, y, 0, -1);
                }
            }
        }
    }

    public void RemoveRigidity(Grid grid, int id)
    {
        int width = grid.cells.GetLength(0);
        int height = grid.cells.GetLength(1);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Sand cell = grid.cells[x] [y];

                if (cell.value == 1 && cell.blockID == id)
                {
                    cell.rigid = false;
                }
            }
        }
    }

    public void RemoveCurrentBlockRigidity()
    {
        if (currentBlock == null)
            return;

        currentBlock.rigid = false;

        int id = currentBlock.id;
        int cellCount = currentBlock.cells.Count;

        for (int i = 0; i < cellCount; i++)
        {
            Sand cell = currentBlock.cells[i];

            if (cell.value == 1 && cell.blockID == id)
            {
                cell.rigid = false;

                // Game Over check
                if (cell.y > gameOverLine)
                    TriggerGameOver();

                // Near Game Over warning
                if (gameOverLine - cell.y <= 30)
                    nearGameOver = true;
            }
        }

        SpawnTetrisBlock();
    }

    #endregion



    public void TriggerGameOver()
    {
        Debug.Log("Game Over!");

        gameOver = true;

        datasenderUI.SetActive(true);

        if (score > highScore)
        {
            highScore = score;
            PlayerPrefs.SetInt(HIGH_SCORE_KEY, highScore);
            PlayerPrefs.Save();

            highScoreText.text = $"High Score - {highScore}";
        }

        // Enable Game Over text
        gameOverText.gameObject.SetActive(true);
        gameOverText.enabled = true;
        comboText.enabled = true;
        LineClearedText.enabled = true;
        gameOverText.text = "Game Over!\nScore: " + score;

        // Total combo text
        comboText.gameObject.SetActive(true);
        comboText.text =
            "You hit " + totalCombos + " combos! and \n" +
            maxCombo + " combos Back To Back!";

        // Lines cleared text
        LineClearedText.gameObject.SetActive(true);
        LineClearedText.text =
            "Lines Cleared: " + LineCleared;

        // Play audio
        AudioManager.PlayGameOver();
    }
}



public class Grid
{
    public Sand[][] cells;

    public Grid(int width, int height)
    {
        cells = new Sand[width][];
        for (int x = 0; x < width; x++)
        {
            cells[x] = new Sand[height];
            for (int y = 0; y < height; y++)
                cells[x][y] = new Sand { x = x, y = y };
        }
    }

    public Sand getCell(int x, int y)
    {
        if (x < 0 || y < 0 || x >= cells.Length || y >= cells[0].Length)
            return null;
        return cells[x][y];
    }

}

[System.Serializable]
public class Block
{
    public List<Sand> cells = new List<Sand>();
    public int id = 0;
    public int[,] shape;   // assuming your shape is a 2D matrix
    public Dictionary<int, int> xthTop = new Dictionary<int, int>();
    public bool rigid = true;
    public int iterator = 0;

    public Block(int id, int[,] shape)
    {
        this.id = id;
        this.shape = shape;
    }
}

[System.Serializable]
public class Sand
{
    public int x = 0;
    public int y = 0;

    public int value = 0;
    public bool moved = false;
    public CellColor color = CellColor.Yellow;

    public bool stable = false;
    public bool rigid = false;
    public int blockID = 0;

    public bool leftConnected = false;
    public bool rightConnected = false;
    public bool breakable = false;
    public bool isBreaking = false;

    public int visitedID = -1;

    public bool textureRedraw = true;
}


public enum CellColor
{
    Yellow,
    Red,
    Blue,
    Green
}


