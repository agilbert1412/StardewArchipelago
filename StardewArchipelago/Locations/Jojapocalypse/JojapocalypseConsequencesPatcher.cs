using HarmonyLib;
using KaitoKid.Utilities.Interfaces;
using Microsoft.Xna.Framework;
using StardewArchipelago.Archipelago;
using StardewArchipelago.Items.Traps;
using StardewArchipelago.Locations.Jojapocalypse.Consequences;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Locations;
using StardewValley.Menus;
using StardewValley.Minigames;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;
using System;
using StardewValley.Quests;
using Object = StardewValley.Object;

namespace StardewArchipelago.Locations.Jojapocalypse
{
    public class JojapocalypseConsequencesPatcher
    {
        private readonly ILogger _logger;
        private readonly StardewArchipelagoClient _archipelago;
        private readonly Harmony _harmony;
        private readonly IModHelper _modHelper;
        private readonly JojaLocationChecker _jojaLocationChecker;
        private TrapExecutor _trapExecutor;

        public JojapocalypseConsequencesPatcher(ILogger logger, IModHelper modHelper, Harmony harmony, StardewArchipelagoClient archipelago, JojaLocationChecker jojaLocationChecker)
        {
            _logger = logger;
            _archipelago = archipelago;
            _harmony = harmony;
            _modHelper = modHelper;
            _jojaLocationChecker = jojaLocationChecker;

            InitializeAllConsequences();
        }

        private void InitializeAllConsequences()
        {
            ToolConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Tools take extra energy to swing
            CropConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Crops sometimes die, Fruit Trees sometimes produce rotten plants
            MineshaftConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // The elevator undergoes maintenance, Skull cavern treasures contain bombs
            SkillsConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Natural resources spawn less
            BuildingConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Buildings take longer to build
            QuestConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Help Wanteds get rejected sometimes
            ArcadeConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Arcade Machines timescale increases
            TravelingCartConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Sometimes she doesn't come to pelican town
            FishingConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Sometimes you catch trash instead of fish
            GeodeConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Museumsanity should make geodes sometimes empty
            // Artifact spot related checks should reduce the spawn rate of artifact spots
            // Festivals get sometimes cancelled
            // Desert Festival and skull cavern should increase Bus cost (?)
            SpecialOrderConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Special orders require extras
            // Ginger island should increase boat cost (?)
            // Baby should decrease friendship with spouse
            // Monstersanity should decrease combat prowess
            ShippingConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Your global profit margin reduces
            CraftingCookingConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Chance of failing crafts, chance of using extra unrelated items
            BooksanityConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // You fail at reading books
            // Secretsanity should decrease secret note spawn chance
            // Movie should increase ticket and snack costs
            HatConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Hatsanity sometimes your hat falls off lmao
            EatConsequences.Initialize(_logger, _modHelper, _archipelago, _jojaLocationChecker); // Eatsanity should decrease food efficiency. Also sometimes you drop the food on the floor instead of eating it
        }

        public void OnUpdateTicked(UpdateTickedEventArgs updateTickedEventArgs)
        {
            HatConsequences.OnUpdateTicked(updateTickedEventArgs);
        }

        public void PatchAllConsequences(TrapExecutor trapExecutor)
        {
            _trapExecutor = trapExecutor;

            _harmony.Patch(
                original: AccessTools.Method(typeof(Tool), nameof(Tool.DoFunction)),
                postfix: new HarmonyMethod(typeof(ToolConsequences), nameof(ToolConsequences.DoFunction_ConsumeExtraEnergy_Postfix))
            );

            _harmony.Patch(
                original: AccessTools.Method(typeof(Crop), nameof(Crop.newDay)),
                prefix: new HarmonyMethod(typeof(CropConsequences), nameof(CropConsequences.NewDay_ChanceOfDying_Prefix))
            );

            _harmony.Patch(
                original: AccessTools.Method(typeof(FruitTree), "TryCreateFruit"),
                prefix: new HarmonyMethod(typeof(CropConsequences), nameof(CropConsequences.TryCreateFruit_ChanceOfRottenFruit_Prefix))
            );

            MineshaftConsequences.LateInitialize(_trapExecutor);
            _harmony.Patch(
                original: AccessTools.Method(typeof(Chest), nameof(Chest.checkForAction)),
                prefix: new HarmonyMethod(typeof(MineshaftConsequences), nameof(MineshaftConsequences.CheckForAction_TrappedChests_Prefix))
            );

            PatchSkillConsequences();

            _harmony.Patch(
                original: AccessTools.Method(typeof(FishingRod), nameof(FishingRod.pullFishFromWater)),
                prefix: new HarmonyMethod(typeof(FishingConsequences), nameof(FishingConsequences.PullFishFromWater_ReplaceWithTrash_Prefix))
            );

            _harmony.Patch(
                original: AccessTools.Method(typeof(CraftingPage), "clickCraftingRecipe"),
                prefix: new HarmonyMethod(typeof(CraftingCookingConsequences), nameof(CraftingCookingConsequences.ClickCraftingRecipe_ChanceOfFailingCraft_Prefix))
            );

            _harmony.Patch(
                original: AccessTools.Method(typeof(Object), "readBook"),
                prefix: new HarmonyMethod(typeof(BooksanityConsequences), nameof(BooksanityConsequences.ReadBook_Booksanity_Prefix))
            );

            _harmony.Patch(
                original: AccessTools.Method(typeof(Utility), nameof(Utility.getTreasureFromGeode)),
                prefix: new HarmonyMethod(typeof(GeodeConsequences), nameof(GeodeConsequences.GetTreasureFromGeode_SometimesTrash_Prefix))
            );

            _harmony.Patch(
                original: AccessTools.Method(typeof(Building), nameof(Building.CreateInstanceFromId)),
                postfix: new HarmonyMethod(typeof(BuildingConsequences), nameof(BuildingConsequences.CreateInstanceFromId_AddConstructionDays_Postfix))
            );

            _harmony.Patch(
                original: AccessTools.Method(typeof(Quest), nameof(Quest.questComplete)),
                prefix: new HarmonyMethod(typeof(QuestConsequences), nameof(QuestConsequences.QuestComplete_SometimesRejected_Prefix))
            );

            PatchArcadeConsequences();

            _harmony.Patch(
                original: AccessTools.Method(typeof(Farmer), nameof(Farmer.doneEating)),
                prefix: new HarmonyMethod(typeof(EatConsequences), nameof(EatConsequences.DoneEating_DropOnTheFloor_Prefix))
            );
        }

