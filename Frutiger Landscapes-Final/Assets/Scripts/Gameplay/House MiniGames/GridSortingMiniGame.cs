using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class GridSortingMiniGame : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private bool autoStartOnEnable = false;
    [SerializeField] private bool exitOnWin = true;
    [SerializeField] private GameObject miniGameRoot;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;

    [Header("Sorting Rules")]
    [SerializeField] private bool failOnWrongSort = false;

    [Header("Hand-Placed Seed Items (4 Items)")]
    [SerializeField] private List<RectTransform> seedColumnItems = new List<RectTransform>();
    [SerializeField] private bool hideSeedItemsWhenGridSpawns = true;

    [Header("Randomize Tile Colors")]
    [SerializeField] private bool randomizeEachTileColor = true;
    [SerializeField] [Range(0f, 1f)] private float randomMinSaturation = 0.45f;
    [SerializeField] [Range(0f, 1f)] private float randomMinValue = 0.75f;

    [Header("4x4 Grid Sorting Mechanic")]
    [SerializeField] [Range(4, 16)] private int slotCount = 16;
    [SerializeField] [Range(2, 6)] private int gridColumns = 4;
    [SerializeField] private Vector2 gridSpacing = new Vector2(95f, 95f);
    [SerializeField] private float selectedLiftOffset = 14f;
    [SerializeField] private KeyCode upSlotKey = KeyCode.UpArrow;
    [SerializeField] private KeyCode downSlotKey = KeyCode.DownArrow;
    [SerializeField] private KeyCode prevSlotKey = KeyCode.LeftArrow;
    [SerializeField] private KeyCode nextSlotKey = KeyCode.RightArrow;
    [SerializeField] private KeyCode placeItemKey = KeyCode.Space;
    [SerializeField] private string sortingPromptFormat = "Grid {0} Slots | Swaps: {1} (Arrows + Space)";

    [Header("Grid UI (Optional)")]
    [SerializeField] private RectTransform gridContainer;
    [SerializeField] private RectTransform tileTemplate;
    [SerializeField] private TMP_Text statusLabel;
    [SerializeField] private TMP_Text targetOrderLabel;
    [SerializeField] private string targetOrderFormat = "Target (Right to Left): {0}";
    [SerializeField] private bool showFullGridTargetOrder = false;
    [SerializeField] private List<Image> slotHighlights = new List<Image>();
    [SerializeField] private List<Color> fallbackColors = new List<Color>
    {
        new Color(0.85f, 0.25f, 0.25f),
        new Color(0.25f, 0.65f, 0.35f),
        new Color(0.25f, 0.45f, 0.85f),
        new Color(0.90f, 0.72f, 0.20f)
    };
    [SerializeField] private Color selectedSlotColor = Color.yellow;
    [SerializeField] private Color unselectedSlotColor = Color.white;

    [Header("Quest Integration (Optional)")]
    [SerializeField] private string questTitle = "";
    [SerializeField] private int goalIndex = 1;

    [Header("Events")]
    public UnityEvent onMiniGameStarted;
    public UnityEvent onMiniGameCompleted;
    public UnityEvent onMiniGameExited;

    private bool isRunning;
    private int swapCount;
    private int selectedSlot;
    private int heldSlotIndex = -1;
    private int shuffleCounter;

    private readonly List<int> currentOrder = new List<int>();
    private readonly List<int> previousOrder = new List<int>();
    private readonly List<RectTransform> spawnedTiles = new List<RectTransform>();
    private readonly List<Color> seedColors = new List<Color>();
    private readonly List<Sprite> seedSprites = new List<Sprite>();
    private readonly List<Color> currentSlotColors = new List<Color>();

    public bool IsRunning => isRunning;
    public int SwapCount => swapCount;

    private static T GetEntity<T>(Component target, bool includeChildren = false) where T : Component
    {
        if (target == null) return null;
        GameObject entity = target.gameObject;
        if (entity == null) return null;

        if (entity.TryGetComponent(out T direct))
        {
            return direct;
        }

        return includeChildren ? entity.GetComponentInChildren<T>(true) : null;
    }

    private void OnEnable()
    {
        if (autoStartOnEnable)
        {
            StartMiniGame();
        }
        else
        {
            SetRootActive(false);
        }
    }

    private void OnDisable()
    {
        ClearSpawnedTiles();
    }

    private void Update()
    {
        if (!isRunning) return;
        UpdateSortingMechanic();
    }

    [ContextMenu("Debug/Start Mini-Game")]
    public void StartMiniGame()
    {
        isRunning = true;
        swapCount = 0;
        selectedSlot = 0;
        heldSlotIndex = -1;

        SetRootActive(true);
        SetupRandomizedGrid();
        UpdateVisuals();
        RefreshStationsAndUI();

        LogDebug("4x4 Grid sorting started with order: " + string.Join(", ", currentOrder));
        onMiniGameStarted?.Invoke();
    }

    [ContextMenu("Debug/Exit Mini-Game")]
    public void ExitMiniGame()
    {
        isRunning = false;
        heldSlotIndex = -1;
        ClearSpawnedTiles();
        RestoreSeedItemsIfNeeded();
        SetRootActive(false);
        RefreshStationsAndUI();

        LogDebug("Exited 4x4 grid mini-game.");
        onMiniGameExited?.Invoke();
    }

    private void RestoreSeedItemsIfNeeded()
    {
        if (!hideSeedItemsWhenGridSpawns) return;

        for (int i = 0; i < seedColumnItems.Count; i++)
        {
            if (seedColumnItems[i] != null)
            {
                seedColumnItems[i].gameObject.SetActive(true);
            }
        }
    }

    private void CaptureSeedPalette()
    {
        seedColors.Clear();
        seedSprites.Clear();

        for (int i = 0; i < seedColumnItems.Count; i++)
        {
            RectTransform seed = seedColumnItems[i];
            if (seed == null) continue;

            Image img = GetEntity<Image>(seed, includeChildren: true);
            if (img != null)
            {
                seedColors.Add(img.color);
                seedSprites.Add(img.sprite);
            }

            if (hideSeedItemsWhenGridSpawns)
            {
                seed.gameObject.SetActive(false);
            }
        }

        if (seedColors.Count == 0 && fallbackColors.Count > 0)
        {
            int count = Mathf.Min(4, fallbackColors.Count);
            for (int i = 0; i < count; i++)
            {
                seedColors.Add(fallbackColors[i]);
                seedSprites.Add(null);
            }
        }
    }

    private void SetupRandomizedGrid()
    {
        CaptureSeedPalette();

        int totalSlots = Mathf.Clamp(slotCount, 4, 16);
        int typeCount = Mathf.Max(1, seedColors.Count);

        currentOrder.Clear();
        for (int i = 0; i < totalSlots; i++)
        {
            currentOrder.Add((i % typeCount) + 1);
        }

        ShuffleOrderFreshly();
        previousOrder.Clear();
        previousOrder.AddRange(currentOrder);

        currentSlotColors.Clear();
        for (int i = 0; i < totalSlots; i++)
        {
            if (randomizeEachTileColor)
            {
                currentSlotColors.Add(UnityEngine.Random.ColorHSV(
                    0f, 1f,
                    randomMinSaturation, 1f,
                    randomMinValue, 1f
                ));
            }
            else if (seedColors.Count > 0)
            {
                int typeIndex = (currentOrder[i] - 1) % seedColors.Count;
                currentSlotColors.Add(seedColors[typeIndex]);
            }
            else
            {
                currentSlotColors.Add(Color.white);
            }
        }

        RebuildGridVisuals();
    }

    private void ShuffleOrderFreshly()
    {
        int count = currentOrder.Count;
        if (count <= 1) return;

        shuffleCounter++;
        int freshSeed = unchecked((int)(DateTime.UtcNow.Ticks ^ (shuffleCounter * 7919) ^ GetEntityId().GetHashCode()));
        System.Random rng = new System.Random(freshSeed);

        for (int attempt = 0; attempt < 40; attempt++)
        {
            for (int i = count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                int temp = currentOrder[i];
                currentOrder[i] = currentOrder[j];
                currentOrder[j] = temp;
            }

            if (!IsGridSorted() && !MatchesPreviousOrder())
            {
                return;
            }
        }

        if (IsGridSorted() || MatchesPreviousOrder())
        {
            for (int i = 0; i < count; i++)
            {
                for (int j = i + 1; j < count; j++)
                {
                    if (currentOrder[i] != currentOrder[j])
                    {
                        int tmp = currentOrder[i];
                        currentOrder[i] = currentOrder[j];
                        currentOrder[j] = tmp;
                        if (!IsGridSorted() && !MatchesPreviousOrder())
                        {
                            return;
                        }
                    }
                }
            }
        }
    }

    private bool MatchesPreviousOrder()
    {
        if (previousOrder.Count != currentOrder.Count) return false;
        for (int i = 0; i < currentOrder.Count; i++)
        {
            if (currentOrder[i] != previousOrder[i])
            {
                return false;
            }
        }
        return true;
    }

    private bool IsGridSorted()
    {
        int cols = Mathf.Max(1, gridColumns);
        int typeCount = Mathf.Max(1, seedColors.Count);

        for (int i = 0; i < currentOrder.Count; i++)
        {
            int expected = (i % cols) % typeCount + 1;
            if (currentOrder[i] != expected)
            {
                return false;
            }
        }
        return true;
    }

    private int CountTilesInCorrectSpot()
    {
        int cols = Mathf.Max(1, gridColumns);
        int typeCount = Mathf.Max(1, seedColors.Count);
        int inPlace = 0;

        for (int i = 0; i < currentOrder.Count; i++)
        {
            int expected = (i % cols) % typeCount + 1;
            if (currentOrder[i] == expected)
            {
                inPlace++;
            }
        }
        return inPlace;
    }

    private string GetTargetNumberOrderDisplay()
    {
        int total = Mathf.Max(1, currentOrder.Count);
        int cols = Mathf.Max(1, gridColumns);
        int typeCount = Mathf.Max(1, seedColors.Count);
        int displayCount = showFullGridTargetOrder ? total : Mathf.Min(cols, typeCount);

        List<string> numbers = new List<string>(displayCount);
        for (int i = 0; i < displayCount; i++)
        {
            int expectedNumber = (i % cols) % typeCount + 1;
            numbers.Add(expectedNumber.ToString());
        }

        // Reverse so the sequence reads right-to-left (e.g., 4 <- 3 <- 2 <- 1)
        numbers.Reverse();
        return string.Join(" <- ", numbers);
    }

    private Vector2 GetGridAnchoredPosition(int index, float liftOffset = 0f)
    {
        int cols = Mathf.Max(1, gridColumns);
        int total = Mathf.Max(1, currentOrder.Count);
        int rows = Mathf.CeilToInt(total / (float)cols);

        int col = index % cols;
        int row = index / cols;

        float totalW = (cols - 1) * gridSpacing.x;
        float totalH = (rows - 1) * gridSpacing.y;

        float x = -totalW * 0.5f + col * gridSpacing.x;
        float y = totalH * 0.5f - row * gridSpacing.y + liftOffset;
        return new Vector2(x, y);
    }

    private void RebuildGridVisuals()
    {
        ClearSpawnedTiles();
        if (gridContainer == null || tileTemplate == null) return;

        for (int i = 0; i < currentOrder.Count; i++)
        {
            RectTransform tileRect = Instantiate(tileTemplate, gridContainer);
            tileRect.gameObject.SetActive(true);
            tileRect.anchoredPosition = GetGridAnchoredPosition(i, 0f);
            spawnedTiles.Add(tileRect);
        }
    }

    private void ClearSpawnedTiles()
    {
        for (int i = 0; i < spawnedTiles.Count; i++)
        {
            if (spawnedTiles[i] != null)
            {
                Destroy(spawnedTiles[i].gameObject);
            }
        }
        spawnedTiles.Clear();
    }

    private void UpdateSortingMechanic()
    {
        int total = Mathf.Max(2, currentOrder.Count);
        int cols = Mathf.Max(1, gridColumns);
        int rows = Mathf.CeilToInt(total / (float)cols);
        selectedSlot = Mathf.Clamp(selectedSlot, 0, total - 1);

        int col = selectedSlot % cols;
        int row = selectedSlot / cols;
        bool slotChanged = false;

        if (Input.GetKeyDown(prevSlotKey))
        {
            col = (col - 1 + cols) % cols;
            slotChanged = true;
        }
        else if (Input.GetKeyDown(nextSlotKey))
        {
            col = (col + 1) % cols;
            slotChanged = true;
        }
        else if (Input.GetKeyDown(upSlotKey))
        {
            row = (row - 1 + rows) % rows;
            slotChanged = true;
        }
        else if (Input.GetKeyDown(downSlotKey))
        {
            row = (row + 1) % rows;
            slotChanged = true;
        }

        if (slotChanged)
        {
            int candidate = row * cols + col;
            selectedSlot = candidate < total ? candidate : Mathf.Min(total - 1, row * cols);
            UpdateVisuals();
        }

        if (Input.GetKeyDown(placeItemKey))
        {
            if (heldSlotIndex < 0)
            {
                heldSlotIndex = selectedSlot;
                LogDebug("Picked up item #" + currentOrder[heldSlotIndex] + " at slot " + (heldSlotIndex + 1));
                UpdateVisuals();
            }
            else if (heldSlotIndex == selectedSlot)
            {
                heldSlotIndex = -1;
                LogDebug("Put item back down.");
                UpdateVisuals();
            }
            else
            {
                int first = heldSlotIndex;
                int second = selectedSlot;

                int temp = currentOrder[first];
                currentOrder[first] = currentOrder[second];
                currentOrder[second] = temp;

                if (first < currentSlotColors.Count && second < currentSlotColors.Count)
                {
                    Color tempColor = currentSlotColors[first];
                    currentSlotColors[first] = currentSlotColors[second];
                    currentSlotColors[second] = tempColor;
                }

                heldSlotIndex = -1;
                swapCount++;

                if (IsGridSorted())
                {
                    UpdateVisuals();
                    CompleteMiniGame();
                }
                else if (failOnWrongSort && CountTilesInCorrectSpot() == 0)
                {
                    swapCount = 0;
                    SetupRandomizedGrid();
                    UpdateVisuals();
                }
                else
                {
                    UpdateVisuals();
                }
            }
        }
    }

    private void UpdateVisuals()
    {
        int total = currentOrder.Count;
        int inPlace = CountTilesInCorrectSpot();

        if (statusLabel != null)
        {
            string heldText = heldSlotIndex >= 0 ? " | Holding #" + currentOrder[heldSlotIndex] : "";
            statusLabel.text = string.Format(sortingPromptFormat, total, swapCount) + " (" + inPlace + "/" + total + " in spot" + heldText + ")";
        }

        if (targetOrderLabel != null)
        {
            targetOrderLabel.text = string.Format(targetOrderFormat, GetTargetNumberOrderDisplay());
        }

        int paletteCount = seedColors.Count;

        for (int i = 0; i < spawnedTiles.Count && i < total; i++)
        {
            RectTransform tileRect = spawnedTiles[i];
            if (tileRect == null) continue;

            bool isSelected = i == selectedSlot;
            bool isHeld = i == heldSlotIndex;
            float lift = isHeld ? selectedLiftOffset * 1.4f : (isSelected ? selectedLiftOffset : 0f);
            tileRect.anchoredPosition = GetGridAnchoredPosition(i, lift);

            int itemNumber = currentOrder[i];
            Image tileImg = GetEntity<Image>(tileRect, includeChildren: true);
            if (tileImg != null)
            {
                Color baseCol = i < currentSlotColors.Count
                    ? currentSlotColors[i]
                    : (paletteCount > 0 ? seedColors[(itemNumber - 1) % paletteCount] : Color.white);
                tileImg.color = isHeld ? Color.Lerp(baseCol, Color.white, 0.35f) : baseCol;

                if (paletteCount > 0)
                {
                    int typeIndex = (itemNumber - 1) % paletteCount;
                    if (typeIndex < seedSprites.Count && seedSprites[typeIndex] != null)
                    {
                        tileImg.sprite = seedSprites[typeIndex];
                    }
                }
            }

            TMP_Text label = GetEntity<TMP_Text>(tileRect, includeChildren: true);
            if (label != null)
            {
                label.text = itemNumber.ToString();
            }
        }

        for (int i = 0; i < slotHighlights.Count; i++)
        {
            Image slotImage = slotHighlights[i];
            if (slotImage == null) continue;
            slotImage.color = (i == selectedSlot) ? selectedSlotColor : unselectedSlotColor;
        }
    }

    [ContextMenu("Debug/Complete Mini-Game")]
    public void CompleteMiniGame()
    {
        if (!isRunning) return;

        isRunning = false;
        ReportGoalProgress(1);
        RefreshStationsAndUI();
        LogDebug("4x4 Grid sorting completed!");
        onMiniGameCompleted?.Invoke();

        if (exitOnWin)
        {
            ExitMiniGame();
        }
    }

    private void SetRootActive(bool active)
    {
        if (miniGameRoot != null)
        {
            miniGameRoot.SetActive(active);
        }
    }

    private void ReportGoalProgress(int amount)
    {
        if (string.IsNullOrWhiteSpace(questTitle) || goalIndex < 0) return;

        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>(FindObjectsInactive.Exclude);
        if (progress != null)
        {
            progress.AddProgress(questTitle, goalIndex, amount);
        }
    }

    private void RefreshStationsAndUI()
    {
        foreach (HouseInteractStation station in FindObjectsByType<HouseInteractStation>(FindObjectsInactive.Exclude))
        {
            station.RefreshStationState();
        }

        QuestProgress progress = QuestProgress.Instance ?? FindAnyObjectByType<QuestProgress>(FindObjectsInactive.Exclude);
        if (progress != null)
        {
            progress.onProgressChanged?.Invoke();
        }

        foreach (QuestProgressUI ui in FindObjectsByType<QuestProgressUI>(FindObjectsInactive.Exclude))
        {
            ui.RefreshUI();
        }
    }

    private void LogDebug(string message)
    {
        if (enableDebugLogs)
        {
            Debug.Log("[GridSortingMiniGame] " + message, this);
        }
    }
}