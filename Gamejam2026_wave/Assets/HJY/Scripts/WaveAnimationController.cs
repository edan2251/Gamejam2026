using UnityEngine;

public class WaveAnimationController : MonoBehaviour
{
    public int myWaveSize;
    public WaveFront Front { get; private set; }

    // Wave*.anim에서 이동률은 연속으로, 거품 위치는 스프라이트 교체 시점에 갱신한다.
    [SerializeField, HideInInspector] private float travel;
    [SerializeField, HideInInspector] private float foamDepth = 0.06f;
    private RectTransform water;
    private float distance;
    private float imageWidth;
    private bool reachedEnd;
    private bool finished;

    private void Awake()
    {
        water = (RectTransform)transform;
        Front = GetComponentInChildren<WaveFront>(true);
    }

    public void Launch(WaveInputData input, float width, float length)
    {
        // 원본 이미지 1080px 중 물이 그려진 폭은 한 칸과 두 칸용 360px, 세 칸용 990px이다.
        imageWidth = width * 1080f / (myWaveSize == 3 ? 990f : 360f);
        distance = length;
        travel = 0f;
        reachedEnd = finished = false;
        water.sizeDelta = new Vector2(imageWidth, 0f);
        Front.Initialize(input, width);
    }

    private void LateUpdate()
    {
        // 애니메이션 이벤트는 같은 프레임의 스프라이트와 곡선 값이 적용되기 전에 올 수 있다.
        if (Front.Collecting)
        {
            Advance(reachedEnd ? 1f : travel);
            if (reachedEnd) Front.ResolveArrival();
        }
        if (reachedEnd)
        {
            // 점수는 즉시 한 번만 반영하고, 구조된 사람은 정지한 파도 끝에 잠시 남긴다.
            if (GameFeelManager.Instance != null && GameFeelManager.Instance.IsHitStopped) return;
            Front.CancelWave();
            reachedEnd = false;
        }
        if (finished) WavePoolManager.Instance.ReturnToPool(this);
    }

    private void Advance(float fraction)
    {
        float depth = Mathf.Clamp01(fraction) * distance;
        // 위쪽 피벗은 출발선에 고정하고, 흰 물거품과 판정선을 같은 거리로 이동한다.
        water.sizeDelta = new Vector2(imageWidth, depth / Mathf.Max(0.01f, foamDepth));
        Front.SweepTo(depth);
    }

    public void WaveEnd() => reachedEnd = true;

    public void OnAnimationFinished() => finished = true;
}
