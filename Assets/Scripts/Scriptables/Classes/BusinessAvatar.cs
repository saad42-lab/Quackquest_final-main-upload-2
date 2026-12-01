using UnityEngine;

namespace DashingDuck.Scriptables
{
    [CreateAssetMenu(fileName ="New Business Avatar",menuName ="Scriptables/Business/Create New Single Avatar")]
    public class BusinessAvatar : ScriptableObject
    {
        /// <summary>
        /// Avatar index in short
        /// </summary>
        [Tooltip("Mainly used as an index as well so will be starting from 0")]
        public int AvatarID;
        public int AvatarName;  // you can use this as an optional property
        public Sprite AvatarSprite;
    }

}