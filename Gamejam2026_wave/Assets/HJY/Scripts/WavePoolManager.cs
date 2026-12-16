using System.Collections.Generic;
using UnityEngine;

public class WavePoolManager : MonoBehaviour
{
    // 싱글톤(Singleton)으로 만들어 어디서든 쉽게 접근할 수 있게 합니다.
    public static WavePoolManager Instance { get; private set; }

    [Header("Wave Prefabs (UI)")]
    [Tooltip("0: 1칸, 1: 2칸, 2: 3칸 프리팹을 순서대로 넣어주세요")]
    public GameObject[] wavePrefabs;

    [Header("Pool Settings")]
    [Tooltip("게임 시작 시 미리 만들어둘 파도 개수")]
    public int initialPoolSize = 5;

    // 파도 크기(int)별로 대기열(Queue)을 관리하는 딕셔너리
    private readonly Dictionary<int, Queue<WaveAnimationController>> pools = new();
    private readonly List<WaveAnimationController> activeWaves = new();

    private void Awake()
    {
        Instance = this;
        for (int size = 1; size <= wavePrefabs.Length; size++)
        {
            var pool = new Queue<WaveAnimationController>();
            for (int j = 0; j < initialPoolSize; j++)
                pool.Enqueue(CreateWave(size));
            pools.Add(size, pool);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private WaveAnimationController CreateWave(int size)
    {
        GameObject wave = Instantiate(wavePrefabs[size - 1], transform);
        wave.SetActive(false);
        return wave.GetComponent<WaveAnimationController>();
    }

    public void SpawnFromPool(WaveInputData input, Transform parent, Vector2 position, Quaternion rotation, float width, float length)
    {
        if (!pools.TryGetValue(input.waveSize, out var pool)) return;
        var wave = pool.Count > 0 ? pool.Dequeue() : CreateWave(input.waveSize);
        var rect = (RectTransform)wave.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.localRotation = rotation;
        rect.localScale = Vector3.one;
        activeWaves.Add(wave);
        wave.gameObject.SetActive(true);
        wave.Launch(input, width, length);
    }

    public void ReturnToPool(WaveAnimationController wave)
    {
        if (!activeWaves.Remove(wave)) return;
        wave.Front.CancelWave();
        wave.gameObject.SetActive(false);
        wave.transform.SetParent(transform, false);
        pools[wave.myWaveSize].Enqueue(wave);
    }

    public bool HasTravellingWave()
    {
        foreach (var wave in activeWaves)
            if (wave.Front.Collecting) return true;
        return false;
    }

    public void ReturnAll()
    {
        for (int i = activeWaves.Count - 1; i >= 0; i--)
            ReturnToPool(activeWaves[i]);
    }
}
