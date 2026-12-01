using UnityEngine;

namespace DashingDuck.Scriptables
{
    [CreateAssetMenu(fileName = "New Business Avatar Collection", menuName = "Scriptables/Business/Create New Business Avatar Collection")]
    public class BusinessAvatarCollection : ScriptableObject
    {
        [SerializeField] private BusinessAvatar[] _businessAvatars;

        public BusinessAvatar[] GetAllBusinessAvatars() => _businessAvatars;
        public BusinessAvatar GetBusinessAvatarByID(int id) => _businessAvatars.Where(avatar => avatar.AvatarID == id)?.FirstOrDefault();


        public Sprite[] TestSprites;


        [ContextMenu("Create IDs")]
        void Create()
        {
            for (int i = 0; i < _businessAvatars.Length; i++)
            {
                var businessAvatar = _businessAvatars[i];
                businessAvatar.AvatarID = i;
                businessAvatar.AvatarSprite = TestSprites[i];
            }
        }
    }

}