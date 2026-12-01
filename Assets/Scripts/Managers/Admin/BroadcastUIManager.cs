using Cysharp.Threading.Tasks;
using DashingDuck.UI;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.Admin
{
    public class BroadcastUIManager : MonoBehaviour
    {
        public static BroadcastUIManager Instance;

        [SerializeField] private Button _broadCastBtn;

        private Texture2D _mainTexture;
        private Texture2D _mainTextureSecondary;

        [SerializeField] private int _maxBroadcasts = 3;

        [SerializeField] private UI_BroadcastDeletion _broadcastDeletionUI;
        public UI_BroadcastDeletion GetBroadcastDeletionUI() => _broadcastDeletionUI;


        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            _broadCastBtn.onClick.RemoveAllListeners();
            _broadCastBtn.onClick.AddListener(OnClickBroadcast);
        }


        #region Listeners

        public async void OnClickDeleteBroadcasts()
        {
            var loadingUI = AdminUIManager.Instance.LoadingUI;
            loadingUI.SetUI_Loading("Loading broadcasts...", true);

            var broadcastModelsist = await SocialLoginManager.Instance.FetchBroadcastingPopupData();

            if (broadcastModelsist == null || broadcastModelsist.Count == 0)
            {
                loadingUI.SetUI_Loading("No broadcasts found...", true);
                await UniTask.WaitForSeconds(1.5f);
                loadingUI.SetUI_Loading("", false);
                return;
            }

            loadingUI.SetUI_Loading("", false);

            List<BroadcastPopupInfo> infoList = new List<BroadcastPopupInfo>();

            foreach (var model in broadcastModelsist)
            {
                infoList.Add(JsonHelper.ToJson<BroadcastPopupInfo>(model.broadcastPopupData));
            }

            _broadcastDeletionUI.SetUI_BroadcastDeletion(infoList, true);
        }

        public void OnClickUploadSecondayImg()
        {
            CustomFilePicker.Instance.PickImage((mainTexture, msg) =>
           {
               if (mainTexture == null) return;

               _mainTextureSecondary = ResizeTexture(mainTexture, 512, 512);

               Image uploadingImg = AdminUIManager.Instance.BroadcastSetupUI.GetUploadingFileImgSecondary();

               uploadingImg.sprite = Sprite.Create(
                   _mainTextureSecondary,
                   new Rect(0, 0, _mainTextureSecondary.width, _mainTextureSecondary.height),
                   new Vector2(0.5f, 0.5f)
               );

               uploadingImg.type = Image.Type.Simple;
               uploadingImg.preserveAspect = true;
           }, (errMsg) => { });
        }

        public void OnClickUploadImg()
        {
            CustomFilePicker.Instance.PickImage((mainTexture, msg) =>
            {
                if (mainTexture == null) return;

                _mainTexture = ResizeTexture(mainTexture, 512, 512);

                Image uploadingImg = AdminUIManager.Instance.BroadcastSetupUI.GetUploadingFileImg();

                uploadingImg.sprite = Sprite.Create(
                    _mainTexture,
                    new Rect(0, 0, _mainTexture.width, _mainTexture.height),
                    new Vector2(0.5f, 0.5f)
                );

                uploadingImg.type = Image.Type.Simple;
                uploadingImg.preserveAspect = true;
            }, (errMsg) => { });
        }

        private Texture2D ResizeTexture(Texture2D source, int targetWidth, int targetHeight)
        {
            RenderTexture rt = RenderTexture.GetTemporary(targetWidth, targetHeight);
            Graphics.Blit(source, rt);

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;

            Texture2D result = new Texture2D(targetWidth, targetHeight);
            result.ReadPixels(new Rect(0, 0, targetWidth, targetHeight), 0, 0);
            result.Apply();

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);

            return result;
        }

        /// <summary>
        /// What happens when the user clicks on the broadcast btn...
        /// </summary>
        async void OnClickBroadcast()
        {
            // open up a UI event, something like field input/braodcastSetupUI and ask for a broadcast msg
            var broadcastSetupUI = AdminUIManager.Instance.BroadcastSetupUI;
            var confirmUI = AdminUIManager.Instance.ConfirmUI;
            var loadingUI = AdminUIManager.Instance.LoadingUI;

            // first check if we can broadcast or not
            var canBroadcast = await CanBroadcast(_maxBroadcasts);
            if (canBroadcast == false)
            {
                Debug.Log($"Yes we cannot broadcast");
                confirmUI.SetUI_Confirm(isConfirmed => { },
                    $"Sorry but you already have {_maxBroadcasts} broadcasts, delete one and then broadcast again...",
                    true);
                return;
            }


            broadcastSetupUI.SetUI_BroadcastSetup(async (broadcastInfo) =>
            {
                if (broadcastInfo.DisplayBroadcasterNickname && string.IsNullOrEmpty(broadcastInfo.BroadcasterNickname))
                {
                    // we need to show a warning to the user
                    loadingUI.SetUI_Loading("Broadcasting your message...", false);
                    confirmUI.SetUI_Confirm(isConfirmed => { },
                        "You have checked the display 'show broadcaster nickname' box but your nickname field is empty",
                        true);

                    return;
                }

                if (_mainTexture == null)
                {
                    // we need to show a warning to the user
                    loadingUI.SetUI_Loading("...", false);
                    confirmUI.SetUI_Confirm(isConfirmed => { },
                        "Please upload an image for your broadcast",
                        true);

                    return;
                }

                if (_mainTextureSecondary == null)
                {
                    // we need to show a warning to the user
                    loadingUI.SetUI_Loading("...", false);
                    confirmUI.SetUI_Confirm(isConfirmed => { },
                        "Please upload a secondary image for your broadcast",
                        true);

                    return;
                }

                // using a wide index for storing the reference of the image, so we can extract this image later on by this index
                var randomIndex = UnityEngine.Random.Range(0, 1000);
                var fileName = $"BroadcastFile_{randomIndex}";
                var fileNameSecondary = $"{fileName}_secondary";

                // now upload the file as well
                var isUploaded =
                    await SocialLoginManager.Instance.UploadTexture(_mainTexture, fileName);

                var isUploadedSecondary = await SocialLoginManager.Instance.UploadTexture(_mainTextureSecondary, fileNameSecondary);

                if (isUploaded == false)
                {
                    // we need to show a warning to the user
                    loadingUI.SetUI_Loading("...", false);
                    confirmUI.SetUI_Confirm(isConfirmed => { },
                        "Couldn't upload the file, try again in a few minutes...",
                        true);

                    return;
                }


                // now save inside the backend
                // List<BroadcastPoppInfo> tempInfoList = new List<BroadcastPoppInfo>();
                // tempInfoList.Add(broadcastInfo);
                broadcastInfo.ImageIndex = fileName;
                broadcastInfo.ImageIndexSecondary = fileNameSecondary;
                var jsonData = JsonHelper.FromJson(broadcastInfo);

                var newBroadcastModel = new BroadcastingPopupModel()
                {
                    broadcastPopupData = jsonData
                };


                bool isBroadcastingUpdated =
                    await SocialLoginManager.Instance.UpdateBroadcastPopupData(newBroadcastModel, true);

                if (isBroadcastingUpdated)
                {
                    loadingUI.SetUI_Loading("Message broadcasted 🙌");
                    await UniTask.WaitForSeconds(2.0f);
                    loadingUI.SetUI_Loading("", false);
                }
                else
                {
                    loadingUI.SetUI_Loading("The message couldn't be broadcasted somehow, try again in a few minutes");
                    await UniTask.WaitForSeconds(2.0f);
                    loadingUI.SetUI_Loading("", false);
                }

                _mainTexture = null;
            }, "Setup your broadcast info...", true);
        }

        #endregion


        /// <summary>
        /// Checks if the admin can broadcast more
        /// </summary>
        /// <param name="maxLimitToCheck">if let's say 3 then the admin can broadcast any more if the current number of broadcasts are == 3</param>
        /// <returns></returns>
        async UniTask<bool> CanBroadcast(int maxLimitToCheck = 3)
        {
            var totalBroadcasts = await SocialLoginManager.Instance.FetchBroadcastingPopupData();
            Debug.Log($"total broadcasts are {totalBroadcasts.Count}");

            if (totalBroadcasts.Count >= maxLimitToCheck) return false;
            return true;
        }
    }
}