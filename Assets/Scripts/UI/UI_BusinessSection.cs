using DashingDuck.Enums;
using DashingDuck.UI;
using Mapbox.Json.Converters;
using TeaSort;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using ZXing.QrCode.Internal;

namespace DashingDuck.Business
{
    /// <summary>
    /// Takes care of each section for easier handling
    /// </summary>
    public class UI_BusinessSection : MonoBehaviour
    {
        // Part common in almost all the sections
        [SerializeField] Image[] _allProfileImgs;

        public BusinessInitializationStatus SectionType;

        #region Section 1 Content

        [Header("Section 1")] public TMP_InputField FirstNameIF;
        public TMP_InputField MiddleNameIF;
        public TMP_InputField LastNameIF;
        public TMP_InputField AddressIF;
        public TMP_InputField StreetIF;
        public TMP_InputField CityIF;
        public TMP_InputField StateIF;
        public TMP_InputField StreetNoIF;
        public TMP_InputField ZipCodeIF;

        #endregion


        #region Section 2 Content

        [Header("Section 2")] public TMP_InputField BusinessNameIF;
        public UI_ActivateBtn ActivateUI;
        public TMP_Text StreetText;
        public TMP_Text CityText;
        public TMP_Text StateText;
        public TMP_Text ZipCodeText;

        [Tooltip("Top title of the business profile (shows the business name instead of \"YOUR BUSINESS\")")]
        public TMP_Text YourBusinessText;

        #endregion

        #region Section 3 content

        [Header("Section 3")] public TMP_Text ShopNameText;
        public TMP_Text FullAddressText;

        public UI_ShopCategory[] ShopCategoriesUI;
        private UI_ShopCategory _currentSelectedShopCategory;
        public UI_ShopCategory GetCurrentSelectedShopCategory() => _currentSelectedShopCategory;

        public GameObject SuggestionObject;

        #endregion


        private void Start()
        {
            if (SectionType == BusinessInitializationStatus.section1)
            {
                if (StreetIF != null)
                    StreetIF.onSelect.AddListener(_ => ResetStreetScrollToStart());
                if (CityIF != null)
                    CityIF.onSelect.AddListener(_ => ResetCityScrollToStart());
            }
            else if (SectionType == BusinessInitializationStatus.section2)
            {
                foreach (var shopCategoryUI in ShopCategoriesUI)
                {
                    shopCategoryUI.ClickEvent += OnClickShopCategoryUI;
                }

                OnClickShopCategoryUI(ShopCategoriesUI[0]);
                ResetShopCategoryScrollToStart();
            }
            else if (SectionType == BusinessInitializationStatus.section3)
            {
                if (PlayerPrefs.HasKey("suggestionObject") == false)
                {
                    PlayerPrefs.SetInt("suggestionObject", 1);
                    PlayerPrefs.Save();

                    SuggestionObject.SetActive(true);
                }
                else
                {
                    SuggestionObject.SetActive(false);
                }
            }
        }

        private void OnClickShopCategoryUI(UI_ShopCategory category)
        {
            foreach (var shopCategoryUI in ShopCategoriesUI) shopCategoryUI.DisableSelection();
            category.EnableSelection();
            _currentSelectedShopCategory = category;
        }

        private void ResetShopCategoryScrollToStart()
        {
            if (ShopCategoriesUI == null || ShopCategoriesUI.Length == 0 || ShopCategoriesUI[0] == null)
                return;

            var scroll = ShopCategoriesUI[0].GetComponentInParent<ScrollRect>(true);
            if (scroll == null)
                return;

            Canvas.ForceUpdateCanvases();
            scroll.horizontalNormalizedPosition = 0f;
        }

        private void ResetStreetScrollToStart()
        {
            var scrolls = GetComponentsInChildren<ScrollRect>(true);
            for (int i = 0; i < scrolls.Length; i++)
            {
                if (scrolls[i] == null || scrolls[i].gameObject.name != "StreetScroll")
                    continue;

                Canvas.ForceUpdateCanvases();
                scrolls[i].verticalNormalizedPosition = 1f;
                break;
            }
        }

        private void ResetCityScrollToStart()
        {
            var scrolls = GetComponentsInChildren<ScrollRect>(true);
            for (int i = 0; i < scrolls.Length; i++)
            {
                if (scrolls[i] == null || scrolls[i].gameObject.name != "CityScroll")
                    continue;

                Canvas.ForceUpdateCanvases();
                scrolls[i].verticalNormalizedPosition = 1f;
                break;
            }
        }

        public void LockSection()
        {
            if (SectionType == BusinessInitializationStatus.section1)
            {
                FirstNameIF.readOnly = true;
                MiddleNameIF.readOnly = true;
                LastNameIF.readOnly = true;
                AddressIF.readOnly = true;
                StreetIF.readOnly = true;
                CityIF.readOnly = true;
                StateIF.readOnly = true;
                StreetNoIF.readOnly = true;
                ZipCodeIF.readOnly = true;
            }
            else if (SectionType == BusinessInitializationStatus.section2)
            {
                BusinessNameIF.readOnly = true;
            }
        }

        public void UnLockSection()
        {
            if (SectionType == BusinessInitializationStatus.section1)
            {
                FirstNameIF.readOnly = false;
                MiddleNameIF.readOnly = false;
                LastNameIF.readOnly = false;
                AddressIF.readOnly = false;
                StreetIF.readOnly = false;
                CityIF.readOnly = false;
                StateIF.readOnly = false;
                StreetNoIF.readOnly = false;
                ZipCodeIF.readOnly = false;
            }
            else if (SectionType == BusinessInitializationStatus.section2)
            {
                BusinessNameIF.readOnly = false;
            }
        }


