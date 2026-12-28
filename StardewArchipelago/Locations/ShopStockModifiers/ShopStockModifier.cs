using Force.DeepCloner;
using KaitoKid.Utilities.Interfaces;
using StardewArchipelago.Archipelago;
using StardewArchipelago.Constants;
using StardewArchipelago.Stardew;
using StardewArchipelago.Stardew.NameMapping;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.Shops;
using System;

namespace StardewArchipelago.Locations.ShopStockModifiers
{
    public abstract class ShopStockModifier
    {
        protected ILogger _logger;
        protected IModHelper _modHelper;
        protected StardewArchipelagoClient _archipelago;
        protected StardewItemManager _stardewItemManager;
        protected NameSimplifier _nameSimplifier;

        public ShopStockModifier(ILogger logger, IModHelper helper, StardewArchipelagoClient archipelago, StardewItemManager stardewItemManager, NameSimplifier nameSimplifier)
        {
            _logger = logger;
            _modHelper = helper;
            _archipelago = archipelago;
            _stardewItemManager = stardewItemManager;
            _nameSimplifier = nameSimplifier;
        }

        public abstract void OnShopStockRequested(object sender, AssetRequestedEventArgs e);

        protected bool AssetIsShops(AssetRequestedEventArgs e)
        {
            return e.NameWithoutLocale.IsEquivalentTo("Data/Shops");
        }

        protected ShopItemData CreateArchipelagoLocation(ShopItemData item, string location)
        {
            var id = $"{IDProvider.AP_LOCATION} {location}";
            var apShopItem = item.DeepClone();
            apShopItem.Id = $"{this.GetType().Name}: {id}";
            apShopItem.ItemId = id;
            apShopItem.AvailableStock = 1;
            apShopItem.IsRecipe = false;
            apShopItem.AvoidRepeat = true;

            if (apShopItem.Price <= 0 && string.IsNullOrWhiteSpace(apShopItem.TradeItemId))
            {
                apShopItem.Price = _stardewItemManager.GetItemByQualifiedId(item.ItemId)?.SellPrice ?? throw new Exception($"Could not find price for purchasable location {location}");
            }

            if (!string.IsNullOrWhiteSpace(apShopItem.Condition))
            {
                apShopItem.Condition = GameStateConditionProvider.RemoveCondition(apShopItem.Condition, GameStateCondition.HAS_RECEIVED_ITEM);
                apShopItem.Condition = GameStateConditionProvider.RemoveCondition(apShopItem.Condition, GameStateCondition.HAS_CRAFTING_RECIPE);
            }

            return apShopItem;
        }

        protected void ReplaceWithArchipelagoCondition(ShopItemData shopItem, string item, int amount = 1)
        {
            if (string.IsNullOrWhiteSpace(item) || _stardewItemManager.HatExists(item))
            {
                return;
            }

            shopItem.Condition = GameStateConditionProvider.CreateHasReceivedItemCondition(item, amount);
        }
    }
}
