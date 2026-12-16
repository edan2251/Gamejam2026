using System.Collections.Generic;
using UnityEngine;

public class WaveFront : MonoBehaviour
{
    public RectTransform hitBox;
    public bool Collecting { get; private set; }

    private readonly List<Person> sweptPersons = new();
    private WaveInputData input;
    private float previousDepth;
    private float halfWidth;

    public void Initialize(WaveInputData wave, float width)
    {
        input = wave;
        halfWidth = width * 0.5f;
        previousDepth = 0f;
        hitBox.anchoredPosition = Vector2.zero;
        hitBox.sizeDelta = new Vector2(width, 2f);
        Collecting = true;
    }

    public void SweepTo(float depth)
    {
        if (!Collecting || depth <= previousDepth) return;
        hitBox.anchoredPosition = Vector2.down * depth;
        Transform boardEdge = hitBox.parent;
        int before = sweptPersons.Count;
        foreach (Person person in Person.ActivePersons)
        {
            if (person.currentState != Person.PersonState.Moving) continue;
            Vector2 from = boardEdge.InverseTransformPoint(person.PreviousWorldPosition);
            Vector2 to = boardEdge.InverseTransformPoint(person.rectTransform.position);
            if (!TryContact(from, to, previousDepth, depth, halfWidth, person.ArrivalFraction, out float x)) continue;
            person.HitByWave(hitBox, x);
            sweptPersons.Add(person);
        }
        previousDepth = depth;

        if (sweptPersons.Count == before) return;
        if (GameFeelManager.Instance != null)
            GameFeelManager.Instance.TriggerContact(before > 0);
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlaySFX(SoundManager.Instance.hitImpactClip);
    }

    // 출발선 기준 로컬 -Y가 진행 방향이다. 파도와 사람 중심이 교차한 순간의 가로 위치로 판정한다.
    public static bool TryContact(Vector2 from, Vector2 to, float previous, float depth,
        float halfWidth, float arrival, out float lateral)
    {
        lateral = 0f;
        float gap = -from.y - previous;
        if (gap < -0.001f) return false; // 이미 지나간 물에는 뒤늦게 끌려가지 않는다.

        // 이번 프레임 도중 목표에 도달하면 그 시각까지만 파도를 진행시킨다.
        float end = Mathf.Lerp(previous, depth, Mathf.Min(1f, arrival));
        float after = -to.y - end;
        if (after > 0.001f) return false;

        float t = gap > 0f ? Mathf.Clamp01(gap / Mathf.Max(0.001f, gap - after)) : 0f;
        lateral = Mathf.Lerp(from.x, to.x, t);
        return Mathf.Abs(lateral) <= halfWidth + 0.001f;
    }

    public void ResolveArrival()
    {
        if (!Collecting) return;
        Collecting = false;
        int scoreGained = sweptPersons.Count;
        if (scoreGained == 0) return;

        var walls = DeathWallManager.Instance;
        var ui = UIManager.Instance;
        foreach (Person person in sweptPersons)
        {
            if (person == null || walls == null || !walls.HitsWall(input, person.transform.position)) continue;
            ui.GameOver();
            return;
        }

        ui.AddScore(scoreGained);
        if (GameFeelManager.Instance != null)
            GameFeelManager.Instance.TriggerRescue(transform.position, scoreGained);
        if (walls != null) walls.TriggerWallTransition(ui.currentScore);
    }

    public void CancelWave()
    {
        Collecting = false;
        foreach (Person person in sweptPersons)
            if (person != null) person.Despawn();
        sweptPersons.Clear();
    }
}
