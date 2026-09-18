using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DataEntryUI : MonoBehaviour
{
    [SerializeField] private TMP_Text title;
    [SerializeField] private TMP_Text average;
    [SerializeField] private TMP_Text standardDeviation;
    [SerializeField] private TMP_Text sampleSize;
    [SerializeField] private Button timeButton;

    public void OnTimeButtonClick(Func<Task> callback)
    {
        timeButton?.onClick.AddListener(async () => {
            string startingText = title?.text;
            title?.SetText($"<color=yellow>{title.text} (Timing)</color>");
            timeButton.interactable = false;

            await callback();

            title?.SetText($"{startingText}");
            timeButton.interactable = true;
        });
    }

    public void RemoveListeners()
    {
        timeButton.onClick.RemoveAllListeners();
    }

    public void SetAvg(double avg)
    {
        average?.SetText($"Avg: {avg:F4} ms");
    }

    public void SetSD(double sd)
    {
        standardDeviation?.SetText($"SD: {sd:F4} ms");
    }

    public void SetSampleSize(int size)
    {
        sampleSize?.SetText($"Sample: {size}");
    }
}
