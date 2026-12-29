using KaitoKid.ArchipelagoUtilities.Net;
using KaitoKid.Utilities.Interfaces;
using StardewArchipelago.Archipelago;
using StardewArchipelago.Archipelago.ApworldData;
using StardewArchipelago.Archipelago.SlotData.SlotEnums;
using StardewArchipelago.Constants;
using StardewArchipelago.GameModifications.Seasons;
using StardewArchipelago.Items.Unlocks.Vanilla;
using StardewArchipelago.Locations.CodeInjections.Vanilla;
using StardewArchipelago.Locations.Festival;
using StardewArchipelago.Locations.ShopStockModifiers;
using StardewArchipelago.Stardew.NameMapping;
using StardewValley;
using StardewValley.Locations;
using System;
using System.Collections.Generic;
using System.Linq;
using StardewArchipelago.Constants.Vanilla;

namespace StardewArchipelago.Locations.Jojapocalypse
{
    public class JojapocalypseFiltering
    {
        private readonly ILogger _logger;
        private readonly StardewArchipelagoClient _archipelago;
        private readonly LocationChecker _locationChecker;
        private CompoundNameMapper _nameMapper;

        public JojapocalypseFiltering(ILogger logger, StardewArchipelagoClient archipelago, LocationChecker locationChecker)
        {
            _logger = logger;
            _archipelago = archipelago;
            _locationChecker = locationChecker;
            _nameMapper = new CompoundNameMapper(archipelago.SlotData);
        }

        public bool CanPurchaseJojapocalypseLocation(StardewArchipelagoLocation location)
        {
            var nameWords = location.Name.Split(" ");
            for (var i = 0; i < nameWords.Length; i++)
            {
                if (!ValidateNumberedLocation(nameWords, i))
                {
                    return false;
                }
            }

            if (!ValidateKeywordsLocation(nameWords, 0))
            {
                return false;
            }

            if (!ValidateMasteriesLocation(location.Name))
            {
                return false;
            }

            if (!ValidateNPCLocation(location.Name))
            {
                return false;
            }

            if (!ValidateSeasonalLocation(location))
            {
                return false;
            }

            if (!ValidateSpecialOrderLocation(location))
            {
                return false;
            }

            if (!ValidateHarvestLocation(location))
            {
                return false;
            }

            if (!ValidateSecretNoteLocation(location.Name))
            {
                return false;
            }

            if (!ValidateCommunityCenterLocation(location))
            {
                return false;
            }

            if (!ValidateFishsanityLocation(location))
            {
                return false;
            }

            if (!ValidateShipsanityLocation(location))
            {
                return false;
            }

            if (!ValidateCooksanityLocation(location))
            {
                return false;
            }

            if (!ValidateCraftsanityLocation(location))
            {
                return false;
            }

            if (!ValidateMovieLocation(location))
            {
                return false;
            }

            return true;
        }

        private bool ValidateNumberedLocation(string[] nameWords, int i)
        {
            if (!int.TryParse(nameWords[i], out var number))
            {
                return true;
            }

            if (number <= 1)
            {
                return true;
            }

            for (var j = number - 1; j >= 0; j--)
            {
                var previousNumberLocation = MergeWords(nameWords, i, j.ToString());
                if (_locationChecker.IsLocationMissing(previousNumberLocation))
                {
                    return false;
                }
            }
            return true;
        }

        private bool ValidateKeywordsLocation(string[] nameWords, int i)
        {
            var word = nameWords[i];

            if (!_keywordsToReplace.ContainsKey(word))
            {
                return true;
            }

            var keywords = _keywordsToReplace[word];

            foreach (var keyword in keywords)
            {
                var replacedLocation = MergeWords(nameWords, i, keyword);
                if (_locationChecker.IsLocationMissing(replacedLocation))
                {
                    return false;
                }
            }

            return true;
        }

