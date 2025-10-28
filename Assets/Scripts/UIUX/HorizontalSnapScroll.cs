using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Horizontal snapping for a ScrollRect optimized for equal-size items:
/// - Assumes all items have the same width (and optional same height).
/// - Uses HorizontalLayoutGroup (if present) to read padding/spacing for exact math.
/// - Drag to scroll; on release it snaps to the nearest item.
/// - Optional Prev/Next buttons with auto-disable at edges.
/// - Restores last selected index from GameManager.lastMenuIndex in Start().
/// 
/// Attach to the same GameObject that has a horizontal ScrollRect.
/// </summary>
[RequireComponent(typeof(ScrollRect))]
public class HorizontalSnapScroll : MonoBehaviour, IBeginDragHandler, IEndDragHandler
{
    [Header("Core References")]
    public ScrollRect scrollRect;        // Horizontal ScrollRect
    public RectTransform content;        // scrollRect.content
    public RectTransform viewport;       // scrollRect.viewport

    [Header("Items")]
    [Tooltip("Auto-collect Content's direct children as items")]
    public bool autoCollectItems = true;
    public List<RectTransform> items = new List<RectTransform>();

    [Header("Runtime State")]
    [Tooltip("Index of the currently selected item.")]
    public int currentIndex = 0;
    [Tooltip("Whether the scroll view is currently moving.")]
    public bool isScrolling = false;

    [Header("Snap Behavior")]
    [Tooltip("Velocity threshold (px/s) treated as a flick; advances one more item in that direction")]
    public float flickVelocityThreshold = 800f;
    [Tooltip("Snap tween duration (seconds)")]
    public float snapDuration = 0.18f;

    [Header("UI: Prev/Next Buttons")]
    public Button leftButton;            // Go to previous item
    public Button rightButton;           // Go to next item
    [Tooltip("Auto-toggle buttons when at the edges")]
    public bool autoDisableButtons = true;
    [Tooltip("Also dim buttons when disabled (requires CanvasGroup on each Button)")]
    public bool dimDisabledButtons = true;
    [Range(0f, 1f)] public float disabledAlpha = 0.35f;

    [Header("Equal-Size Optimization")]
    [Tooltip("If true, uses exact math for equal-size items via LayoutGroup padding/spacing + first item width.")]
    public bool equalSizeItems = true;

    public Button playGameButton;
    public AgencyManager agency;

    // Cached layout metrics for equal-size math
    HorizontalLayoutGroup hlg;
    float paddingLeft = 0f;
    float spacing = 0f;
    float itemWidth = 0f;

    // Internal
    Coroutine snapRoutine;
    bool dragging;

    void Awake()
    {
        if (!scrollRect) scrollRect = GetComponent<ScrollRect>();
        if (!content) content = scrollRect.content;
        if (!viewport) viewport = scrollRect.viewport;

        hlg = content ? content.GetComponent<HorizontalLayoutGroup>() : null;
    }

    void Start()
    {
        // Wire buttons
        if (leftButton) leftButton.onClick.AddListener(SnapToPrev);
        if (rightButton) rightButton.onClick.AddListener(SnapToNext);

        playGameButton.onClick.AddListener(PlayGame);

        // Keep button state up to date while scrolling
        scrollRect.onValueChanged.AddListener(_ => UpdateButtons());

        // Build items and layout metrics, then restore last index after layout settles
        CollectItemsIfNeeded();
        RebuildMetrics();
        StartCoroutine(RestorePositionNextFrame());
    }

    void OnEnable()
    {
        CollectItemsIfNeeded();
        RebuildMetrics();
        UpdateButtons();
    }

    void OnDestroy()
    {
        if (leftButton) leftButton.onClick.RemoveListener(SnapToPrev);
        if (rightButton) rightButton.onClick.RemoveListener(SnapToNext);
        scrollRect.onValueChanged.RemoveAllListeners();
    }

    void OnTransformChildrenChanged()
    {
        CollectItemsIfNeeded();
        RebuildMetrics();
    }

    void OnRectTransformDimensionsChange()
    {
        RebuildMetrics();
    }

    IEnumerator RestorePositionNextFrame()
    {
        // Let LayoutGroup/ContentSizeFitter compute sizes first
        yield return null;

        // Force rebuild once to minimize half-pixel drift on first frame (optional)
        // UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(content);

        GameManager gm = FindObjectOfType<GameManager>();
        if (gm != null)
        {
            int idx = Mathf.Clamp(gm.lastMenuIndex, 0, Mathf.Max(0, items.Count - 1));
            SetToIndexImmediate(idx);
        }
        UpdateButtons();
    }

