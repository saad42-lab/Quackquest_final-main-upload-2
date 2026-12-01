using Cysharp.Threading.Tasks;
using DashingDuck.IAP;
using DashingDuck.Scriptables;
using DG.Tweening;
using NUnit.Framework.Internal.Commands;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_ShopItem : MonoBehaviour
    {
        [SerializeField] TMP_Text _priceText;
        [SerializeField] TMP_Text _productNameText;
        [SerializeField] Image _productImg;
        [SerializeField] Button _buyBtn;
        [SerializeField] TMP_Text _buyBtnText;
        [SerializeField] Button _applyBtn;
        [SerializeField] Button _view3DBtn;

        [Tooltip("Especially for things that are not bought yet so we will show them a little dark")]
        [SerializeField] Image _darkImg;


        [SerializeField] private CodelessIAPButton _iapBtn;

        private DuckWearSO _duckWearSo;
        public DuckWearSO DuckWear => _duckWearSo;

        public bool IsLocked = false;
        private float glassSizer = 1.8f;


        async void OnEnable()
        {
            await UniTask.WaitUntil(() => IAPManager.Instance != null);
            OnClickMainProfile_JustMakeDuck();
        }



        void OnDisable()
        {
            if (IAPManager.Instance == null) return;

            _iapBtn.onProductFetched.RemoveAllListeners();
            _iapBtn.onProductFetchFailed.RemoveAllListeners();
            _iapBtn.onPurchaseFetched.RemoveAllListeners();
            _iapBtn.onOrderPending.RemoveAllListeners();
            _iapBtn.onOrderConfirmed.RemoveAllListeners();
            _iapBtn.onPurchaseFailed.RemoveAllListeners();
        }


        private void InitBindings()
        {
            //_iapBtn = _buyBtn.GetComponent<CodelessIAPButton>();

            // bind the function
            _iapBtn.onProductFetched.AddListener((arg) => { Debug.Log($"Purchase fetched"); IAPManager.Instance.HandleOnProductFetched(arg, _duckWearSo); });
            _iapBtn.onProductFetchFailed.AddListener((arg1, arg2) => { IAPManager.Instance.HandleProductFetchFailed(arg1, arg2, _duckWearSo); });
            _iapBtn.onPurchaseFetched.AddListener((arg) => { Debug.Log($"Purchase fetched"); IAPManager.Instance.HandlePurchaseFetched(arg, _duckWearSo); });
            _iapBtn.onOrderPending.AddListener((arg) => { IAPManager.Instance.HandleOrderPending(arg, _duckWearSo); });
            _iapBtn.onOrderConfirmed.AddListener((arg) => { Debug.Log($"Order confirmed"); IAPManager.Instance.HandleOrderCofnirmed(arg, _duckWearSo); });
            _iapBtn.onPurchaseFailed.AddListener((arg) => { IAPManager.Instance.HandlePurchaseFailed(arg, _duckWearSo); });


            _buyBtn.onClick.RemoveAllListeners();
            _applyBtn.onClick.RemoveAllListeners();
            _view3DBtn.onClick.RemoveAllListeners();
            CitySimulatorUIManager.Instance.MainProfileBtn.onClick.RemoveAllListeners();


            _buyBtn.onClick.AddListener(OnClickBuy);
            _applyBtn.onClick.AddListener(async () =>
            {
                await OnClickApply();
                // OnClickMainProfile_JustMakeDuck();
            });

            // changed for testing view button into apply
            // _view3DBtn.onClick.AddListener(OnClickView3DBtn);
            // _view3DBtn.onClick.AddListener(async () => {await OnClickApply();});

            CitySimulatorUIManager.Instance.MainProfileBtn.onClick.AddListener(OnClickMainProfile);
        }

        #region JustMakeDuck

        public Transform JustMakeDuckParent;
        [ContextMenu("Just make duck")]
        private void OnClickMainProfile_JustMakeDuck()
        {
            if (CitySimulatorManager.Instance.SecondayCamera.gameObject.activeSelf) return;

            Debug.LogError("Just make duck");
            foreach (Transform child in CitySimulatorUIManager.Instance.duckGameObjectContainer) Destroy(child.gameObject);

            // await UniTask.WaitForSeconds(UnityEngine.Random.Range(1f, 3f));
            // now at this place we need to hide the canvas and display the original 3D thing appearing in the center of the screen
            Transform spawnTransform = CitySimulatorUIManager.Instance.WearIcon3DSpawnTransform;
            var mainDuckToSpawn = CitySimulatorManager.Instance.MainDuckAvatar;

            var duckAvatar = Instantiate(mainDuckToSpawn, spawnTransform.position, Quaternion.identity, CitySimulatorUIManager.Instance.duckGameObjectContainer);
            duckAvatar.transform.position = spawnTransform.position;
            // duckAvatar.transform.localRotation = Quaternion.identity;
            duckAvatar.transform.Rotate(Vector3.up, -180f, Space.World);
// duckAvatar.transform.rotation = Quaternion.Euler(-8f, -180f, 0f);
// duckAvatar.transform.localRotation = Quaternion.Euler(-2f, -180f, 0f);




            // now we have to spawn the head, face and the body wearable that he's currently wearing
            // fetch those by using sprites since those sprites are already being applied to the main 2D image
            var headSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.HeadWearImg;
            var faceSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.FaceWearImg;
            var bottomSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.BottomWearImg;

            // now fetch the main SO so we can easily access the whole data later on
            var duckWearCollection = CitySimulatorManager.Instance.GetDuckWearSOCollection();
            var headSO = duckWearCollection != null && headSpriteApplied != null
                ? duckWearCollection.GetDuckWearBasedOnSprite(headSpriteApplied.sprite)
                : null;
            var faceSO = duckWearCollection != null && faceSpriteApplied != null
                ? duckWearCollection.GetDuckWearBasedOnSprite(faceSpriteApplied.sprite)
                : null;
            var bottomSO = duckWearCollection != null && bottomSpriteApplied != null
                ? duckWearCollection.GetDuckWearBasedOnSprite(bottomSpriteApplied.sprite)
                : null;

            // now spawn the actual 3D wearables
            Transform mainParent = null;
            if (headSO != null && headSO.Icon3D != null && duckAvatar.HeadSpawnTransform != null)
            {
                mainParent = duckAvatar.HeadSpawnTransform.FirstOrDefault(tr => tr != null && tr.name == headSO.ProductID.ToString())?.transform;
                if (mainParent != null)
                {
                    var head3D = Instantiate(headSO.Icon3D, mainParent.position, Quaternion.identity);
                    head3D.SetRotatableStatus(false);
                    head3D.transform.position = duckAvatar.transform.position;
                    head3D.transform.SetParent(mainParent);
                    head3D.transform.localPosition = Vector3.zero;
                    head3D.transform.localRotation = Quaternion.identity;
                    if (int.Parse(headSO.ProductID) == 7)
                    {

                        head3D.transform.localScale *= 2f;
                    }
                    else
                    {
                        head3D.transform.localScale *= 1.5f;
                    }
                }
            }
            Debug.Log($"DuckStatus, mainParent:{mainParent != null}, duckAvatar:{duckAvatar != null}, faceSO{faceSO != null}");


            if (faceSO != null && faceSO.Icon3D != null && duckAvatar.FaceSpawnTransform != null)
            {
                mainParent = duckAvatar.FaceSpawnTransform.FirstOrDefault(tr => tr != null && tr.name == faceSO.ProductID.ToString())?.transform;
                if (mainParent != null)
                {
                    var face3D = Instantiate(faceSO.Icon3D, mainParent.position, Quaternion.identity);
                    face3D.SetRotatableStatus(false);
                    face3D.transform.SetParent(mainParent);
                    face3D.transform.position = duckAvatar.transform.position;
                    face3D.transform.localPosition = Vector3.zero;
                    face3D.transform.localRotation = Quaternion.identity;
                    face3D.transform.localScale *= glassSizer;
                }
            }


            if (bottomSO != null && bottomSO.Icon3D != null && duckAvatar.BottomSpawnTransform != null)
            {
                mainParent = duckAvatar.BottomSpawnTransform.FirstOrDefault(tr => tr != null && tr.name == bottomSO.ProductID.ToString())?.transform;
                if (mainParent != null)
                {
                    var bottom3D = Instantiate(bottomSO.Icon3D, mainParent.position, Quaternion.identity);
                    bottom3D.SetRotatableStatus(false);
                    bottom3D.transform.SetParent(mainParent);
                    bottom3D.transform.position = duckAvatar.transform.position;
                    bottom3D.transform.localPosition = Vector3.zero;
                    bottom3D.transform.localRotation = Quaternion.identity;
                }
            }

            // bottom3D.transform.localScale *= 1.5f;

            // Transform spawnTransform = CitySimulatorUIManager.Instance.WearIcon3DSpawnTransform;
            // var mainDuckToSpawn = CitySimulatorManager.Instance.MainDuckAvatar;

            // var duckAvatar = Instantiate(mainDuckToSpawn, spawnTransform.position, Quaternion.identity, CitySimulatorUIManager.Instance.duckGameObjectContainer);
            // duckAvatar.gameObject.layer = LayerMask.NameToLayer("renderLayer");
            // duckAvatar.transform.position = spawnTransform.position;
            // duckAvatar.transform.localRotation = Quaternion.identity;
            // duckAvatar.transform.Rotate(Vector3.up, -180f, Space.World);

            // var headSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.HeadWearImg;
            // var faceSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.FaceWearImg;
            // var bottomSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.BottomWearImg;

            // var duckWearCollection = CitySimulatorManager.Instance.GetDuckWearSOCollection();
            // var headSO = duckWearCollection.GetDuckWearBasedOnSprite(headSpriteApplied.sprite);
            // var faceSO = duckWearCollection.GetDuckWearBasedOnSprite(faceSpriteApplied.sprite);
            // var bottomSO = duckWearCollection.GetDuckWearBasedOnSprite(bottomSpriteApplied.sprite);

            // Transform mainParent = duckAvatar.HeadSpawnTransform
            //     .FirstOrDefault(tr => tr.name == headSO.ProductID.ToString());

            // var head3D = Instantiate(headSO.Icon3D, mainParent.position, Quaternion.identity);
            // head3D.SetRotatableStatus(false);
            // head3D.transform.SetParent(mainParent);
            // head3D.transform.localPosition = Vector3.zero;
            // head3D.transform.localRotation = Quaternion.identity;
            // head3D.transform.localScale *= 1.5f;

            // mainParent = duckAvatar.FaceSpawnTransform
            //     .FirstOrDefault(tr => tr.name == faceSO.ProductID.ToString());

            // var face3D = Instantiate(faceSO.Icon3D, mainParent.position, Quaternion.identity);
            // face3D.SetRotatableStatus(false);
            // face3D.transform.SetParent(mainParent);
            // face3D.transform.localPosition = Vector3.zero;
            // face3D.transform.localRotation = Quaternion.identity;
            // face3D.transform.localScale *= 1.5f;

            // mainParent = duckAvatar.BottomSpawnTransform
            //     .FirstOrDefault(tr => tr.name == bottomSO.ProductID.ToString());

            // var bottom3D = Instantiate(bottomSO.Icon3D, mainParent.position, Quaternion.identity);
            // bottom3D.SetRotatableStatus(false);
            // bottom3D.transform.SetParent(mainParent);
            // bottom3D.transform.localPosition = Vector3.zero;
            // bottom3D.transform.localRotation = Quaternion.identity;
        }

        #endregion


        private async void OnClickMainProfile()
        {

            foreach (Transform child in CitySimulatorUIManager.Instance.duckGameObjectContainer) Destroy(child.gameObject);

            // now when we click here, we need to do the same thing and open the duck with its wearables on it's body, face and head
            var loadingUI = CitySimulatorUIManager.Instance.GetLoadingUI();
            loadingUI.SetUI_Loading("Setting up 3D duck avatar...", true);

            await UniTask.WaitForSeconds(UnityEngine.Random.Range(1f, 3f));
            // now at this place we need to hide the canvas and display the original 3D thing appearing in the center of the screen
            Transform spawnTransform = CitySimulatorUIManager.Instance.WearIcon3DSpawnTransform;
            var mainDuckToSpawn = CitySimulatorManager.Instance.MainDuckAvatar;

            var duckAvatar = Instantiate(mainDuckToSpawn, spawnTransform.position, Quaternion.identity);
            duckAvatar.transform.position = spawnTransform.position;
            // duckAvatar.transform.localRotation = Quaternion.identity;
            // duckAvatar.transform.Rotate(Vector3.up, -180f, Space.World);
duckAvatar.transform.rotation = Quaternion.Euler(-2f, -180f, 0f);



            // now we have to spawn the head, face and the body wearable that he's currently wearing
            // fetch those by using sprites since those sprites are already being applied to the main 2D image
            var headSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.HeadWearImg;
            var faceSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.FaceWearImg;
            var bottomSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.BottomWearImg;

            // now fetch the main SO so we can easily access the whole data later on
            var duckWearCollection = CitySimulatorManager.Instance.GetDuckWearSOCollection();
            var headSO = duckWearCollection.GetDuckWearBasedOnSprite(headSpriteApplied.sprite);
            var faceSO = duckWearCollection.GetDuckWearBasedOnSprite(faceSpriteApplied.sprite);
            var bottomSO = duckWearCollection.GetDuckWearBasedOnSprite(bottomSpriteApplied.sprite);

            // now spawn the actual 3D wearables
            Transform mainParent = duckAvatar.HeadSpawnTransform.FirstOrDefault(tr => tr.name == headSO.ProductID.ToString())?.transform;
            var head3D = Instantiate(headSO.Icon3D, mainParent.position, Quaternion.identity);
            head3D.SetRotatableStatus(false);
            head3D.transform.position = duckAvatar.transform.position;
            head3D.transform.SetParent(mainParent);
            head3D.transform.localPosition = Vector3.zero;
            head3D.transform.localRotation = Quaternion.identity;
            // head3D.transform.localScale *= 1.5f;
            if (int.Parse(headSO.ProductID) == 7)
            {

                head3D.transform.localScale *= 2.5f;
            }
            else
            {
                head3D.transform.localScale *= 1.5f;
            }

            Debug.Log($"DuckStatus, mainParent:{mainParent != null}, duckAvatar:{duckAvatar != null}, faceSO{faceSO != null}");


            mainParent = duckAvatar.FaceSpawnTransform.FirstOrDefault(tr => tr != null && tr.name == faceSO.ProductID.ToString())?.transform;
            var face3D = Instantiate(faceSO.Icon3D, mainParent.position, Quaternion.identity);
            face3D.SetRotatableStatus(false);
            face3D.transform.SetParent(mainParent);
            face3D.transform.position = duckAvatar.transform.position;
            face3D.transform.localPosition = Vector3.zero;
            face3D.transform.localRotation = Quaternion.identity;
            face3D.transform.localScale *= glassSizer;


            mainParent = duckAvatar.BottomSpawnTransform.FirstOrDefault(tr => tr.name == bottomSO.ProductID.ToString())?.transform;
            var bottom3D = Instantiate(bottomSO.Icon3D, mainParent.position, Quaternion.identity);
            bottom3D.SetRotatableStatus(false);
            bottom3D.transform.SetParent(mainParent);
            bottom3D.transform.position = duckAvatar.transform.position;
            bottom3D.transform.localPosition = Vector3.zero;
            bottom3D.transform.localRotation = Quaternion.identity;
            // bottom3D.transform.localScale *= 1.5f;

            // fade away the main canvas as well
            var mainCanvas = CitySimulatorUIManager.Instance.MainCanvas;
            var mainCanavsGroup = mainCanvas.GetComponent<CanvasGroup>();
            var mainCam = CitySimulatorManager.Instance.MainCamera;
            var secondCam = CitySimulatorManager.Instance.SecondayCamera;

            secondCam.gameObject.SetActive(true);
            mainCam.gameObject.SetActive(false);

            mainCanavsGroup.alpha = 0.0f;

            // now since the main canvas has faded away, we can open the new one that contains some basic UI for spawned
            // 3D icon

            var secondCanvas = CitySimulatorUIManager.Instance.SecondayCanvas;
            var secondCanvasGroup = secondCanvas.GetComponent<CanvasGroup>();



            secondCanvasGroup.alpha = 1.0f;

            var backBtn = CitySimulatorUIManager.Instance.SecondayCanvasBackBtn;

            backBtn.onClick.RemoveAllListeners();
            backBtn.onClick.AddListener(() =>
            {
                mainCanavsGroup.alpha = 1.0f;
                secondCanvasGroup.alpha = 0.0f;
                mainCam.gameObject.SetActive(true);
                secondCam.gameObject.SetActive(false);
                loadingUI.SetUI_Loading("", false);

                Destroy(duckAvatar.gameObject);
                Destroy(head3D.gameObject);
                Destroy(face3D.gameObject);
                Destroy(bottom3D.gameObject);
                OnClickMainProfile_JustMakeDuck();
                // CitySimulatorUIManager.Instance.duckCanvasPanel.gameObject.SetActive(false);

            });
            // CitySimulatorUIManager.Instance.duckCanvasPanel.gameObject.SetActive(true);

        }

        private async void OnClickView3DBtn()
        {
            var loadingUI = CitySimulatorUIManager.Instance.GetLoadingUI();
            loadingUI.SetUI_Loading("Setting up 3D view...", true);
            foreach (Transform child in CitySimulatorUIManager.Instance.duckGameObjectContainer) Destroy(child.gameObject);

            await UniTask.WaitForSeconds(UnityEngine.Random.Range(1f, 3f));
            // now at this place we need to hide the canvas and display the original 3D thing appearing in the center of the screen
            Transform spawnTransform = CitySimulatorUIManager.Instance.WearIcon3DSpawnTransform;
            var objectToSpawn = this.DuckWear.Icon3D;

            var spawned3DIcon = Instantiate(objectToSpawn, spawnTransform.position, Quaternion.identity);
            //spawned3DIcon.transform.SetParent(spawnTransform);
            spawned3DIcon.transform.position = spawnTransform.position;
            spawned3DIcon.transform.localScale *= 2.0f;
            spawned3DIcon.transform.localRotation = Quaternion.identity;

            // fade away the main canvas as well
            var mainCanvas = CitySimulatorUIManager.Instance.MainCanvas;
            var mainCanavsGroup = mainCanvas.GetComponent<CanvasGroup>();
            var mainCam = CitySimulatorManager.Instance.MainCamera;
            var secondCam = CitySimulatorManager.Instance.SecondayCamera;

            secondCam.gameObject.SetActive(true);
            mainCam.gameObject.SetActive(false);

            mainCanavsGroup.alpha = 0.0f;

            // now since the main canvas has faded away, we can open the new one that contains some basic UI for spawned
            // 3D icon

            var secondCanvas = CitySimulatorUIManager.Instance.SecondayCanvas;
            var secondCanvasGroup = secondCanvas.GetComponent<CanvasGroup>();



            secondCanvasGroup.alpha = 1.0f;

            var backBtn = CitySimulatorUIManager.Instance.SecondayCanvasBackBtn;

            backBtn.onClick.RemoveAllListeners();
            backBtn.onClick.AddListener(() =>
            {
                mainCanavsGroup.alpha = 1.0f;
                secondCanvasGroup.alpha = 0.0f;
                mainCam.gameObject.SetActive(true);
                secondCam.gameObject.SetActive(false);
                loadingUI.SetUI_Loading("", false);

                Destroy(spawned3DIcon.gameObject);
                OnClickMainProfile_JustMakeDuck();

            });

        }
        public async Task SetUI_ShopItemOffline(DuckWearSO duckWearSO)
        {
            // OnClickMainProfile_JustMakeDuck();
            InitBindings();
            _buyBtn.gameObject.SetActive(false);
            _view3DBtn.gameObject.SetActive(true);
            _applyBtn.gameObject.SetActive(true);
            IsLocked = false;

            _duckWearSo = duckWearSO;
            _productNameText.text = duckWearSO.ProductName;
            _productImg.sprite = duckWearSO.ProductSprite;
            // _darkImg.sprite = duckWearSO.ProductSprite;
            // _darkImg.enabled = false;

            _applyBtn.onClick.RemoveAllListeners();
            // _view3DBtn.onClick.RemoveAllListeners();
            _applyBtn.onClick.AddListener(() =>
            {
                CitySimulatorUIManager.Instance.GetShopProfileIU.SetUI_ShopProfile(this);
                OnClickMainProfile_JustMakeDuck();
                _productImg.transform.DOScale(1.08f, 0.25f).OnComplete(() =>
    {
        _productImg.transform.DOScale(1f, 0.25f);
    });

            });
            // _view3DBtn.onClick.AddListener(() =>
            // {
            //     CitySimulatorUIManager.Instance.GetShopProfileIU.SetUI_ShopProfile(this);
            // OnClickMainProfile_JustMakeDuck();

            // });
        }
        public async Task SetUI_ShopItem(DuckWearSO duckWearSO, List<PurchaseInfo> purchaseInfoList)
        {
            OnClickMainProfile_JustMakeDuck();

            await UniTask.WaitUntil(() => IAPManager.Instance != null);
            InitBindings();

            _iapBtn.productId = duckWearSO.ProductID;

            // if (purchaseInfoList != null && purchaseInfoList.Count > 0)
            // {
            //     foreach (var info in purchaseInfoList)
            //     {
            //         if (info.ProductID == _duckWearSo.ProductID)
            //         {
            //             CitySimulatorUIManager.Instance.GetShopProfileIU.SetUI_ShopProfile(this);
            //             break;
            //         }
            //     }
            // }



            // now use the proper pricing
            var iapInfo = IAPManager.Instance.GetIAPInfoByProductID(duckWearSO.ProductID);
            _buyBtnText.text = "Buy " + iapInfo.ProductPrice;

            // we can get the price text later on
            _duckWearSo = duckWearSO;
            _productNameText.text = duckWearSO.ProductName;
            _productImg.sprite = duckWearSO.ProductSprite;
            _darkImg.sprite = duckWearSO.ProductSprite;  // so the dark image competely matches with the parent image, without needing the jaaggy masking

            // we need to check from the backend whether the user has bought this item already or not
            //var purchaseInfoList = await SocialLoginManager.Instance.FetchUserPurchasings();

            //await OnClickApply();

            if (purchaseInfoList == null || purchaseInfoList.Count == 0)
            {
                _buyBtn.gameObject.SetActive(true);
                _applyBtn.gameObject.SetActive(false);
                _darkImg.enabled = true;
                return;
            }

            // check if this current shop item is listed in this purchase info list then we need to enable the locker/price img
            var existingPurchaseInfo = purchaseInfoList.FirstOrDefault(purchaseInfo => purchaseInfo.ProductID == duckWearSO.ProductID);


            _buyBtn.gameObject.SetActive(existingPurchaseInfo == null);
            _applyBtn.gameObject.SetActive(existingPurchaseInfo != null);
            _darkImg.enabled = existingPurchaseInfo == null;



            IsLocked = existingPurchaseInfo == null;



        }

        private void OnClickBuy()
        {
            // automatically implemented by the IAP btn bindings
        }
        private async Task OnClickApply()
        {
            Debug.LogError("Apply btn clicked");
            CitySimulatorUIManager.Instance.GetShopProfileIU.SetUI_ShopProfile(this);

            var loadingUI = CitySimulatorUIManager.Instance.GetLoadingUI();
            loadingUI.SetUI_Loading("Updating your avatar...", true);
            // we need to save this info in the backend as which item is being applied by the user and also update the UI as well
            var shopProfileUI = CitySimulatorUIManager.Instance.GetShopProfileIU;
            shopProfileUI.SetUI_ShopProfile(this);
            // await UniTask.Yield();

            // ✅ now spawn duck using updated sprites

            // now since we have applied the changes, save this info into the backend
            var userModel = await SocialLoginManager.Instance.FetchUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);
            var purchaseInfoList = JsonHelper.ToJsonList<PurchaseInfo>(userModel.purchaseInfo);


            // we need different separation of concerns, at a time, there will be 3 category items unlocked
            var allHeadsList = purchaseInfoList.Where(info => info.WearType == Enums.DuckWearType.headWear.ToString()).ToList();
            var allFaceList = purchaseInfoList.Where(info => info.WearType == Enums.DuckWearType.faceWear.ToString()).ToList();
            var allBottomList = purchaseInfoList.Where(info => info.WearType == Enums.DuckWearType.bottomWear.ToString()).ToList();


            Debug.Log($"heads we got from the headsList"); foreach (var head in allHeadsList) Debug.Log($"Head => {head.ProductID}");
            Debug.Log($"faces we got from the faceList"); foreach (var face in allFaceList) Debug.Log($"Head => {face.ProductID}");
            Debug.Log($"bottoms we got from the bottomList"); foreach (var bottom in allBottomList) Debug.Log($"Head => {bottom.ProductID}");


            // only change the types that we are dealing with and not the others

            if (_duckWearSo.WearType == Enums.DuckWearType.headWear)
            {
                foreach (var headInfo in allHeadsList)
                {
                    if (headInfo.ProductID == _duckWearSo.ProductID) headInfo.IsCurrentlyApplied = true;
                    else headInfo.IsCurrentlyApplied = false;
                }
            }

            else if (_duckWearSo.WearType == Enums.DuckWearType.faceWear)
            {
                foreach (var faceInfo in allFaceList)
                {
                    if (faceInfo.ProductID == _duckWearSo.ProductID) faceInfo.IsCurrentlyApplied = true;
                    else faceInfo.IsCurrentlyApplied = false;
                }
            }
            else if (_duckWearSo.WearType == Enums.DuckWearType.bottomWear)
            {
                foreach (var bottomInfo in allBottomList)
                {
                    if (bottomInfo.ProductID == _duckWearSo.ProductID) bottomInfo.IsCurrentlyApplied = true;
                    else bottomInfo.IsCurrentlyApplied = false;
                }
            }


            var combinedInfoList = new List<PurchaseInfo>();
            combinedInfoList.AddRange(allHeadsList);
            combinedInfoList.AddRange(allFaceList);
            combinedInfoList.AddRange(allBottomList);

            // if (purchaseInfoList != null && purchaseInfoList.Count > 0)
            // {
            //     foreach (var purchaseInfo in purchaseInfoList)
            //     {
            //         if (purchaseInfo.ProductID == _duckWearSo.ProductID)
            //         {
            //             purchaseInfo.IsCurrentlyApplied = true;

            //             //break;
            //         }
            //         else
            //         {
            //             purchaseInfo.IsCurrentlyApplied = false;
            //         }
            //     }


            //     userModel.purchaseInfo = JsonHelper.FromJsonList<PurchaseInfo>(combinedInfoList);

            //     bool isUpdated = await SocialLoginManager.Instance.UpdateUserPurchasing(userModel, false);


            // }

            userModel.purchaseInfo = JsonHelper.FromJsonList<PurchaseInfo>(combinedInfoList);

            bool isUpdated = await SocialLoginManager.Instance.UpdateUserPurchasing(userModel, false);

            OnClickMainProfile_JustMakeDuck();




            loadingUI.SetUI_Loading("", false);
            // OnClickMainProfile_JustMakeDuck();


        }
    }

}