using UnityEngine;
using DG.Tweening;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public class GameFeelManager : MonoBehaviour
{
    public static GameFeelManager Instance { get; private set; }

    [Header("Hit Stop Settings")]
    [Min(0f)] public float hitStopDuration = 0.065f;
    [Min(0f)] public float rescueStopDuration = 0.09f;

    public bool IsHitStopped => resumeAt > 0d;
    private double resumeAt;
    private float previousTimeScale;
    private Tween boardMotion;

    [Header("Shake Target")]
    public RectTransform targetToShake;

    [Header("Shake Settings")]
    public float shakeDuration = 0.2f;
    public float shakeStrength = 50f;
    public int shakeVibrato = 15;

    [Header("Distortion Settings")]
    public Volume distortionVolume;
    public float distortionDuration = 0.5f;

    [Header("Game Over Flash Settings")]
    public UnityEngine.UI.Image flashOverlay; // 배경 캔버스에 넣을 번쩍이는 이미지
    public float flashInDuration = 0.05f;
    public float flashOutDuration = 1.0f;
    public Color flashColor = new Color(1f, 0.9f, 0.7f, 1f); // 태양빛 같은 뜨거운 색

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        if (distortionVolume != null)
        {
            distortionVolume.weight = 0f;
        }
    }

    private void Update()
    {
        if (IsHitStopped && Time.unscaledTimeAsDouble >= resumeAt) ResumeTime();
    }

    private void OnDisable()
    {
        ResumeTime();
        boardMotion?.Kill(true);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void ResumeTime()
    {
        if (!IsHitStopped) return;
        resumeAt = 0d;
        Time.timeScale = previousTimeScale;
    }

    // 같은 프레임에 여러 파도가 닿으면 가장 긴 정지만 적용한다.
    private void Hold(float seconds)
    {
        if (!isActiveAndEnabled || seconds <= 0f) return;
        if (!IsHitStopped)
        {
            if (Time.timeScale <= 0f) return;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }
        resumeAt = System.Math.Max(resumeAt, Time.unscaledTimeAsDouble + seconds);
    }

    public void TriggerContact(bool followUp)
    {
        // 연속 구조도 각각 손맛을 주되, 뒤따르는 접촉은 짧게 끊는다.
        if (IsHitStopped) return;
        Hold(hitStopDuration * (followUp ? 0.7f : 1f));
    }

    public void TriggerRescue(Vector3 impactPos, int count)
    {
        int extra = Mathf.Clamp(count - 1, 0, 3);
        Hold(rescueStopDuration * (1f + 0.1f * extra));
        TriggerShake(1f + count * 0.3f, impactPos);
    }

    private void TriggerShake(float intensityMultiplier, Vector3 impactPos)
    {
        if (targetToShake != null)
        {
            targetToShake.DOComplete();
            boardMotion = targetToShake.DOShakeAnchorPos(shakeDuration, shakeStrength * intensityMultiplier, shakeVibrato)
                .SetUpdate(true);
        }

        if (distortionVolume != null && distortionVolume.profile != null)
        {
            DOTween.Kill(distortionVolume);

            if (distortionVolume.profile.TryGet<LensDistortion>(out var lensDistortion))
            {
                if (Camera.main != null)
                {
                    // 게임 월드 좌표를 화면 비율(0~1) 좌표로 변환하여 왜곡 중심(Center)에 넣습니다.
                    Vector2 viewportPos = Camera.main.WorldToViewportPoint(impactPos);
                    lensDistortion.center.value = viewportPos;
                }
            }

            float targetWeight = Mathf.Clamp01(0.7f + (intensityMultiplier * 0.1f));
            distortionVolume.weight = targetWeight;

            DOTween.To(() => distortionVolume.weight, x => distortionVolume.weight = x, 0f, distortionDuration)
                   .SetTarget(distortionVolume)
                   .SetUpdate(true)
                   .SetEase(Ease.OutCirc);
        }
    }

    public void TriggerGameOverFeel()
    {
        Hold(0.2f);
        TriggerShake(2f, Camera.main != null ? Camera.main.transform.position : Vector3.zero);

        if (flashOverlay != null)
        {
            flashOverlay.DOKill();
            flashOverlay.gameObject.SetActive(true);
            flashOverlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0f); // 투명에서 시작

            // SetUpdate(true)를 넣어야 역경직(시간정지) 중에도 번쩍입니다!
            flashOverlay.DOFade(flashColor.a, flashInDuration).SetUpdate(true)
                        .OnComplete(() =>
                        {
                            flashOverlay.DOFade(0f, flashOutDuration).SetUpdate(true)
                                        .OnComplete(() => flashOverlay.gameObject.SetActive(false));
                        });
        }
    }
}
