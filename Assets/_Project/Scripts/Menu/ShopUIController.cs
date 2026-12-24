using TMPro;
using UnityEngine;

namespace ProjectAffliction.MainMenu
{
    /// <summary>
    /// Manages mock Shop purchases, Owned states, and Top Up currency packs
    /// with live synchronized currency balance displays.
    /// </summary>
    public class ShopUIController : MonoBehaviour
    {
        private const string CurrencyPrefKey = "PlayerCurrencyBalance";
        private const string ItemOwnedPrefPrefix = "ShopItemOwned_";

        [Header("Starting Balance")]
        [SerializeField] private int startingCurrency = 300;

        [Header("Shop Items")]
        [SerializeField] private string[] itemNames =
        {
            "RUSTED FLASHLIGHT",
            "BLOODIED SCRUBS",
            "WARD MASTER KEYCHAIN"
        };

        [SerializeField] private int[] itemPrices = { 150, 300, 500 };
        [SerializeField] private UnityEngine.UI.Button[] itemBuyButtons;
        [SerializeField] private TextMeshProUGUI[] itemBuyButtonLabels;

        [Header("Balance & Status Displays")]
        [SerializeField] private TextMeshProUGUI shopBalanceText;
        [SerializeField] private TextMeshProUGUI topUpBalanceText;
        [SerializeField] private TextMeshProUGUI shopStatusText;
        [SerializeField] private TextMeshProUGUI topUpStatusText;

        private int _currency;
        private bool[] _ownedItems;

        private void Awake()
        {
            _currency = PlayerPrefs.GetInt(CurrencyPrefKey, startingCurrency);
            int count = itemNames != null ? itemNames.Length : 0;
            _ownedItems = new bool[count];
            for (int i = 0; i < count; i++)
            {
                _ownedItems[i] = PlayerPrefs.GetInt(ItemOwnedPrefPrefix + i, 0) == 1;
            }
        }

        private void Start()
        {
            RefreshUI();
        }

        public void BuyItem(int itemIndex)
        {
            if (itemNames == null || itemPrices == null || itemIndex < 0 || itemIndex >= itemNames.Length || itemIndex >= itemPrices.Length)
            {
                Debug.LogWarning($"[ShopUIController] Invalid item index: {itemIndex}");
                return;
            }

            if (_ownedItems[itemIndex])
            {
                Debug.Log($"[ShopUIController] Item '{itemNames[itemIndex]}' is already owned.");
                SetShopStatus($"ALREADY OWNED: {itemNames[itemIndex]}");
                return;
            }

            int price = itemPrices[itemIndex];
            if (_currency < price)
            {
                Debug.LogWarning($"[ShopUIController] Purchase failed for '{itemNames[itemIndex]}' (Need {price}, have {_currency}).");
                SetShopStatus($"INSUFFICIENT SHARDS — NEED {price}, HAVE {_currency} (USE TOP UP)");
                return;
            }

            _currency -= price;
            _ownedItems[itemIndex] = true;

            PlayerPrefs.SetInt(CurrencyPrefKey, _currency);
            PlayerPrefs.SetInt(ItemOwnedPrefPrefix + itemIndex, 1);
            PlayerPrefs.Save();

            Debug.Log($"[ShopUIController] Purchased '{itemNames[itemIndex]}' for {price} SHARDS! Remaining balance: {_currency}.");
            SetShopStatus($"PURCHASED: {itemNames[itemIndex]} (-{price} SHARDS)");
            RefreshUI();
        }

        public void AddCurrencyPack(int amount)
        {
            if (amount <= 0) return;

            _currency += amount;
            PlayerPrefs.SetInt(CurrencyPrefKey, _currency);
            PlayerPrefs.Save();

            Debug.Log($"[ShopUIController] Top Up mock purchase succeeded: +{amount} SHARDS. New balance: {_currency}.");
            SetTopUpStatus($"PURCHASE CONFIRMED: +{amount} SHARDS ADDED");
            SetShopStatus($"TOP UP COMPLETE: +{amount} SHARDS");
            RefreshUI();
        }

        public void RefreshUI()
        {
            string balanceFormatted = $"BALANCE: <color=#D9B36C>{_currency} SHARDS</color>";
            if (shopBalanceText != null) shopBalanceText.text = balanceFormatted;
            if (topUpBalanceText != null) topUpBalanceText.text = balanceFormatted;

            if (itemBuyButtons != null)
            {
                for (int i = 0; i < itemBuyButtons.Length; i++)
                {
                    bool owned = (_ownedItems != null && i < _ownedItems.Length && _ownedItems[i]);
                    if (itemBuyButtons[i] != null)
                    {
                        itemBuyButtons[i].interactable = !owned;
                    }

                    if (itemBuyButtonLabels != null && i < itemBuyButtonLabels.Length && itemBuyButtonLabels[i] != null)
                    {
                        int price = (itemPrices != null && i < itemPrices.Length) ? itemPrices[i] : 0;
                        itemBuyButtonLabels[i].text = owned ? "OWNED" : $"BUY — {price}";
                    }
                }
            }
        }

        private void SetShopStatus(string msg)
        {
            if (shopStatusText != null) shopStatusText.text = msg;
        }

        private void SetTopUpStatus(string msg)
        {
            if (topUpStatusText != null) topUpStatusText.text = msg;
        }
    }
}
