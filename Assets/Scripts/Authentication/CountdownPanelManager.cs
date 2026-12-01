using UnityEngine;
using TMPro;
using System.Collections;
using DG.Tweening;

public class CountdownPanelManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject countdownPanel;
    public GameObject letsGoPanel;
    public GameObject homePanel;

    [Header("UI Elements")]
    public TextMeshProUGUI countdownText;

    [Header("Settings")]
    public int startCount = 5;
    public float interval = 1f;
    public float letsGoDuration = 3f;

    private bool isRunning = false;

    private void OnEnable()
    {
        // Check if this GameObject IS the countdown panel itself
        // or if countdownPanel is active
        if (gameObject == countdownPanel || countdownPanel.activeSelf)
        {
            StartCountdownIfNeeded();
        }
    }

    private void Update()
    {
        // If some other script activates countdownPanel during play
        // detect it and start countdown automatically
        if (countdownPanel.activeSelf && !isRunning)
        {
            StartCountdownIfNeeded();
        }
    }

    private void StartCountdownIfNeeded()
    {
        if (!isRunning)
            StartCoroutine(StartCountdownSequence());
    }

    private IEnumerator StartCountdownSequence()
    {
        isRunning = true;

        countdownPanel.SetActive(true);
        letsGoPanel.SetActive(false);
        homePanel.SetActive(false);

        for (int i = startCount; i > 0; i--)
        {
            countdownText.text = i.ToString();
            PlayNumberPop();
            yield return new WaitForSeconds(interval);
        }

        countdownPanel.SetActive(false);
        letsGoPanel.SetActive(true);
        yield return new WaitForSeconds(letsGoDuration);

        letsGoPanel.SetActive(false);
        homePanel.SetActive(true);

        isRunning = false;
    }

    private void PlayNumberPop()
    {
        if (countdownText == null) return;

        var t = countdownText.rectTransform;
        t.DOKill();
        countdownText.DOKill();
        t.localScale = Vector3.one * 0.45f;
        countdownText.alpha = 0.35f;
        t.DOScale(1f, 0.4f).SetEase(Ease.OutBack);
        countdownText.DOFade(1f, 0.2f);
    }
}
