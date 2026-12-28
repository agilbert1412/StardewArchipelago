using Archipelago.MultiClient.Net.Models;
using KaitoKid.ArchipelagoUtilities.Net.Constants;
using StardewArchipelago.Archipelago;
using StardewArchipelago.Locations;
using StardewArchipelago.Locations.CodeInjections.Vanilla;
using StardewArchipelago.Logging;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Enchantments;
using StardewValley.Internal;
using StardewValley.Locations;
using StardewValley.Tools;
using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley.Extensions;
using StardewValley.GameData.Objects;
using StardewValley.ItemTypeDefinitions;
using Object = StardewValley.Object;

namespace StardewArchipelago.GameModifications.CodeInjections
{
    public class ArtifactsMineralsInjections
    {
        private static LogHandler _logger;
        private static IModHelper _modHelper;
        private static StardewArchipelagoClient _archipelago;
        private static StardewLocationChecker _locationChecker;
        private static Dictionary<string, Dictionary<ParsedItemData, float>> _unboostedArtifactChancesByMap;
        private static Dictionary<string, List<string>> _locationsByArtifactQualifiedId;
        private static Hint[] _activeHints;
        private static uint _dayLastRefreshedHints = 0;

        public static void Initialize(LogHandler logger, IModHelper modHelper, StardewArchipelagoClient archipelago, StardewLocationChecker locationChecker)
        {
            _logger = logger;
            _modHelper = modHelper;
            _archipelago = archipelago;
            _locationChecker = locationChecker;
            _activeHints = _archipelago.GetMyActiveDesiredHints();
            _dayLastRefreshedHints = Game1.stats.DaysPlayed;
            FillUnboostedArtifactChances();
        }

        private static void FillUnboostedArtifactChances(bool force = false)
        {
            if (!force && _unboostedArtifactChancesByMap != null && _locationsByArtifactQualifiedId != null)
            {
                return;
            }

            _unboostedArtifactChancesByMap = new Dictionary<string, Dictionary<ParsedItemData, float>>();
            _locationsByArtifactQualifiedId = new Dictionary<string, List<string>>();
            foreach (var parsedItemData in ItemRegistry.GetObjectTypeDefinition().GetAllData())
            {
                if (parsedItemData.ObjectType != "Arch" && parsedItemData.ObjectType != "Minerals")
                {
                    continue;
                }

                if (parsedItemData.RawData is not ObjectData objectData || objectData.ArtifactSpotChances == null)
                {
                    continue;
                }

                var locationsForThisArtifact = _locationChecker.GetAllLocationsNotCheckedContainingWord(parsedItemData.InternalName).ToList();
                _locationsByArtifactQualifiedId.Add(parsedItemData.QualifiedItemId, locationsForThisArtifact);

                foreach (var (mapName, artifactChanceOnMap) in objectData.ArtifactSpotChances)
                {
                    _unboostedArtifactChancesByMap.TryAdd(mapName, new Dictionary<ParsedItemData, float>());
                    _unboostedArtifactChancesByMap[mapName].Add(parsedItemData, artifactChanceOnMap);
                }
            }
        }

