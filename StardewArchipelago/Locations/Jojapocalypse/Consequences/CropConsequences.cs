using KaitoKid.ArchipelagoUtilities.Net.Client;
using KaitoKid.ArchipelagoUtilities.Net.Constants;
using KaitoKid.Utilities.Interfaces;
using StardewArchipelago.Archipelago.ApworldData;
using StardewArchipelago.Extensions;
using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData.FruitTrees;
using System;
using StardewArchipelago.Constants.Vanilla;
using StardewValley.Extensions;
using StardewValley.TerrainFeatures;

namespace StardewArchipelago.Locations.Jojapocalypse.Consequences
{
    internal class CropConsequences
    {
        private static ILogger _logger;
        private static IModHelper _modHelper;
        private static ArchipelagoClient _archipelago;
        private static JojaLocationChecker _jojaLocationChecker;

        public static void Initialize(ILogger logger, IModHelper modHelper, ArchipelagoClient archipelago, JojaLocationChecker jojaLocationChecker)
        {
            _logger = logger;
            _modHelper = modHelper;
            _archipelago = archipelago;
            _jojaLocationChecker = jojaLocationChecker;
        }

        // public virtual void newDay(int state)
        public static bool NewDay_ChanceOfDying_Prefix(Crop __instance, int state)
        {
            try
            {
                var numberPurchased = _jojaLocationChecker.CountCheckedLocationsWithTag(LocationTag.CROPSANITY);
                if (numberPurchased <= 0)
                {
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                if (JojapocalypseConsequencesPatcher.RollConsequenceChance(0.005, numberPurchased, nameof(NewDay_ChanceOfDying_Prefix).GetHash(), __instance.currentLocation.Name.GetHash(), (__instance.tilePosition.X*877) + __instance.tilePosition.Y))
                {
                    __instance.Kill();
                }

                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed in {nameof(NewDay_ChanceOfDying_Prefix)}:\n{ex}");
                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
        }

        // private Item TryCreateFruit(FruitTreeFruitData drop)
        public static bool TryCreateFruit_ChanceOfRottenFruit_Prefix(FruitTree __instance, FruitTreeFruitData drop, ref Item __result)
        {
            try
            {
                var numberPurchased = _jojaLocationChecker.CountCheckedLocationsWithTag(LocationTag.CROPSANITY);
                if (numberPurchased <= 0)
                {
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                // When bought 50, about 7.5% chance to produce a proper fruit
                if (JojapocalypseConsequencesPatcher.RollConsequenceChance(0.05, numberPurchased, nameof(TryCreateFruit_ChanceOfRottenFruit_Prefix).GetHash(), __instance.Location.Name.GetHash(), (__instance.Tile.X * 877) + __instance.Tile.Y))
                {
                    var itemId = Game1.random.NextBool() ? QualifiedItemIds.ROTTEN_PLANT_A : QualifiedItemIds.ROTTEN_PLANT_B;
                    __result = ItemRegistry.Create(itemId);
                    return MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
                }

                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed in {nameof(TryCreateFruit_ChanceOfRottenFruit_Prefix)}:\n{ex}");
                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
        }
    }
}
