using UnityEngine;
using UnityEngine.UI;

public class RawImageTest : MonoBehaviour
{
    void Start()
    {
        RawImage raw = GetComponent<RawImage>();
        raw.texture = Texture2D.whiteTexture;
        raw.color = Color.red;
        raw.enabled = true;

        Debug.Log("[TEST] Assigned RED texture to RawImage!");
    }
}
