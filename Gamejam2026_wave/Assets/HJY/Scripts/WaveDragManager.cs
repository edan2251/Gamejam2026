using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class WaveDragManager : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("References")]
    public RectTransform gridRect;
    public RectTransform dragLine;
    public WaveAnimationSpawn waveSpawner;
    public ManaManager manaManager;
    [SerializeField] private Image lanePreview;

    [Header("Settings")]
    [Tooltip("각 칸에서 선택에 필요한 최소 드래그 비율")]
    [Range(0.01f, 1f)] public float snapThreshold = 0.55f;
    public float lineThickness = 30f;
    public bool reverseXIndex;
    public bool reverseYIndex;

    public bool IsDragging { get; private set; }
    private int pointerId;
    private SpawnEdge currentEdge;
    private Vector2 start;
    private WaveInputData selection;
    private bool CanDrag => UIManager.Instance != null && UIManager.Instance.isGameActive;
    private bool Horizontal => currentEdge == SpawnEdge.Top || currentEdge == SpawnEdge.Bottom;

    public void CancelDrag()
    {
        if (IsDragging && manaManager != null) manaManager.ManaChanged -= UpdatePreviewColor;
        IsDragging = false;
        selection = default;
        if (dragLine != null) dragLine.gameObject.SetActive(false);
        if (lanePreview != null) lanePreview.gameObject.SetActive(false);
    }

    private void OnDisable() => CancelDrag();

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) CancelDrag();
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (!CanDrag || IsDragging) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                gridRect, data.pressPosition, data.pressEventCamera, out start)) return;
        pointerId = data.pointerId;
        currentEdge = Mathf.Abs(data.delta.x) > Mathf.Abs(data.delta.y)
            ? (start.y > gridRect.rect.center.y ? SpawnEdge.Top : SpawnEdge.Bottom)
            : (start.x > gridRect.rect.center.x ? SpawnEdge.Right : SpawnEdge.Left);
        IsDragging = true;
        manaManager.ManaChanged += UpdatePreviewColor;
        dragLine.gameObject.SetActive(true);
        OnDrag(data);
    }

    public void OnDrag(PointerEventData data)
    {
        if (!IsDragging || data.pointerId != pointerId || !CanDrag) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                gridRect, data.position, data.pressEventCamera, out Vector2 end)) return;

        var size = new Vector2(waveSpawner.BoardWidth, waveSpawner.BoardHeight);
        var offset = gridRect.rect.center;
        bool horizontal = Horizontal;
        float a = horizontal ? start.x - offset.x : offset.y - start.y;
        float b = horizontal ? end.x - offset.x : offset.y - end.y;
        float lane = (horizontal ? size.x : size.y) / 3f;
        selection = SelectLanes(a / lane + 1.5f, b / lane + 1.5f);

        float side = currentEdge == SpawnEdge.Top || currentEdge == SpawnEdge.Right ? 0.5f : -0.5f;
        dragLine.pivot = new Vector2(0.5f, 0.5f);
        dragLine.localRotation = Quaternion.identity;
        dragLine.anchoredPosition = horizontal
            ? new Vector2((a + b) * 0.5f, side * size.y)
            : new Vector2(side * size.x, -(a + b) * 0.5f);
        dragLine.sizeDelta = horizontal ? new Vector2(Mathf.Abs(b - a), lineThickness)
                                       : new Vector2(lineThickness, Mathf.Abs(b - a));

        // 미리보기와 실제 발사에 같은 선택 결과를 사용한다.
        lanePreview.gameObject.SetActive(selection.waveSize > 0);
        if (selection.waveSize == 0) return;
        float center = (selection.laneIndex + selection.waveSize * 0.5f - 1.5f) * lane;
        var preview = lanePreview.rectTransform;
        preview.anchoredPosition = horizontal ? new Vector2(center, 0f) : new Vector2(0f, -center);
        preview.sizeDelta = horizontal ? new Vector2(lane * selection.waveSize, size.y)
                                       : new Vector2(size.x, lane * selection.waveSize);
        UpdatePreviewColor();
    }

    private WaveInputData SelectLanes(float a, float b)
    {
        int first = 3, last = -1;
        float min = Mathf.Min(a, b), max = Mathf.Max(a, b);
        for (int i = 0; i < 3; i++)
        {
            float overlap = Mathf.Min(max, i + 1f) - Mathf.Max(min, i);
            if (overlap < snapThreshold) continue;
            first = Mathf.Min(first, i);
            last = i;
        }

        if (last < 0) return default;
        return new WaveInputData
        {
            edge = currentEdge,
            waveSize = last - first + 1,
            laneIndex = (Horizontal ? reverseXIndex : reverseYIndex) ? 2 - last : first
        };
    }

    private void UpdatePreviewColor()
    {
        lanePreview.color = manaManager.currentMana >= selection.waveSize
            ? new Color(0.08f, 0.58f, 1f, 0.26f)
            : new Color(1f, 0.17f, 0.08f, 0.26f);
    }

    public void OnEndDrag(PointerEventData data)
    {
        if (!IsDragging || data.pointerId != pointerId) return;
        var input = selection;
        CancelDrag();
        if (!CanDrag || input.waveSize == 0 || !manaManager.UseMana(input.waveSize)) return;
        waveSpawner.SpawnWave(input);
    }
}
