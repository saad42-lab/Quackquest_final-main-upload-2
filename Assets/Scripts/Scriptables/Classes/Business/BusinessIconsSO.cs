using UnityEngine;

namespace DashingDuck.Scriptables
{
    [CreateAssetMenu(fileName = "New Business Icon Set", menuName = "Scriptables/Business/New Icon Set")]
    public class BusinessIconsSO : ScriptableObject
    {
        [SerializeField] Sprite[] _icons;
        public Sprite[] GetAllIcons()=>_icons;

        public bool TryGetIcon(string indexRaw, out Sprite sprite)
        {
            sprite = null;
            if (_icons == null || string.IsNullOrEmpty(indexRaw))
                return false;

            if (!int.TryParse(indexRaw, out int index) || index < 0 || index >= _icons.Length)
                return false;

            sprite = _icons[index];
            return sprite != null;
        }


    }

}