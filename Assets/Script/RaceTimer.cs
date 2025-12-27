using UnityEngine;
using TMPro;

public class RaceTimer : MonoBehaviour
{
    public TMP_Text timerText;
    public TMP_Text resultText;

    bool running;
    float startTime;
    float currentTime;

    public void StartTimer()
    {
        running = true;
        startTime = Time.time;

        if (resultText != null)
            resultText.text = "";

        Debug.Log("TIMER START");
    }

    public void StopTimer()
    {
        if (!running) return;

        running = false;
        currentTime = Time.time - startTime;

        if (resultText != null)
            resultText.text = "Результат: " + FormatTime(currentTime);
    }

    void Update()
    {
        if (!running) return;

        float t = Time.time - startTime;

        if (timerText != null)
            timerText.text = "Время: " + FormatTime(t);
    }

    string FormatTime(float t)
    {
        int minutes = Mathf.FloorToInt(t / 60f);
        float seconds = t - minutes * 60f;
        return minutes.ToString("00") + ":" + seconds.ToString("00.00");
    }
}