    /// <summary>
    /// Auto-collect direct children of Content as items (active only).
    /// </summary>
    void CollectItemsIfNeeded()
    {
        if (!autoCollectItems || content == null) return;

        items.Clear();
        for (int i = 0; i < content.childCount; i++)
        {
            var rt = content.GetChild(i) as RectTransform;
            if (rt != null && rt.gameObject.activeInHierarchy)
                items.Add(rt);
        }
    }

    /// <summary>
    /// Rebuild cached metrics for equal-size math:
    /// - paddingLeft and spacing from HorizontalLayoutGroup (if any)
    /// - itemWidth from the first child
    /// </summary>
    void RebuildMetrics()
    {
        if (!content) return;

        if (hlg != null)
        {
            paddingLeft = hlg.padding.left;
            spacing = hlg.spacing;
        }
        else
        {
            // Fallback when no HorizontalLayoutGroup: treat padding & spacing as zero
            paddingLeft = 0f;
            spacing = 0f;
        }

        // First item's width (local rect). If missing, fallback to 0 to avoid NaNs.
        itemWidth = (items.Count > 0) ? items[0].rect.width : 0f;
    }

    // ========================= Drag & Snap =========================

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragging = true;
        isScrolling = true;
        playGameButton.interactable = false;
        if (snapRoutine != null) StopCoroutine(snapRoutine);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        dragging = false;
        isScrolling = true;
        playGameButton.interactable = false;
        int targetIndex = GetNearestItemIndex();

        // If velocity is high, advance one more item in the direction of the flick.
        float vx = scrollRect.velocity.x; // Right is positive (content moves opposite)
        if (Mathf.Abs(vx) > flickVelocityThreshold)
        {
            int dir = vx > 0 ? -1 : 1; // content motion is inverse to perceived direction
            targetIndex = Mathf.Clamp(targetIndex + dir, 0, items.Count - 1);
        }