        private bool ValidateMasteriesLocation(string locationName)
        {
            var words = locationName.Split(" ");
            if (words.Length != 2)
            {
                return true;
            }

            var skill = words[0];
            var mastery = words[1];
            if (mastery != "Mastery")
            {
                return true;
            }

            for (var i = 0; i <= 10; i++)
            {
                var skillLocation = $"Level {i} {skill}";
                if (_locationChecker.IsLocationMissing(skillLocation))
                {
                    return false;
                }
            }

            return true;
        }

        private bool ValidateNPCLocation(string locationName)
        {
            if (!locationName.EndsWith(" <3"))
            {
                return true;
            }

            foreach (var (name, characterData) in Game1.characterData)
            {
                if (characterData.CanSocialize != null && characterData.CanSocialize.Equals("FALSE", StringComparison.InvariantCultureIgnoreCase))
                {
                    continue;
                }

                if (!locationName.Contains(name))
                {
                    continue;
                }

                if (!Game1.player.friendshipData.ContainsKey(name))
                {
                    return false;
                }
            }

            return true;
        }

        private bool ValidateSeasonalLocation(StardewArchipelagoLocation location)
        {
            if (!ValidateFestivalLocation(location))
            {
                return false;
            }
            if (!ValidateQuestLocation(location))
            {
                return false;
            }
            return true;
        }

        private bool ValidateFestivalLocation(StardewArchipelagoLocation location)
        {
            if (!location.LocationTags.Contains(LocationTag.FESTIVAL) && !location.LocationTags.Contains(LocationTag.FESTIVAL_HARD))
            {
                return true;
            }

            var festivalDates = DataLoader.Festivals_FestivalDates(Game1.content);
            var festivalNames = festivalDates.ToDictionary(x => x.Value, x => x.Key);

            foreach (var (festivalIdentifier, locations) in FestivalLocationNames.LocationsByFestival)
            {
                if (!locations.Contains(location.Name))
                {
                    continue;
                }

                var season = festivalIdentifier.Split(" ").First();
                if (festivalNames.ContainsKey(festivalIdentifier))
                {
                    var festivalDateKey = festivalNames[festivalIdentifier];
                    var numbers = "0123456789".ToCharArray();
                    var indexSplit = festivalDateKey.IndexOfAny(numbers);
                    season = festivalDateKey.Substring(0, indexSplit);
                }

                return SeasonsRandomizer.GetUnlockedSeasons().Contains(season, StringComparer.InvariantCultureIgnoreCase);
            }

            return true;
        }

        private bool ValidateQuestLocation(StardewArchipelagoLocation location)
        {
            if (!location.LocationTags.Contains(LocationTag.STORY_QUEST))
            {
                return true;
            }

            var questsBySeason = new Dictionary<string, IEnumerable<string>>
            {
                { "Spring", new[] { "Robin's Lost Axe", "Jodi's Request", "Fresh Fruit", "Granny's Gift" }.Select(x => $"Quest: {x}") },
                { "Summer", new[] { "Crop Research", "Knee Therapy", "Aquatic Research", "A Soldier's Star" }.Select(x => $"Quest: {x}") },
                { "Fall", new[] { "Blackberry Basket", "Cow's Delight", "Carving Pumpkins" }.Select(x => $"Quest: {x}").ToArray() },
                { "Winter", new[] { "A Winter Mystery", "Catch A Squid", "Fish Stew", "Catch a Lingcod" }.Select(x => $"Quest: {x}") },
            };

            var bannedQuests = new List<string>();
            foreach (var (season, quests) in questsBySeason)
            {
                if (!SeasonsRandomizer.GetUnlockedSeasons().Contains(season))
                {
                    bannedQuests.AddRange(quests);
                }
            }

            return !bannedQuests.Contains(location.Name);
        }

        private bool ValidateSpecialOrderLocation(StardewArchipelagoLocation location)
        {
            if (!ValidateOrderBoardLocation(location))
            {
                return false;
            }

            if (!ValidateQiOrderLocation(location))
            {
                return false;
            }

            return true;
        }

