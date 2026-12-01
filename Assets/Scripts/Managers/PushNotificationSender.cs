using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

public class PushNotificationSender : MonoBehaviour
{
    private const string cloudFunctionUrl = "https://us-central1-YOUR_PROJECT_ID.cloudfunctions.net/sendPushNotification";

    // This function is called when you want to send a notification
    public void SendNotification(string fcmToken, string title, string body)
    {
        StartCoroutine(SendNotificationCoroutine(fcmToken, title, body));
    }

    private IEnumerator SendNotificationCoroutine(string fcmToken, string title, string body)
    {
        var message = new
        {
            token = fcmToken,
            notification = new { title = title, body = body }
        };

        string jsonMessage = JsonUtility.ToJson(message);
        UnityWebRequest request = new UnityWebRequest(cloudFunctionUrl, "POST")
        {
            uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(jsonMessage)),
            downloadHandler = new DownloadHandlerBuffer()
        };

        request.SetRequestHeader("Content-Type", "application/json");

        // Send the request and wait for the response
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Error sending push notification: " + request.error);
        }
        else
        {
            Debug.Log("Notification sent successfully: " + request.downloadHandler.text);
        }
    }
}
