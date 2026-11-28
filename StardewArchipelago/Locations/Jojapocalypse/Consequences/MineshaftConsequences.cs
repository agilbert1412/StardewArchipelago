using KaitoKid.ArchipelagoUtilities.Net;
using KaitoKid.ArchipelagoUtilities.Net.Client;
using KaitoKid.ArchipelagoUtilities.Net.Constants;
using KaitoKid.Utilities.Interfaces;
using StardewArchipelago.Archipelago.ApworldData;
using StardewArchipelago.Constants.Vanilla;
using StardewArchipelago.Extensions;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Extensions;
using StardewValley.Objects;
using System;
using StardewArchipelago.Items.Traps;

namespace StardewArchipelago.Locations.Jojapocalypse.Consequences
{
    internal class MineshaftConsequences
    {
        private static ILogger _logger;
        private static IModHelper _modHelper;
        private static ArchipelagoClient _archipelago;
        private static JojaLocationChecker _jojaLocationChecker;
        private static TrapExecutor _trapExecutor;

        public static void Initialize(ILogger logger, IModHelper modHelper, ArchipelagoClient archipelago, JojaLocationChecker jojaLocationChecker)
        {
            _logger = logger;
            _modHelper = modHelper;
            _archipelago = archipelago;
            _jojaLocationChecker = jojaLocationChecker;
        }

        public static void LateInitialize(TrapExecutor trapExecutor)
        {
            _trapExecutor = trapExecutor;
        }

        public static bool CanUseElevatorToday()
        {
            var numberElevatorsPurchased = _jojaLocationChecker.CountCheckedLocationsWithTag(LocationTag.ELEVATOR);
            if (JojapocalypseConsequencesPatcher.RollConsequenceChance(0.1, numberElevatorsPurchased))
            {
                return false;
            }
            return true;
        }

        // public override bool checkForAction(Farmer who, bool justCheckingForActivity = false)
        public static bool CheckForAction_TrappedChests_Prefix(Chest __instance, Farmer who, bool justCheckingForActivity, ref bool __result)
        {
            try
            {
                if (justCheckingForActivity || __instance.giftbox.Value || __instance.playerChest.Value || Game1.mine == null || Game1.mine.mineLevel < 121)
                {
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                if (__instance.Items.Count <= 0)
                {
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                var numberPurchased = _jojaLocationChecker.CountCheckedLocationsWithTag(LocationTag.THE_MINES_TREASURE);
                if (numberPurchased <= 0)
                {
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                // When bought all 11, about 8.5% chance to have a real chest with a real item
                if (JojapocalypseConsequencesPatcher.RollConsequenceChance(0.2, numberPurchased, nameof(CheckForAction_TrappedChests_Prefix).GetHash(), Game1.mine.mineLevel, (__instance.TileLocation.X * 877) + __instance.TileLocation.Y))
                {
                    who.currentLocation.playSound("openChest");
                    if (__instance.synchronized.Value)
                    {
                        __instance.GetMutex().RequestLock(() => __instance.openChestEvent.Fire());
                    }
                    else
                    {
                        __instance.performOpenChest();
                    }

                    __instance.Items.Clear();
                    Game1.mine.chestConsumed();
                    _trapExecutor.BombSpawner.SpawnBomb(numberPurchased*2);

                    return MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
                }


                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed in {nameof(CheckForAction_TrappedChests_Prefix)}:\n{ex}");
                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
        }
    }
}
