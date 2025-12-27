using UnityEngine;

public class RaceTrigger : MonoBehaviour
{
    public enum TriggerType { Start, Finish }
    public TriggerType type;

    public RaceTimer timer;
    public string playerTag = "Player";

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag)) return;

        if (type == TriggerType.Start) timer.StartTimer();
        if (type == TriggerType.Finish) timer.StopTimer();
    }
}
