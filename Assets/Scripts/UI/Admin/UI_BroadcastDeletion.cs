using Cysharp.Threading.Tasks;
using DashingDuck.Admin;
using Mapbox.Examples;
using UnityEngine;

namespace DashingDuck.UI
{
    public class UI_BroadcastDeletion : MonoBehaviour
    {
        [SerializeField] private UI_Scale _scaleUI;
        [SerializeField] private UI_SingleBroadcastInfo _singleBroadcastInfoPrefab;
        [SerializeField] private Transform _singleBroadcastInfoParent;


        private List<UI_SingleBroadcastInfo> _spawnedSingleBroadcastInfoList = new List<UI_SingleBroadcastInfo>();

        public void SetUI_BroadcastDeletion(List<BroadcastPopupInfo> info, bool display = true)
        {
            if (display == false) _scaleUI.Undo();

            _scaleUI.Execute();

            foreach (var broadcastInfo in _spawnedSingleBroadcastInfoList) Destroy(broadcastInfo.gameObject);


            foreach (var broadcastInfo in info)
            {
                var newSingleBroadcastInfo = Instantiate(_singleBroadcastInfoPrefab, _singleBroadcastInfoParent);
                newSingleBroadcastInfo.SetUI_SingleBroadcastInfo(broadcastInfo);

                _spawnedSingleBroadcastInfoList.Add(newSingleBroadcastInfo);
                newSingleBroadcastInfo.OnClickSingleBroadcastInfo.AddListener(HandleClickOnSingleBroadcastInfo);
            }
        }

        void DisableScreen()
        {
            if (_spawnedSingleBroadcastInfoList != null && _spawnedSingleBroadcastInfoList.Count > 0)
                foreach (var info in _spawnedSingleBroadcastInfoList)
                    if (info != null)
                        Destroy(info.gameObject);

            _spawnedSingleBroadcastInfoList.Clear();
            _scaleUI.Undo();
        }

        private async void HandleClickOnSingleBroadcastInfo(UI_SingleBroadcastInfo singleBroadcastInfo)
        {
            // loading UI
            var loadingUI = AdminUIManager.Instance.LoadingUI;

            loadingUI.SetUI_Loading($"Deleting broadcast...", true);

            // we need to delete this after fetching so we can reupload
            var broadcastingModelList = await SocialLoginManager.Instance.FetchBroadcastingPopupData();

            // now delete 
            BroadcastingPopupModel modelToRemove = null;
            foreach (var model in broadcastingModelList)
            {
                var broadcastingData = JsonHelper.ToJson<BroadcastPopupInfo>(model.broadcastPopupData);

                if (broadcastingData.BroadcastPopupMsg == singleBroadcastInfo.CurrentBroadcastInfo.BroadcastPopupMsg)
                {
                    modelToRemove = model;
                    break;
                }
            }

            broadcastingModelList.Remove(modelToRemove);

            // now delete from the database
            var isDeleted = await SocialLoginManager.Instance.DeleteAllBroadcastingRows();

            if (!isDeleted)
            {
                Debug.LogWarning($"Can't delete broadcasting data for some reason, try again in a few minutes...");
                loadingUI.SetUI_Loading($"Couldn't delete broadcastm try again in a few minutes...", true);
                await UniTask.WaitForSeconds(1.5f);
                loadingUI.SetUI_Loading("", false);
                return;
            }

            // since its deleted, now delete the file as well
            await SocialLoginManager.Instance.DeleteFile(JsonHelper
                 .ToJson<BroadcastPopupInfo>(modelToRemove?.broadcastPopupData).ImageIndex);

            // now reupload the list
            foreach (var model in broadcastingModelList)
            {
                await SocialLoginManager.Instance.UpdateBroadcastPopupData(model);
                await UniTask.WaitForSeconds(.25f);
            }

            // backend updated fully
            // now in the end update the UI entirely
            List<BroadcastPopupInfo> infoList = new List<BroadcastPopupInfo>();
            foreach (var model in broadcastingModelList)
            {
                var broadcastPopupData = JsonHelper.ToJson<BroadcastPopupInfo>(model.broadcastPopupData);
                infoList.Add(broadcastPopupData);
            }

            DisableScreen();
            loadingUI.SetUI_Loading($"Broadcast deleted successfully...", true);
            await UniTask.WaitForSeconds(1.5f);
            loadingUI.SetUI_Loading("", false);

            // Update finally
            //SetUI_BroadcastDeletion(null, false);
            //await UniTask.WaitForSeconds(1.0f);
            //SetUI_BroadcastDeletion(infoList, true);
        }
    }
}