using System;
using UnityEngine;


namespace DashingDuck
{
    [Serializable]
    public class ShopInfo
    {
        public string ShopName;
        public Vector2 CoordinatesOnMap;
        public float Longitude;
        public float Latitude;

        [Tooltip("This transform is used to directly for the camera to change location to, especially for searching and navigation purposed")]
        public Transform CameraPoint;
    }
}