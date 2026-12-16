using System.Collections.Generic;
using UnityEngine;

// 이동은 Update에서, 같은 프레임의 파도 판정이 끝난 뒤 도착 처리는 LateUpdate에서 한다.
[DefaultExecutionOrder(100)]
public class Person : MonoBehaviour
{
    public enum PersonState { Moving, Swept }
    public PersonState currentState { get; private set; } = PersonState.Moving;
    public static readonly List<Person> ActivePersons = new();

    public RectTransform rectTransform;
    [SerializeField, Min(1f)] private float maxMoveSpeed = 180f;
    [SerializeField] private PathDot pathDotPrefab;
    [SerializeField, Min(1f)] private float dotSpacing = 45f;
    [SerializeField] private Animator animator;
    [SerializeField, Min(1f)] private float strideLength = 104f;

    private static readonly int Direction = Animator.StringToHash("Direction");
    private static readonly int[] WalkStates =
    {
        Animator.StringToHash("Base Layer.Walk_0"), // 왼쪽 아래
        Animator.StringToHash("Base Layer.Walk_1"), // 오른쪽 아래
        Animator.StringToHash("Base Layer.Walk_2"), // 오른쪽 위
        Animator.StringToHash("Base Layer.Walk_3")  // 왼쪽 위
    };

    private PersonSpawnManager spawnManager;
    private readonly List<PathDot> myDots = new(32);
    private int nextDot;
    private Vector2 start, goal;
    private Vector3 previousPosition;
    private float speed, progress, pathLength;

    public Vector3 PreviousWorldPosition => rectTransform.parent.TransformPoint(previousPosition);
    public float ArrivalFraction { get; private set; } = float.PositiveInfinity;

    private void Awake()
    {
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
    }

    private void OnEnable() => ActivePersons.Add(this);

    private void OnDisable()
    {
        ActivePersons.Remove(this);
        ClearMyDots();
    }

    public void SetTarget(RectTransform destination, PersonSpawnManager manager, float speedMultiplier)
    {
        ClearMyDots();
        spawnManager = manager;
        previousPosition = rectTransform.localPosition;
        start = rectTransform.anchoredPosition;
        goal = destination.anchoredPosition;
        Vector2 delta = goal - start;
        pathLength = Mathf.Max(1f, delta.magnitude);
        speed = maxMoveSpeed * speedMultiplier;
        progress = 0f;
        ArrivalFraction = float.PositiveInfinity;

        // 한 주기는 0.5초, 좌우 두 걸음이다. 보폭은 유지하고 이동 속도에 맞춰 재생한다.
        if (animator != null)
        {
            animator.speed = speed * 0.5f / strideLength;
            bool right = delta.x > 0f;
            int facing = delta.y > 0f ? (right ? 2 : 3) : (right ? 1 : 0);
            animator.SetInteger(Direction, facing);
            animator.Play(WalkStates[facing], 0, Random.value);
        }

        if (pathDotPrefab == null) return;
        // 사람과 점선 모두 같은 두 지점을 잇는 직선 위에 둔다.
        int count = Mathf.Max(1, Mathf.RoundToInt(pathLength / dotSpacing));
        Quaternion rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        for (int i = 1; i <= count; i++)
        {
            float t = (float)i / count;
            myDots.Add(manager.GetDot(pathDotPrefab, rectTransform.parent, Vector2.Lerp(start, goal, t), t, rotation));
        }
    }

    private void Update()
    {
        if (speed <= 0f || currentState != PersonState.Moving) return;
        previousPosition = rectTransform.localPosition;
        float step = speed * Time.deltaTime / pathLength;
        if (step <= 0f) return;

        if (progress + step >= 1f) ArrivalFraction = Mathf.Clamp01((1f - progress) / step);
        progress = Mathf.Min(1f, progress + step);
        rectTransform.anchoredPosition = Vector2.Lerp(start, goal, progress);

        // 끝점만 도착 직전까지 남긴다. 이미 지난 점은 다음 경로에 재사용한다.
        while (nextDot < myDots.Count - 1 && myDots[nextDot].Progress <= progress + 50f / pathLength)
            spawnManager.ReturnDot(myDots[nextDot++]);
        if (myDots.Count > 0)
            myDots[myDots.Count - 1].ShowUrgency((1f - progress) * pathLength / speed);
    }

    private void LateUpdate()
    {
        if (currentState != PersonState.Moving || progress < 1f) return;
        Despawn();
        if (UIManager.Instance != null) UIManager.Instance.OnPersonMissed();
    }

    public void HitByWave(Transform crest, float lateralPosition)
    {
        currentState = PersonState.Swept;
        ClearMyDots();
        if (animator != null) animator.speed = 0f;
        rectTransform.SetParent(crest, true);
        rectTransform.localPosition = new Vector3(lateralPosition, 0f, 0f);
    }

    public void Despawn()
    {
        gameObject.SetActive(false);
        if (currentState == PersonState.Swept) transform.SetParent(null, false);
        Destroy(gameObject);
    }

    private void ClearMyDots()
    {
        if (spawnManager != null)
        {
            for (int i = nextDot; i < myDots.Count; i++)
                if (myDots[i] != null) spawnManager.ReturnDot(myDots[i]);
        }
        nextDot = 0;
        myDots.Clear();
    }
}