        private bool ValidateOrderBoardLocation(StardewArchipelagoLocation location)
        {
            if (!location.LocationTags.Contains(LocationTag.SPECIAL_ORDER_BOARD))
            {
                return true;
            }

            return _archipelago.HasReceivedItem(VanillaUnlockManager.SPECIAL_ORDER_BOARD_AP_NAME);
        }

        private bool ValidateQiOrderLocation(StardewArchipelagoLocation location)
        {
            if (!location.LocationTags.Contains(LocationTag.SPECIAL_ORDER_QI))
            {
                return true;
            }

            return true;
        }

        private bool ValidateHarvestLocation(StardewArchipelagoLocation location)
        {
            if (!location.LocationTags.Contains(LocationTag.CROPSANITY))
            {
                return true;
            }

            var cropName = location.Name["Harvest ".Length..];
            var seedNames = new[]
            {
                $"{cropName} Seeds",
                $"{cropName} Starter",
                $"{cropName} Bulb",
                $"{cropName} Shoot",
                $"{cropName} Sapling",
                $"{cropName} Tuber",
                $"{cropName} Bean",
            };

            var oneItemExists = seedNames.Any(x => _archipelago.DataPackageCache.GetLocalItemId(x) != -1);
            if (!oneItemExists)
            {
                return true;
            }

            return seedNames.Any(x => _archipelago.HasReceivedItem(x));
        }

        private bool ValidateSecretNoteLocation(string locationName)
        {
            if (!locationName.Contains("Secret Note"))
            {
                return true;
            }

            return _archipelago.HasReceivedItem(APItem.MAGNIFYING_GLASS);
        }

        private bool ValidateCommunityCenterLocation(StardewArchipelagoLocation location)
        {
            if (!ValidateBundleRoomLocation(location))
            {
                return false;
            }

            if (!ValidateBundleLocation(location))
            {
                return false;
            }

            return true;
        }

        private bool ValidateBundleRoomLocation(StardewArchipelagoLocation location)
        {
            if (!location.LocationTags.Contains(LocationTag.COMMUNITY_CENTER_ROOM))
            {
                return true;
            }

            var room = location.Name["Complete ".Length..];

            var communityCenter = (CommunityCenter)Game1.getLocationFromName("CommunityCenter");
            foreach (var (bundleKey, bundleData) in Game1.netWorldState.Value.BundleData)
            {
                var bundleRoom = bundleKey.Split("/").First();
                if (!bundleRoom.Equals(room))
                {
                    continue;
                }

                var bundleIndex = int.Parse(bundleKey.Split("/").Last());
                var bundleName = bundleData.Split("/").First();
                var isComplete = communityCenter.isBundleComplete(bundleIndex);
                if (!isComplete && _locationChecker.IsLocationMissing($"{bundleName} Bundle"))
                {
                    return false;
                }
            }

            return true;
        }

        private bool ValidateBundleLocation(StardewArchipelagoLocation location)
        {
            if (!location.LocationTags.Contains(LocationTag.COMMUNITY_CENTER_BUNDLE))
            {
                return true;
            }

            return _archipelago.HasReceivedItem(APItem.FOREST_MAGIC);
        }

        private bool ValidateFishsanityLocation(StardewArchipelagoLocation location)
        {
            if (!location.LocationTags.Contains(LocationTag.FISHSANITY))
            {
                return true;
            }

            return _archipelago.SlotData.Fishsanity == Fishsanity.None || _archipelago.HasReceivedItem(ToolUnlockManager.PROGRESSIVE_FISHING_ROD);
        }

        private bool ValidateShipsanityLocation(StardewArchipelagoLocation location)
        {
            if (!location.LocationTags.Contains(LocationTag.SHIPSANITY))
            {
                return true;
            }

            return !_archipelago.SlotData.BuildingProgression.HasFlag(BuildingProgression.Progressive) || _archipelago.HasReceivedItem(CarpenterShopStockModifier.BUILDING_SHIPPING_BIN);
        }

