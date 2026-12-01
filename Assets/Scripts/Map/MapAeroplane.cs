using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class MapAeroplane : MonoBehaviour
    {
        [SerializeField] private TMP_Text _text;
        [SerializeField] private SpriteRenderer _spriteRenderer;
        [SerializeField] private float _speed = 2f;
        [SerializeField] private float _yOffset = 0f;
        [SerializeField] private Vector2 _direction = Vector2.left;

        private Vector3 _startLocalPosition;
        private bool _isMoving = false;

        [SerializeField] private SpriteRenderer _dynamicSprite;
        [SerializeField] private AudioSource _planeAudio;

        private BroadcastPopupInfo _currentBroadcastInfo;

        private void Start()
        {
            // Store local position relative to parent camera
            _startLocalPosition = transform.localPosition + new Vector3(0f, _yOffset, 0f);
            transform.localPosition = _startLocalPosition;
            _planeAudio.playOnAwake = false;
            _planeAudio.Stop();
        }

        public void SetUI_MapAeroplane(BroadcastPopupInfo broadcastInfo, bool display = true)
        {
            if (display == false)
            {
                _isMoving = false;
                transform.localPosition = _startLocalPosition;
                _planeAudio.Stop();
                return;
            }

            _currentBroadcastInfo = broadcastInfo;

            _text.text = broadcastInfo.BroadcastPopupMsg;
            _planeAudio.Play();
            _isMoving = true;
        }

        public void SetUI_DynamicImg(Texture2D texture)
        {
            if (texture == null) return;

            _dynamicSprite.sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f)
            );
        }

        private void Update()
        {
            if (!_isMoving) return;
            transform.localPosition += (Vector3)_direction.normalized * _speed * Time.deltaTime;
        }


        public async void OnClickAeroplaneImg()
        {
            // we need a panel so we can open it up and then use the secondary img there
            var imageDisplayUI = CitySimulatorUIManager.Instance.GetImageDisplayUI();
            var loadingUI = CitySimulatorUIManager.Instance.GetLoadingUI();

            loadingUI.SetUI_Loading("Loading image...", true);

            // now use the exact matching broadcast info from the static disctionary
            //var matchingBroadcastInfo = Gameplay.BroadcastingTexturesDictionary[_currentBroadcastInfo.ImageIndexSecondary];
            var texture2D = await SocialLoginManager.Instance.DownloadTexture(_currentBroadcastInfo.ImageIndexSecondary);

            if (texture2D == null)
            {
                loadingUI.SetUI_Loading("Couldn't load the image, try again in a few minutes...", true);
                await UniTask.WaitForSeconds(1.5f);
                loadingUI.SetUI_Loading("", false);
                return;
            }

            // apply to the image display UI
            imageDisplayUI.SetUI_ImageDisplay(_currentBroadcastInfo, texture2D, true);
            loadingUI.SetUI_Loading("", false);

            _isMoving = false;

        }

        public void OnClickClsoe()
        {
            // this would be called when image display is turned off so we get this thing moving again
            _isMoving = true;
        }



        private void OnDrawGizmos()
        {
            Vector3 gizmoStart = transform.position + new Vector3(0f, _yOffset, 0f);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(gizmoStart, 0.2f);

            Gizmos.color = Color.green;
            Vector3 directionEnd = gizmoStart + (Vector3)_direction.normalized * 2f;
            Gizmos.DrawLine(gizmoStart, directionEnd);

            Vector3 arrowRight = Quaternion.Euler(0, 0, 135) * (Vector3)_direction.normalized * 0.4f;
            Vector3 arrowLeft = Quaternion.Euler(0, 0, -135) * (Vector3)_direction.normalized * 0.4f;
            Gizmos.DrawLine(directionEnd, directionEnd + arrowRight);
            Gizmos.DrawLine(directionEnd, directionEnd + arrowLeft);

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, gizmoStart);
        }
    }
}