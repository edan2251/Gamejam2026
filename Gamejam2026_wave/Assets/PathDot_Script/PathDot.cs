using UnityEngine;
using UnityEngine.UI;

public class PathDot : MonoBehaviour
{
    [SerializeField] private Vector2 dashSize = new(26f, 10f);
    [SerializeField] private Color dashColor = new Color32(201, 34, 51, 255);

    public float Progress { get; private set; }
    public PathDot Prefab { get; private set; }

    private Image marker;
    private Sprite goalSprite;
    private Vector2 goalSize;
    private Color goalColor;
    private bool urgent;

    private void Awake()
    {
        marker = GetComponent<Image>();
        goalSprite = marker.sprite;
        goalSize = marker.rectTransform.sizeDelta;
        goalColor = marker.color;
    }

    public void Place(PathDot prefab, Vector2 point, float progress, Quaternion rotation)
    {
        Prefab = prefab;
        Progress = progress;
        urgent = false;
        // 재사용 시 이전 경로의 각도와 도착점의 크기, 스프라이트가 남지 않게 한다.
        bool isGoal = progress >= 1f;
        RectTransform rect = marker.rectTransform;
        rect.anchoredPosition = point;
        rect.localRotation = isGoal ? Quaternion.identity : rotation;
        rect.sizeDelta = isGoal ? goalSize : dashSize;
        rect.localScale = isGoal ? Vector3.one * 1.1f : Vector3.one;
        marker.sprite = isGoal ? goalSprite : null;
        marker.color = isGoal ? goalColor : dashColor;
        gameObject.SetActive(true);
    }

    public void ShowUrgency(float secondsLeft)
    {
        if (secondsLeft > 1.5f) return;
        if (!urgent)
        {
            urgent = true;
            marker.color = new Color(1f, 0.12f, 0.04f);
        }
        float pulse = 0.5f + 0.5f * Mathf.Cos(secondsLeft * Mathf.PI * 5f);
        marker.rectTransform.localScale = Vector3.one * (1.15f + 0.40f * pulse);
    }
}