        // public static IEnumerable<ItemQueryResult> RANDOM_ARTIFACT_FOR_DIG_SPOT(string key, string arguments, ItemQueryContext context, bool avoidRepeat, HashSet<string> avoidItemIds, Action<string, string> logError)
        public static bool RandomArtifactForDigSpot_RigOddsForDonatableItems_Prefix(string key, string arguments, ItemQueryContext context, bool avoidRepeat, HashSet<string> avoidItemIds, Action<string, string> logError, ref IEnumerable<ItemQueryResult> __result)
        {
            try
            {
                if (!ModEntry.Instance.Config.EnableBiasedMuseumItemChances)
                {
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                var mapName = context.Location.Name;

                if (!_unboostedArtifactChancesByMap.TryGetValue(mapName, out var unboostedChancesOnMap) || !unboostedChancesOnMap.Any())
                {
                    return MethodPrefix.RUN_ORIGINAL_METHOD;
                }

                var player = context.Player;
                var bonusChance = player.CurrentTool is Hoe currentTool && currentTool.hasEnchantmentOfType<ArchaeologistEnchantment>() ? 2 : 1;
                var artifactChances = new Dictionary<ParsedItemData, float>();
                UpdateHints();
                foreach (var (parsedItemData, unboostedChance) in unboostedChancesOnMap)
                {
                    var totalChance = bonusChance * unboostedChance;
                    if (IsMissingForSomething(parsedItemData))
                    {
                        totalChance = DoubleChance(totalChance);
                        if (IsHintedForSomething(parsedItemData.InternalName, _activeHints))
                        {
                            totalChance = DoubleChance(totalChance);
                        }
                    }

                    artifactChances.Add(parsedItemData, totalChance);
                }

                if (!artifactChances.Any())
                {
                    __result = Array.Empty<ItemQueryResult>();
                    return MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
                }

                var random = context.Random ?? Game1.random;
                var totalOdds = (float)artifactChances.Count;
                var roll = random.NextSingle() * totalOdds;
                var rollIndex = (int)Math.Floor(roll);
                var individualRoll = roll - rollIndex;
                var whichArtifact = artifactChances.Keys.ToArray()[rollIndex];
                var whichArtifactChance = artifactChances[whichArtifact];
                if (individualRoll <= whichArtifactChance)
                {
                    __result = new ItemQueryResult[]
                    {
                        new(ItemRegistry.Create(whichArtifact.QualifiedItemId))
                    };
                    return MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
                }

                __result = Array.Empty<ItemQueryResult>();
                return MethodPrefix.DONT_RUN_ORIGINAL_METHOD;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed in {nameof(RandomArtifactForDigSpot_RigOddsForDonatableItems_Prefix)}:\n{ex}");
                return MethodPrefix.RUN_ORIGINAL_METHOD;
            }
        }

        private static void UpdateHints()
        {
            if (Game1.stats.DaysPlayed == _dayLastRefreshedHints)
            {
                return;
            }

            _activeHints = _archipelago.GetMyActiveDesiredHints();
            _dayLastRefreshedHints = Game1.stats.DaysPlayed;
        }

        public static IEnumerable<Object> GetAllDonatableItems()
        {
            for (var i = 50; i < 600; i++)
            {
                var item = new Object(i.ToString(), 1);
                if (item.Type != null && (item.Type.Equals("Arch") || item.Type.Equals("Minerals")))
                {
                    yield return item;
                }
            }
        }

        public static IEnumerable<Object> GetAllMissingDonatableItems(IEnumerable<Object> allDonatableItems)
        {
            foreach (var donatableItem in allDonatableItems)
            {
                if (!IsMissingForSomething(donatableItem))
                {
                    continue;
                }

                yield return donatableItem;
            }
        }

        private static bool IsMissingForSomething(Object donatableItem)
        {
            return IsMissingForSomething(donatableItem.QualifiedItemId);
        }

        private static bool IsMissingForSomething(ParsedItemData donatableItem)
        {
            return IsMissingForSomething(donatableItem.QualifiedItemId);
        }

        private static bool IsMissingForSomething(string qualifiedItemId)
        {
            return !LibraryMuseum.HasDonatedArtifact(qualifiedItemId) || AnyLocationMissing(qualifiedItemId);
        }

        private static bool AnyLocationMissing(string qualifiedItemId)
        {
            foreach (var locationName in _locationsByArtifactQualifiedId[qualifiedItemId].ToArray())
            {
                if (_locationChecker.IsLocationMissing(locationName))
                {
                    return true;
                }

                _locationsByArtifactQualifiedId.Remove(locationName);
            }

            return false;
        }

        private static bool IsHintedForSomething(Object donatableItem, Hint[] hints)
        {
            return hints.Any(hint => IsItemRelevantForHint(hint, donatableItem));
        }

        private static bool IsHintedForSomething(string donatableItemName, Hint[] hints)
        {
            return hints.Any(hint => IsItemRelevantForHint(hint, donatableItemName));
        }

        public static Dictionary<Object, string> GetAllHintedDonatableItems(IEnumerable<Object> allMissingDonatableItems)
        {
            var hints = _archipelago.GetMyActiveDesiredHints();
            var donatableItems = new Dictionary<Object, string>();
            foreach (var donatableItem in allMissingDonatableItems)
            {
                var relevantHint = hints.FirstOrDefault(hint => IsItemRelevantForHint(hint, donatableItem));
                if (relevantHint == null)
                {
                    continue;
                }

                var playerName = _archipelago.GetPlayerName(relevantHint.ReceivingPlayer);
                var text =
                    $"I found something interesting, and I hear {playerName} wants someone to donate it to the Museum...";
                donatableItems.Add(donatableItem, text);
            }

            return donatableItems;
        }

        public static bool IsItemRelevantForHint(Hint hint, Object item)
        {
            return IsItemRelevantForHint(hint, item.Name);
        }

        public static bool IsItemRelevantForHint(Hint hint, string itemName)
        {
            var locationName = _archipelago.GetLocationName(hint);
            var isDirectlyNeeded = locationName.Contains(itemName, StringComparison.InvariantCultureIgnoreCase);
            if (isDirectlyNeeded)
            {
                return true;
            }

            if (locationName == $"{MuseumInjections.MUSEUMSANITY_PREFIX} {MuseumInjections.MUSEUMSANITY_DWARF_SCROLLS}")
            {
                return itemName.Contains("Dwarf Scroll");
            }

            if (locationName == $"{MuseumInjections.MUSEUMSANITY_PREFIX} {MuseumInjections.MUSEUMSANITY_SKELETON_FRONT}")
            {
                return itemName is "Prehistoric Skull" or "Skeletal Hand" or "Prehistoric Scapula";
            }

            if (locationName == $"{MuseumInjections.MUSEUMSANITY_PREFIX} {MuseumInjections.MUSEUMSANITY_SKELETON_MIDDLE}")
            {
                return itemName is "Prehistoric Rib" or "Prehistoric Vertebra";
            }

            if (locationName == $"{MuseumInjections.MUSEUMSANITY_PREFIX} {MuseumInjections.MUSEUMSANITY_SKELETON_BACK}")
            {
                return itemName is "Prehistoric Tibia" or "Skeletal Tail";
            }

            return false;
        }

        private static float DoubleChance(float chance)
        {
            if (chance < 0 || chance > 1)
            {
                throw new ArgumentException($"Tried to double a chance that was outside the valid bounds. Chance: {chance}");
            }

            var chanceToMiss = 1 - chance;
            var halfChanceToMiss = chanceToMiss / 2;
            var doubledChanceToHit = 1 - halfChanceToMiss;
            return doubledChanceToHit;
        }
    }
}
