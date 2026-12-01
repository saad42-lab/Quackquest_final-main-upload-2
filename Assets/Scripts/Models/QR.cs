using UnityEngine;
using System;

namespace DashingDuck
{
    [Serializable]
    public class QRData
    {
        public string QRName;
        public bool IsActive;
        public string Content;  // the numeric values inside
        public string uuid;
    }
}