        private bool ValidateCooksanityLocation(StardewArchipelagoLocation location)
        {
            if (!location.LocationTags.Contains(LocationTag.COOKSANITY))
            {
                return true;
            }

            if (_archipelago.SlotData.BuildingProgression.HasFlag(BuildingProgression.Progressive) && !_archipelago.HasReceivedItem(CarpenterInjections.BUILDING_PROGRESSIVE_HOUSE))
            {
                return false;
            }

            var prefix = "Cook ";
            if (!location.Name.StartsWith(prefix, StringComparison.InvariantCultureIgnoreCase))
            {
                return true;
            }

            var recipe = location.Name[prefix.Length..].Trim();
            if (Game1.player.knowsRecipe(recipe))
            {
                return true;
            }

            var mappedName = _nameMapper.GetRecipeName(recipe);
            if (Game1.player.knowsRecipe(mappedName))
            {
                return true;
            }

            var internalName = GetInternalRecipeName(mappedName);
            return Game1.player.knowsRecipe(internalName);
        }

        private string GetInternalRecipeName(string recipeName)
        {
            var internalRecipeName = recipeName;

            foreach (var (internalName, realName) in NameAliases.RecipeNameAliases)
            {
                if (internalRecipeName.Contains(realName))
                {
                    internalRecipeName = internalRecipeName.Replace(realName, internalName);
                }
            }

            return internalRecipeName;
        }

        private bool ValidateCraftsanityLocation(StardewArchipelagoLocation location)
        {
            if (!location.LocationTags.Contains(LocationTag.CRAFTSANITY_CRAFT))
            {
                return true;
            }

            var prefix = "Craft ";
            if (!location.Name.StartsWith(prefix, StringComparison.InvariantCultureIgnoreCase))
            {
                return true;
            }

            var recipe = location.Name[prefix.Length..].Trim();
            if (Game1.player.knowsRecipe(recipe))
            {
                return true;
            }

            var mappedName = _nameMapper.GetRecipeName(recipe);
            if (Game1.player.knowsRecipe(mappedName))
            {
                return true;
            }

            return false;
        }

        private bool ValidateMovieLocation(StardewArchipelagoLocation location)
        {
            if (!location.LocationTags.Contains(LocationTag.ANY_MOVIE) && !location.LocationTags.Contains(LocationTag.MOVIE) && !location.LocationTags.Contains(LocationTag.MOVIE_SNACK))
            {
                return true;
            }

            return _archipelago.GetReceivedItemCount(APItem.MOVIE_THEATER) >= 2;
        }

        private string MergeWords(string[] nameWords, int splitIndex, string replacementItem)
        {
            var previousNumberLocationNameWords = new List<string>();
            previousNumberLocationNameWords.AddRange(nameWords.Take(splitIndex));
            if (!string.IsNullOrWhiteSpace(replacementItem))
            {
                previousNumberLocationNameWords.Add(replacementItem);
            }
            previousNumberLocationNameWords.AddRange(nameWords.Skip(splitIndex + 1));
            var previousNumberLocation = string.Join(" ", previousNumberLocationNameWords);
            return previousNumberLocation;
        }

        private readonly Dictionary<string, string[]> _keywordsToReplace = new()
        {
            // Tools
            { "Basic", new[] { "" } },
            { "Copper", new[] { "", "Basic" } },
            { "Iron", new[] { "", "Basic", "Copper" } },
            { "Steel", new[] { "", "Basic", "Copper" } },
            { "Gold", new[] { "", "Basic", "Copper", "Iron", "Steel" } },
            { "Iridium", new[] { "", "Basic", "Copper", "Iron", "Steel", "Gold" } },

            // Backpacks & Buildings
            { "Big", new[] { "" } },
            { "Large", new[] { "", "Small" } },
            { "Deluxe", new[] { "", "Big", "Large", "Small" } },
            { "Premium", new[] { "", "Large", "Deluxe", "Small" } },
        };
    }
}