        private void PatchSkillConsequences()
        {
            _harmony.Patch(
                original: AccessTools.Method(typeof(Crop), nameof(Crop.newDay)),
                prefix: new HarmonyMethod(typeof(SkillsConsequences), nameof(SkillsConsequences.NewDay_ChanceOfNotGrowing_Prefix))
            );
            _harmony.Patch(
                original: AccessTools.Method(typeof(Tree), nameof(Tree.dayUpdate)),
                prefix: new HarmonyMethod(typeof(SkillsConsequences), nameof(SkillsConsequences.DayUpdate_ChanceToNotGrowTree_Prefix))
            );
            _harmony.Patch(
                original: AccessTools.Method(typeof(FishingRod), "calculateTimeUntilFishingBite"),
                postfix: new HarmonyMethod(typeof(SkillsConsequences), nameof(SkillsConsequences.CalculateTimeUntilFishingBite_AddTimePerFish_Postfix))
            );
            _harmony.Patch(
                original: AccessTools.Method(typeof(MineShaft), "adjustLevelChances"),
                postfix: new HarmonyMethod(typeof(SkillsConsequences), nameof(SkillsConsequences.AdjustLevelChances_FewerThingsInMine_Postfix))
            );
        }

        private void PatchArcadeConsequences()
        {
            _harmony.Patch(
                original: AccessTools.Method(typeof(AbigailGame), nameof(AbigailGame.tick)),
                prefix: new HarmonyMethod(typeof(ArcadeConsequences), nameof(ArcadeConsequences.Tick_IncreaseJotPKTimescale_Prefix))
            );
            _harmony.Patch(
                original: AccessTools.Method(typeof(AbigailGame), nameof(AbigailGame.getMovementSpeed)),
                postfix: new HarmonyMethod(typeof(ArcadeConsequences), nameof(ArcadeConsequences.GetMovementSpeed_IncreaseJotPKTimescale_Postfix))
            );
            _harmony.Patch(
                original: AccessTools.Constructor(typeof(AbigailGame.CowboyMonster), new[] { typeof(int), typeof(int), typeof(int), typeof(Point) }),
                postfix: new HarmonyMethod(typeof(ArcadeConsequences), nameof(ArcadeConsequences.CowboyMonsterConstructor1_IncreaseJotPKTimescale_Postfix))
            );
            _harmony.Patch(
                original: AccessTools.Constructor(typeof(AbigailGame.CowboyMonster), new[] { typeof(int), typeof(Point) }),
                postfix: new HarmonyMethod(typeof(ArcadeConsequences), nameof(ArcadeConsequences.CowboyMonsterConstructor2_IncreaseJotPKTimescale_Postfix))
            );
            _harmony.Patch(
                original: AccessTools.Constructor(typeof(AbigailGame.CowboyBullet), new[] { typeof(Point), typeof(Point), typeof(int) }),
                postfix: new HarmonyMethod(typeof(ArcadeConsequences), nameof(ArcadeConsequences.CowboyBulletConstructor1_IncreaseJotPKTimescale_Postfix))
            );
            _harmony.Patch(
                original: AccessTools.Constructor(typeof(AbigailGame.CowboyBullet), new[] { typeof(Point), typeof(int), typeof(int) }),
                postfix: new HarmonyMethod(typeof(ArcadeConsequences), nameof(ArcadeConsequences.CowboyBulletConstructor2_IncreaseJotPKTimescale_Postfix))
            );
            _harmony.Patch(
                original: AccessTools.Method(typeof(MineCart), nameof(MineCart.tick)),
                prefix: new HarmonyMethod(typeof(ArcadeConsequences), nameof(ArcadeConsequences.Tick_IncreaseJunimoKartTimescale_Prefix))
            );
        }

        public static bool RollConsequenceChance(double chancePerPurchase, int numberPurchased, double seedA = 0.0, double seedB = 0.0, double seedC = 0.0)
        {
            var chanceEvent = GetEventChance(chancePerPurchase, numberPurchased);
            var random = Utility.CreateDaySaveRandom(seedA, seedB, seedC);
            return random.NextDouble() <= chanceEvent;
        }

        public static double GetEventChance(double chancePerPurchase, int numberPurchased)
        {
            var chanceEventPerPurchase = chancePerPurchase;
            var chanceNotEventPerPurchase = 1 - chanceEventPerPurchase;
            var chanceNotEvent = Math.Pow(chanceNotEventPerPurchase, numberPurchased);
            var chanceEvent = 1 - chanceNotEvent;

            return chanceEvent;
        }
    }
}
