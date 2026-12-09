using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A collapsible section - clicking the header shows or hides the content
// Layout groups ignore inactive children, so everything below moves up when it closes.
public class Accordion : MonoBehaviour
{
    [SerializeField] private Button header;
    [SerializeField] private GameObject content;
    [Tooltip("Optional. An arrow pointing DOWN when unrotated; it turns to point right when closed.")]
    [SerializeField] private RectTransform arrow;
    [Tooltip("Optional. Short text in the header, e.g. how many categories are ticked.")]
    [SerializeField] private TMP_Text summaryLabel;
    [SerializeField] private bool startOpen = false;

    public bool IsOpen { get; private set; }
    public event Action<bool> Toggled;

    private void Awake()
    {
        header.onClick.AddListener(Toggle); //track when the button to open/close the accordion is clicked
        SetOpen(startOpen);
    }

    public void Toggle() => SetOpen(!IsOpen);

    public void SetOpen(bool open)
    {
        IsOpen = open;
        content.SetActive(open);
        if (arrow != null) arrow.localEulerAngles = new Vector3(0f, 0f, open ? 0f : 90f);
        Toggled?.Invoke(open);
    }

    public void SetSummary(string text)
    {
        if (summaryLabel != null) summaryLabel.text = text;
    }
}