        SnapToIndex(targetIndex);
    }

    /// <summary>
    /// Returns the index whose center is closest to the viewport center.
    /// Uses exact math for equal-size items; falls back to robust world↔local method otherwise.
    /// </summary>
    int GetNearestItemIndex()
    {
        if (items == null || items.Count == 0) return 0;

        if (equalSizeItems && itemWidth > 0f)
        {
            // Viewport center in content local X = -content.anchoredPosition.x + vpW/2
            float vpW = viewport.rect.width;
            float vpCenterX = -content.anchoredPosition.x + vpW * 0.5f;

            // For equal-size items in a row:
            // Left edge of item i = paddingLeft + i * (itemWidth + spacing)
            // Center of item i    = paddingLeft + i * (itemWidth + spacing) + itemWidth/2
            // So index ≈ round((vpCenterX - (paddingLeft + itemWidth/2)) / (itemWidth + spacing))
            float step = itemWidth + spacing;
            int guess = Mathf.RoundToInt((vpCenterX - (paddingLeft + itemWidth * 0.5f)) / Mathf.Max(1e-5f, step));
            return Mathf.Clamp(guess, 0, items.Count - 1);
        }
        else
        {
            // Fallback: robust world↔local calculation (handles variable sizes)
            float vpCenter = GetViewportCenterXInContent();

            int nearest = 0;
            float bestDist = float.MaxValue;

            for (int i = 0; i < items.Count; i++)
            {
                float center = GetItemCenterXInContent(items[i]);
                float d = Mathf.Abs(center - vpCenter);
                if (d < bestDist)
                {
                    bestDist = d;
                    nearest = i;
                }
            }
            return nearest;
        }
    }

    // ========================= Centers (fallback path) =========================

    float GetViewportCenterXInContent()
    {
        Vector3 vpCenterWorld = viewport.TransformPoint(viewport.rect.center);
        Vector3 vpCenterLocalInContent = content.InverseTransformPoint(vpCenterWorld);
        return vpCenterLocalInContent.x;
    }

    float GetItemCenterXInContent(RectTransform item)
    {
        Vector3 itemCenterWorld = item.TransformPoint(item.rect.center);
        Vector3 itemCenterLocalInContent = content.InverseTransformPoint(itemCenterWorld);
        return itemCenterLocalInContent.x;
    }

    // ========================= Snapping =========================

    /// <summary>
    /// Smoothly centers the given index in the viewport. Uses exact equal-size math when possible.
    /// </summary>
    public void SnapToIndex(int index)
    {
        if (items == null || items.Count == 0) return;
        index = Mathf.Clamp(index, 0, items.Count - 1);

        currentIndex = index;

        float targetContentX;

        if (equalSizeItems && itemWidth > 0f)
        {
            // Center of item i in content local X:
            float itemCenter = paddingLeft + index * (itemWidth + spacing) + itemWidth * 0.5f;

            // Viewport center in content local X at target:
            float vpW = viewport.rect.width;
            float vpCenter = vpW * 0.5f;

            // To move content so that itemCenter aligns with vpCenter:
            // content.anchoredPosition.x = -(itemCenter - vpCenter)
            targetContentX = -(itemCenter - vpCenter);
        }
        else
        {
            // Fallback robust method
            float itemCenter = GetItemCenterXInContent(items[index]);
            float vpCenter = GetViewportCenterXInContent();
            targetContentX = -(itemCenter - vpCenter);
        }

        // Clamp to content bounds
        float vpWidth = viewport.rect.width;
        float contentWidth = content.rect.width;
        float min = Mathf.Min(0f, vpWidth - contentWidth);
        float max = 0f;
        targetContentX = Mathf.Clamp(targetContentX, min, max);

        if (snapRoutine != null) StopCoroutine(snapRoutine);
        snapRoutine = StartCoroutine(SmoothSnap(new Vector2(targetContentX, content.anchoredPosition.y)));
    }

    IEnumerator SmoothSnap(Vector2 target)
    {
        scrollRect.inertia = false;
        scrollRect.velocity = Vector2.zero;

        Vector2 start = content.anchoredPosition;
        float t = 0f;

        isScrolling = true;
        playGameButton.interactable = false;

        while (t < snapDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / snapDuration);
            content.anchoredPosition = Vector2.LerpUnclamped(start, target, k);
            yield return null;
        }

        // Round to integer pixels to reduce sub-pixel fuzz (optional but helps with PixelPerfect/CanvasScaler)
        content.anchoredPosition = new Vector2(Mathf.Round(target.x), Mathf.Round(target.y));

        scrollRect.inertia = true;
        snapRoutine = null;

        isScrolling = false;
        playGameButton.interactable = true;

        UpdateButtons();
    }

    /// <summary>
    /// Instantly centers the given index (no animation). Good for restoring position on load.
    /// </summary>
    public void SetToIndexImmediate(int index)
    {
        if (items == null || items.Count == 0) return;
        index = Mathf.Clamp(index, 0, items.Count - 1);

        currentIndex = index;

        float targetContentX;

        if (equalSizeItems && itemWidth > 0f)
        {
            float itemCenter = paddingLeft + index * (itemWidth + spacing) + itemWidth * 0.5f;
            float vpCenter = viewport.rect.width * 0.5f;
            targetContentX = -(itemCenter - vpCenter);
        }
        else
        {
            float itemCenter = GetItemCenterXInContent(items[index]);
            float vpCenter = GetViewportCenterXInContent();
            targetContentX = -(itemCenter - vpCenter);
        }

        float vpWidth = viewport.rect.width;
        float contentWidth = content.rect.width;
        float min = Mathf.Min(0f, vpWidth - contentWidth);
        float max = 0f;
        targetContentX = Mathf.Clamp(targetContentX, min, max);

        if (snapRoutine != null) StopCoroutine(snapRoutine);
        scrollRect.inertia = false;
        scrollRect.velocity = Vector2.zero;

        content.anchoredPosition = new Vector2(Mathf.Round(targetContentX), Mathf.Round(content.anchoredPosition.y));

        scrollRect.inertia = true;
        UpdateButtons();
    }

    // ========================= Public Controls =========================

    public void SnapToNext()
    {
        int i = GetNearestItemIndex();
        SnapToIndex(Mathf.Clamp(i + 1, 0, Mathf.Max(0, items.Count - 1)));
    }

    public void SnapToPrev()
    {
        int i = GetNearestItemIndex();
        SnapToIndex(Mathf.Clamp(i - 1, 0, Mathf.Max(0, items.Count - 1)));
    }

    // ========================= Buttons State =========================

    void UpdateButtons()
    {
        if (!autoDisableButtons || items == null || items.Count == 0) return;

        int i = GetNearestItemIndex();
        bool atFirst = (i <= 0);
        bool atLast = (i >= items.Count - 1);

        if (leftButton) leftButton.interactable = !atFirst;
        if (rightButton) rightButton.interactable = !atLast;

        if (dimDisabledButtons)
        {
            ApplyDim(leftButton, leftButton && !leftButton.interactable);
            ApplyDim(rightButton, rightButton && !rightButton.interactable);
        }
    }

    void ApplyDim(Button btn, bool dim)
    {
        if (!btn) return;
        var cg = btn.GetComponent<CanvasGroup>();
        if (!cg) return;
        cg.alpha = dim ? disabledAlpha : 1f;
    }

    void PlayGame()
    {
        agency.PlayGame(currentIndex);
    }
}
