using System.Collections;
using UnityEngine;
using TMPro;

public class UserUIFlow : MonoBehaviour
{
    [Header("UI Panels")]
    public GameObject loginPanel;
    public GameObject countDownPanel;
    public GameObject letsGoPanel;
    public GameObject homePanel;

    [Header("Countdown Text")]
    public TextMeshProUGUI countdownText;  // assign your TMP text here

    [Header("Settings")]
    public float countdownDelay = 1f;      // time between numbers
    public float letsGoDelay = 2.5f;       // how long Lets Go panel stays before Home



    // Call this from your Login button
    public void OnLoginButton()
    {
        // loginPanel.SetActive(false);
        StartCoroutine(StartCountdownRoutine());
    }

    private IEnumerator StartCountdownRoutine()
    {
        countDownPanel.SetActive(true);

        int count = 5;
        while (count > 0)
        {
            countdownText.text = count.ToString();
            yield return new WaitForSeconds(countdownDelay);
            count--;
        }

        // Hide countdown, show Lets Go
        countDownPanel.SetActive(false);
        letsGoPanel.SetActive(true);

        yield return new WaitForSeconds(letsGoDelay);

        // Hide Lets Go, show Home
        letsGoPanel.SetActive(false);
        homePanel.SetActive(true);
    }
}
