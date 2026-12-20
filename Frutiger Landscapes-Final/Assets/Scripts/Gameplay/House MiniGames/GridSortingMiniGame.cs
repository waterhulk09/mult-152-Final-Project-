using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GridSortingMiniGame : MonoBehaviour
{
    [Header("Flow")]
    [SerializeField] private bool autoStartOnEnable = false;
    [SerializeField] private bool exitOnWin = true;
    [SerializeField] private GameObject miniGameRoot;

    [Header("Player Movement & Input Lock")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerJump playerJump;
    [SerializeField] private string playerTag = "Player";
    [Tooltip("Optional PlayerInput component. If assigned, switches action maps while playing.")]
    [SerializeField] private PlayerInput playerInput;
    [SerializeField] private string gameplayActionMap = "Gameplay";
    [SerializeField] private string miniGameActionMap = "MiniGames";
    [Tooltip("Optional extra components to disable while playing.")]
    [SerializeField] private Behaviour[] extraComponentsToDisableWhilePlaying;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] [Range(0f, 1f)] private float sfxVolume = 1f;
    [SerializeField] [Range(0f, 0.25f)] private float pitchRandomness = 0.06f;
    [SerializeField] private AudioClip startSound;
    [SerializeField] private AudioClip moveCursorSound;
    [SerializeField] private AudioClip pickUpSound;
    [SerializeField] private AudioClip putDownSound;
    [SerializeField] private AudioClip swapSound;
    [SerializeField] private AudioClip resetSound;
    [SerializeField] private AudioClip completeSound;
    [SerializeField] private AudioClip exitSound;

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

    [Header("Randomize Target Order")]
    [SerializeField] private bool randomizeTargetOrderOnStart = true;
    [SerializeField] private bool randomizeTargetOrderOnPress = false;
    [SerializeField] private bool randomizeOnEverySwap = false;

    [Header("Grid Sorting Mechanic")]
    [SerializeField] [Range(4, 16)] private int slotCount = 16;
    [SerializeField] [Range(2, 6)] private int gridColumns = 4;
    [SerializeField] private Vector2 tileSize = new Vector2(80f, 80f);
    [SerializeField] private Vector2 gridSpacing = new Vector2(95f, 95f);
    [SerializeField] private float selectedLiftOffset = 14f;
    [Tooltip("Assign MiniGames/MiniMovement here for grid navigation.")]
    [SerializeField] private InputActionReference moveAction;
    [Tooltip("Assign MiniGames/PromptPress here for pick/place/swap.")]
    [SerializeField] private InputActionReference placeAction;
    [SerializeField] private float moveRepeatDelay = 0.18f;
    [SerializeField] private string sortingPromptFormat = "Grid {0} Slots | Swaps: {1}";

    [Header("Grid UI (Optional)")]
    [SerializeField] private RectTransform gridContainer;
    [SerializeField] private RectTransform tileTemplate;
    [SerializeField] private TMP_Text statusLabel;
    [SerializeField] private TMP_Text targetOrderLabel;
    [SerializeField] private string targetOrderFormat = "Target (Left to Right): {0}";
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

    private const float MaxTileDimension = 80f;

    private bool isRunning;
    private bool inputLocked;
    private bool wasMovementEnabled;
    private bool wasJumpEnabled;
    private bool[] previousExtraComponentStates;
    private string previousActionMap;

    private int swapCount;
    private int selectedSlot;
    private int heldSlotIndex = -1;
    private int shuffleCounter;
    private float moveRepeatTimer;
    private Vector2Int lastNavDir = Vector2Int.zero;

    private readonly List<int> currentOrder = new List<int>();
    private readonly List<int> previousOrder = new List<int>();
    private readonly List<int> targetSequence = new List<int>();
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

    private void OnValidate()
    {
        tileSize.x = Mathf.Clamp(tileSize.x, 16f, MaxTileDimension);
        tileSize.y = Mathf.Clamp(tileSize.y, 16f, MaxTileDimension);
    }

    private void Awake()
    {
        OnValidate();
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    private void OnEnable()
    {
        moveAction?.action?.Enable();
        placeAction?.action?.Enable();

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
        SetPlayerInputAndMovementLocked(false);
        ClearSpawnedTiles();

        moveAction?.action?.Disable();
        placeAction?.action?.Disable();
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
        moveRepeatTimer = 0f;
        lastNavDir = Vector2Int.zero;

        SetRootActive(true);
        SetPlayerInputAndMovementLocked(true);
        SetupRandomizedGrid();
        UpdateVisuals();
        RefreshStationsAndUI();

        PlaySound(startSound);
        LogDebug("Grid sorting started with order: " + string.Join(", ", currentOrder));
        onMiniGameStarted?.Invoke();
    }

    [ContextMenu("Debug/Exit Mini-Game")]
    public void ExitMiniGame()
    {
        isRunning = false;
        heldSlotIndex = -1;
        SetPlayerInputAndMovementLocked(false);
        ClearSpawnedTiles();
        RestoreSeedItemsIfNeeded();
        SetRootActive(false);
        RefreshStationsAndUI();

        PlaySound(exitSound);
        LogDebug("Exited grid mini-game.");
        onMiniGameExited?.Invoke();
    }

    private void ResolvePlayerReferences()
    {
        if (string.IsNullOrWhiteSpace(playerTag)) return;
        if (playerMovement != null && playerJump != null && playerInput != null) return;

        GameObject playerObj = GameObject.FindGameObjectWithTag(playerTag);
        if (playerObj == null) return;

        if (playerMovement == null) playerMovement = playerObj.GetComponentInChildren<PlayerMovement>(true);
        if (playerJump == null) playerJump = playerObj.GetComponentInChildren<PlayerJump>(true);
        if (playerInput == null) playerInput = playerObj.GetComponentInChildren<PlayerInput>(true);
    }

    private void SetPlayerInputAndMovementLocked(bool locked)
    {
        if (locked)
        {
            ResolvePlayerReferences();
        }

        if (locked == inputLocked) return;
        inputLocked = locked;

        if (locked)
        {
            if (playerMovement != null)
            {
                wasMovementEnabled = playerMovement.enabled;
                playerMovement.enabled = false;

                if (playerMovement.TryGetComponent(out Rigidbody rb) && !rb.isKinematic)
                {
                    rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                }

                if (playerMovement.TryGetComponent(out Animator anim))
                {
                    anim.SetFloat("Speed", 0f);
                }
            }

            if (playerJump != null)
            {
                wasJumpEnabled = playerJump.enabled;
                playerJump.enabled = false;
            }

            if (extraComponentsToDisableWhilePlaying != null && extraComponentsToDisableWhilePlaying.Length > 0)
            {
                previousExtraComponentStates = new bool[extraComponentsToDisableWhilePlaying.Length];
                for (int i = 0; i < extraComponentsToDisableWhilePlaying.Length; i++)
                {
                    Behaviour comp = extraComponentsToDisableWhilePlaying[i];
                    if (comp != null)
                    {
                        previousExtraComponentStates[i] = comp.enabled;
                        comp.enabled = false;
                    }
                }
            }

            if (playerInput != null)
            {
                previousActionMap = playerInput.currentActionMap != null
                    ? playerInput.currentActionMap.name
                    : gameplayActionMap;

                if (!string.IsNullOrWhiteSpace(miniGameActionMap))
                {
                    playerInput.SwitchCurrentActionMap(miniGameActionMap);
                }

                if (playerInput.actions != null && !string.IsNullOrWhiteSpace(gameplayActionMap))
                {
                    var gameplayMap = playerInput.actions.FindActionMap(gameplayActionMap, false);
                    gameplayMap?.Disable();
                }
            }
        }
        else
        {
            if (playerMovement != null && wasMovementEnabled)
            {
                playerMovement.enabled = true;
                wasMovementEnabled = false;
            }

            if (playerJump != null && wasJumpEnabled)
            {
                playerJump.enabled = true;
                wasJumpEnabled = false;
            }

            if (extraComponentsToDisableWhilePlaying != null && previousExtraComponentStates != null)
            {
                int count = Mathf.Min(extraComponentsToDisableWhilePlaying.Length, previousExtraComponentStates.Length);
                for (int i = 0; i < count; i++)
                {
                    Behaviour comp = extraComponentsToDisableWhilePlaying[i];
                    if (comp != null)
                    {
                        comp.enabled = previousExtraComponentStates[i];
                    }
                }
            }
            previousExtraComponentStates = null;

            if (playerInput != null)
            {
                string restoreMap = !string.IsNullOrWhiteSpace(previousActionMap)
                    ? previousActionMap
                    : gameplayActionMap;

                if (playerInput.actions != null && !string.IsNullOrWhiteSpace(gameplayActionMap))
                {
                    var gameplayMap = playerInput.actions.FindActionMap(gameplayActionMap, false);
                    gameplayMap?.Enable();
                }

                if (!string.IsNullOrWhiteSpace(restoreMap))
                {
                    playerInput.SwitchCurrentActionMap(restoreMap);
                }
            }
            previousActionMap = null;
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip == null) return;

        if (audioSource != null)
        {
            float originalPitch = audioSource.pitch;
            audioSource.pitch = 1f + UnityEngine.Random.Range(-pitchRandomness, pitchRandomness);
            audioSource.PlayOneShot(clip, sfxVolume);
            audioSource.pitch = originalPitch;
        }
        else
        {
            AudioSource.PlayClipAtPoint(clip, transform.position, sfxVolume);
        }
    }

    private Vector2Int ReadNavigationStep()
    {
        Vector2 raw = moveAction != null && moveAction.action != null
            ? moveAction.action.ReadValue<Vector2>()
            : Vector2.zero;

        Vector2Int step = Vector2Int.zero;
        if (Mathf.Abs(raw.x) >= Mathf.Abs(raw.y))
        {
            if (raw.x > 0.5f) step = new Vector2Int(1, 0);
            else if (raw.x < -0.5f) step = new Vector2Int(-1, 0);
        }
        else
        {
            if (raw.y > 0.5f) step = new Vector2Int(0, -1);
            else if (raw.y < -0.5f) step = new Vector2Int(0, 1);
        }

        if (step == Vector2Int.zero)
        {
            lastNavDir = Vector2Int.zero;
            moveRepeatTimer = 0f;
            return Vector2Int.zero;
        }

        if (step != lastNavDir)
        {
            lastNavDir = step;
            moveRepeatTimer = moveRepeatDelay;
            return step;
        }

        moveRepeatTimer -= Time.deltaTime;
        if (moveRepeatTimer <= 0f)
        {
            moveRepeatTimer = moveRepeatDelay;
            return step;
        }

        return Vector2Int.zero;
    }

    private bool WasPlaceActionPressedThisFrame()
    {
        return placeAction != null && placeAction.action != null && placeAction.action.WasPressedThisFrame();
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

        if (randomizeTargetOrderOnStart)
        {
            RandomizeTargetSequence();
        }
        else
        {
            ResetTargetSequenceToDefault();
        }

        // Build exact multiset matching expected target slots so every size is solvable via swaps.
        currentOrder.Clear();
        for (int i = 0; i < totalSlots; i++)
        {
            currentOrder.Add(GetExpectedNumberAtSlot(i));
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

    private void ResetTargetSequenceToDefault()
    {
        targetSequence.Clear();
        int cols = Mathf.Max(1, gridColumns);
        int typeCount = Mathf.Max(1, seedColors.Count);
        int rowPatternLength = Mathf.Min(cols, typeCount);

        for (int i = 0; i < rowPatternLength; i++)
        {
            targetSequence.Add((i % typeCount) + 1);
        }
    }

    private void RandomizeTargetSequence()
    {
        int typeCount = Mathf.Max(1, seedColors.Count);
        if (typeCount <= 1)
        {
            ResetTargetSequenceToDefault();
            return;
        }

        int cols = Mathf.Max(1, gridColumns);
        int length = Mathf.Min(cols, typeCount);

        List<int> pool = new List<int>(typeCount);
        for (int n = 1; n <= typeCount; n++)
        {
            pool.Add(n);
        }

        shuffleCounter++;
        int seed = unchecked((int)(DateTime.UtcNow.Ticks ^ (shuffleCounter * 104729) ^ GetEntityId().GetHashCode()));
        System.Random rng = new System.Random(seed);

        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = rng.Next(0, i + 1);
            int tmp = pool[i];
            pool[i] = pool[j];
            pool[j] = tmp;
        }

        List<int> previousTarget = new List<int>(targetSequence);
        targetSequence.Clear();
        for (int i = 0; i < length; i++)
        {
            targetSequence.Add(pool[i]);
        }

        if (length > 1 && SequencesEqual(targetSequence, previousTarget))
        {
            int first = targetSequence[0];
            targetSequence.RemoveAt(0);
            targetSequence.Add(first);
        }

        LogDebug("Target order on start: " + string.Join(" -> ", GetTargetDisplayList()));
    }

    private static bool SequencesEqual(List<int> a, List<int> b)
    {
        if (a == null || b == null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i]) return false;
        }
        return true;
    }

    private int GetExpectedNumberAtSlot(int slotIndex)
    {
        if (targetSequence == null || targetSequence.Count == 0)
        {
            int cols = Mathf.Max(1, gridColumns);
            int typeCount = Mathf.Max(1, seedColors.Count);
            return (slotIndex % cols) % typeCount + 1;
        }

        int colsCount = Mathf.Max(1, gridColumns);
        int seqIndex = (slotIndex % colsCount) % targetSequence.Count;
        return targetSequence[seqIndex];
    }

    private void ShuffleOrderFreshly()
    {
        int count = currentOrder.Count;
        if (count <= 1) return;

        shuffleCounter++;
        int freshSeed = unchecked((int)(DateTime.UtcNow.Ticks ^ (shuffleCounter * 7919) ^ GetEntityId().GetHashCode()));
        System.Random rng = new System.Random(freshSeed);

        for (int attempt = 0; attempt < 60; attempt++)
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
        for (int i = 0; i < currentOrder.Count; i++)
        {
            int expected = GetExpectedNumberAtSlot(i);
            if (currentOrder[i] != expected)
            {
                if (enableDebugLogs)
                {
                    Debug.Log($"[GridSortingMiniGame] Slot {i} mismatch: got {currentOrder[i]}, expected {expected}");
                }
                return false;
            }
        }
        return true;
    }

    private int CountTilesInCorrectSpot()
    {
        int inPlace = 0;
        for (int i = 0; i < currentOrder.Count; i++)
        {
            if (currentOrder[i] == GetExpectedNumberAtSlot(i))
            {
                inPlace++;
            }
        }
        return inPlace;
    }

    private List<string> GetTargetDisplayList()
    {
        int total = Mathf.Max(1, currentOrder.Count);
        int cols = Mathf.Max(1, gridColumns);
        int count = showFullGridTargetOrder
            ? total
            : (targetSequence != null && targetSequence.Count > 0
                ? Mathf.Min(cols, targetSequence.Count)
                : Mathf.Min(cols, Mathf.Max(1, seedColors.Count)));

        List<string> numbers = new List<string>(count);
        for (int i = 0; i < count; i++)
        {
            numbers.Add(GetExpectedNumberAtSlot(i).ToString());
        }

        // Match the visual left-to-right row order instead of reversing it.
        return numbers;
    }

    private string GetTargetNumberOrderDisplay()
    {
        return string.Join(" -> ", GetTargetDisplayList());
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

    private void ApplyTileSizeClamp(RectTransform tileRect)
    {
        if (tileRect == null) return;
        float w = Mathf.Min(tileSize.x, MaxTileDimension);
        float h = Mathf.Min(tileSize.y, MaxTileDimension);
        tileRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w);
        tileRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, h);
    }

    private void RebuildGridVisuals()
    {
        ClearSpawnedTiles();
        if (gridContainer == null || tileTemplate == null) return;

        for (int i = 0; i < currentOrder.Count; i++)
        {
            RectTransform tileRect = Instantiate(tileTemplate, gridContainer);
            tileRect.gameObject.SetActive(true);
            ApplyTileSizeClamp(tileRect);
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

        Vector2Int step = ReadNavigationStep();
        if (step != Vector2Int.zero)
        {
            col = (col + step.x + cols) % cols;
            row = (row + step.y + rows) % rows;

            int candidate = row * cols + col;
            selectedSlot = candidate < total ? candidate : Mathf.Min(total - 1, row * cols);
            PlaySound(moveCursorSound);
            UpdateVisuals();
        }

        if (WasPlaceActionPressedThisFrame())
        {
            if (heldSlotIndex < 0)
            {
                heldSlotIndex = selectedSlot;
                PlaySound(pickUpSound);
                LogDebug("Picked up item #" + currentOrder[heldSlotIndex] + " at slot " + (heldSlotIndex + 1));
                UpdateVisuals();
            }
            else if (heldSlotIndex == selectedSlot)
            {
                heldSlotIndex = -1;
                PlaySound(putDownSound);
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
                PlaySound(swapSound);

                // Check win against the current target BEFORE re-randomizing the target.
                if (IsGridSorted())
                {
                    UpdateVisuals();
                    CompleteMiniGame();
                    return;
                }

                if (randomizeTargetOrderOnPress && randomizeOnEverySwap)
                {
                    RandomizeTargetSequence();
                    if (IsGridSorted())
                    {
                        UpdateVisuals();
                        CompleteMiniGame();
                        return;
                    }
                }

                if (failOnWrongSort && CountTilesInCorrectSpot() == 0)
                {
                    swapCount = 0;
                    PlaySound(resetSound);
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

            ApplyTileSizeClamp(tileRect);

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
        SetPlayerInputAndMovementLocked(false);
        ReportGoalProgress(1);
        RefreshStationsAndUI();
        PlaySound(completeSound);
        LogDebug("Grid sorting completed!");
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
