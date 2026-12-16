using UnityEngine;

public class WaveAnimationSpawn : MonoBehaviour
{
    public RectTransform waveContainer;
    public RectTransform[] columnPositions;
    public RectTransform[] rowPositions;

    public float BoardWidth => Mathf.Abs(columnPositions[2].anchoredPosition.x - columnPositions[0].anchoredPosition.x) * 1.5f;
    public float BoardHeight => Mathf.Abs(rowPositions[2].anchoredPosition.y - rowPositions[0].anchoredPosition.y) * 1.5f;

    public void SpawnWave(WaveInputData input)
    {
        int first = input.laneIndex;
        int last = first + input.waveSize - 1;
        bool vertical = input.edge == SpawnEdge.Top || input.edge == SpawnEdge.Bottom;
        var lanes = vertical ? columnPositions : rowPositions;
        Vector2 center = (lanes[first].anchoredPosition + lanes[last].anchoredPosition) * 0.5f;
        float width = (vertical ? BoardWidth : BoardHeight) * input.waveSize / 3f;
        float length = vertical ? BoardHeight : BoardWidth;

        float angle = input.edge switch
        {
            SpawnEdge.Bottom => 180f,
            SpawnEdge.Left => 90f,
            SpawnEdge.Right => -90f,
            _ => 0f
        };
        Quaternion rotation = Quaternion.Euler(0, 0, angle);
        Vector2 origin = center + (Vector2)(rotation * Vector3.up) * (length * 0.5f);
        WavePoolManager.Instance.SpawnFromPool(input, waveContainer, origin, rotation, width, length);
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlaySFX(SoundManager.Instance.waveLaunchClip);
    }
}