        public void FillData(BusinessUserModel model)
        {
            if (SectionType == BusinessInitializationStatus.section1)
            {
                (string number, string name) = Util.SplitAddress(model.street);

                FirstNameIF.text = model.firstName;
                MiddleNameIF.text = model.middleName;
                LastNameIF.text = model.lastName;
                //AddressIF.text = model.address;
                StreetIF.text = name;
                CityIF.text = model.city;
                StateIF.text = model.state;
                StreetNoIF.text = number;
                ZipCodeIF.text = model.zipCode;
            }
            else if (SectionType == BusinessInitializationStatus.section2)
            {
                BusinessNameIF.text = model.businessName;

                StreetText.text = model.street;
                CityText.text = model.city;
                StateText.text = model.state;
                ZipCodeText.text = model.zipCode;

                // title shows the business name (keeps "YOUR BUSINESS" when there is no name yet)
                if (YourBusinessText != null && !string.IsNullOrWhiteSpace(model.businessName))
                {
                    YourBusinessText.enableAutoSizing = true;   // long names shrink to fit
                    YourBusinessText.fontSizeMax = 55f;
                    YourBusinessText.fontSizeMin = 30f;
                    YourBusinessText.text = model.businessName.Trim().ToUpperInvariant();
                }
            }
            else if (SectionType == BusinessInitializationStatus.section3)
            {
                ShopNameText.text = model.businessName;
                FullAddressText.text =
                    model.street + "\n" +
                    model.city + ", " + "FL" + " " + model.zipCode;

                Debug.Log($"street {model.street.ToString()}, city {model.city.ToString()}, state {model.state.ToString()}");
                //FullAddressText.text = "123 George Street" + " St Augustine " + "Florida";
            }
            // for more sections

            // for the part which is almost common in all the sections
            //foreach (var img in _allProfileImgs) img.sprite = BusinessUIManager.Instance.GetBusinessAvatarCollection().GetBusinessAvatarByID(int.Parse(model.profileAvatarIndex)).AvatarSprite;
        }


        public void EnableSection()
        {
            gameObject.SetActive(true);
            var anim = GetComponent<Animator>();
            anim.CrossFade("Display", .1f);

            Debug.Log($"Currently into {SectionType}");


            if (SectionType == BusinessInitializationStatus.section1)
            {
                ResetStreetScrollToStart();

                if (PlayerPrefs.HasKey("profileHelp") == false)
                {
                    BusinessUIManager.Instance.UserHelpUI.SetUI_UserHelp(
                        "To go to next section, you can press the highlighted icon when you're done...",
                        UI.NavigationType.profile);
                    PlayerPrefs.SetInt("profileHelp", 1);
                    PlayerPrefs.Save();
                }
            }

            else if (SectionType == BusinessInitializationStatus.section2)
            {
                ResetShopCategoryScrollToStart();

                if (PlayerPrefs.HasKey("shopHelp") == false)
                {
                    BusinessUIManager.Instance.UserHelpUI.SetUI_UserHelp(
                        "To go to next section, you can press the highlighted icon when you're done...",
                        UI.NavigationType.shop);
                    PlayerPrefs.SetInt("shopHelp", 1);
                    PlayerPrefs.Save();
                }
            }
            else if (SectionType == BusinessInitializationStatus.section3)
            {
                if (PlayerPrefs.HasKey("mapHelp") == false)
                {
                    BusinessUIManager.Instance.UserHelpUI.SetUI_UserHelp(
                        "To go to next section, you can press the highlighted icon when you're done...",
                        UI.NavigationType.map);
                    PlayerPrefs.SetInt("mapHelp", 1);
                    PlayerPrefs.Save();
                }
            }
        }

        public void DisableSection()
        {
            var anim = GetComponent<Animator>();
            if (anim != null && gameObject.activeInHierarchy)
                anim.CrossFade("Hide", .1f);
            gameObject.SetActive(false);
        }


        public bool IsSectionCompleted()
        {
            if (SectionType == BusinessInitializationStatus.section1)
            {
                bool isCompleted = (FirstNameIF.text != string.Empty
                                    ||
                                    MiddleNameIF.text != string.Empty
                                    ||
                                    LastNameIF.text != string.Empty
                                    // ||
                                    // AddressIF.text != string.Empty
                                    ||
                                    StreetIF.text != string.Empty
                                    ||
                                    CityIF.text != string.Empty
                                    ||
                                    StateIF.text != string.Empty
                                    ||
                                    StreetNoIF.text != string.Empty
                                    ||
                                    ZipCodeIF.text != string.Empty
                    );
                Debug.Log($"IsCompleted value {isCompleted}");

                return isCompleted;
            }
            else if (SectionType == BusinessInitializationStatus.section2)
            {
                // we only need the shop/business name for that
                bool isCompleted = BusinessNameIF.text != string.Empty;
                Debug.Log($"IsCompleted value {isCompleted}");
                return isCompleted;
            }
            else if (SectionType == BusinessInitializationStatus.section3)
            {
                return true;
            }
            else return true;
        }

        private void OnDisable()
        {
            foreach (var category in ShopCategoriesUI) category.ClickEvent -= OnClickShopCategoryUI;
        }
    }
}