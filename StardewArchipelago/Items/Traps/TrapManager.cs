using HarmonyLib;
using KaitoKid.ArchipelagoUtilities.Net.Client;
using KaitoKid.Utilities.Interfaces;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewArchipelago.Archipelago;
using StardewArchipelago.Constants;
using StardewArchipelago.Items.Mail;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Characters;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Object = StardewValley.Object;

namespace StardewArchipelago.Items.Traps
{
    public class TrapManager
    {
        private const string BURNT = "Burnt";
        private const string DARKNESS = "Darkness";
        private const string FROZEN = "Frozen";
        private const string JINXED = "Jinxed";
        private const string NAUSEATED = "Nauseated";
        private const string SLIMED = "Slimed";
        private const string WEAKNESS = "Weakness";
        private const string TAXES = "Taxes";
        private const string RANDOM_TELEPORT = "Random Teleport";
        private const string CROWS = "The Crows";
        private const string MONSTERS = "Monsters";
        private const string ENTRANCE_RESHUFFLE = "Entrance Reshuffle";
        private const string DEBRIS = "Debris";
        private const string SHUFFLE = "Shuffle";
        private const string WINTER = "Temporary Winter";
        private const string PARIAH = "Pariah";
        private const string DROUGHT = "Drought";
        private const string TIME_FLIES = "Time Flies";
        private const string BABIES = "Babies";
        private const string MEOW = "Meow";
        private const string BARK = "Bark";
        private const string DEPRESSION = "Depression";
        private const string UNGROWTH = "Benjamin Budton";
        private const string INFLATION = "Inflation";
        private const string BOMB = "Bomb";
        private const string NUDGE = "Nudge";

        private const string BUTTERFINGERS = "Butterfingers";
        private const string SALE = "Sale";
        private const string EXOTIC = "Exotic";
        private const string ENCUMBERED = "Encumbered";
        private const string SPOILED = "Spoiled";
        private const string SUPER_MONSTER = "Super Monster";
        private const string WE_MOO_UNSEEN = "We Moo Unseen";
        private const string CONSTRUCTION = "Construction";
        private const string ERROR = "Error";
        private const string CUTSCENE = "Cutscene";
        private const string LORAX = "Lorax";
        private const string CLIMATE_CHANGE = "Climate Change";
        private const string NOISE = "Noise";
        private const string FISHING = "Fishing";
        private const string MENU = "Menu";
        private const string EMOTE = "Emote";
        private const string MAKEOVER = "Makeover";
        private const string BACK_TO_SCHOOL = "Back To School";
        private const string TIRED = "Tired";
        private const string INJURY = "Injury";
        private const string REVERSE = "Reverse";
        private const string ZELDA = "Zelda";
        private const string SHORTS = "Shorts";
        private const string ZOOM = "Zoom";
        private const string SLIPPERY = "Slippery";

        private const string TRAPS = "Traps";

        private static ILogger _logger;
        private readonly IModHelper _helper;
        private readonly Harmony _harmony;
        private static StardewArchipelagoClient _archipelago;
        public readonly TrapExecutor TrapExecutor;
        public readonly TrapExecutor EasierTrapExecutor;
        private readonly GiftTrapManager _giftTrapManager;

        private readonly Dictionary<string, Action<TrapExecutor>> _traps;

        private ConcurrentQueue<QueuedTrap> _queuedTraps;
        private object _trapLock = new();

        public TrapManager(ILogger logger, IModHelper helper, Harmony harmony, StardewArchipelagoClient archipelago, TrapExecutor trapExecutor, GiftTrapManager giftTrapManager)
        {
            _logger = logger;
            _helper = helper;
            _harmony = harmony;
            _archipelago = archipelago;
            _giftTrapManager = giftTrapManager;
            TrapExecutor = trapExecutor;
            EasierTrapExecutor = TrapExecutor.GetEasierTrapExecutor();
            _traps = new Dictionary<string, Action<TrapExecutor>>();
            RegisterTraps();
            _queuedTraps = new ConcurrentQueue<QueuedTrap>();
            _giftTrapManager.AssignTrapQueue(_queuedTraps);

            _harmony.Patch(
                original: AccessTools.Method(typeof(NPC), nameof(NPC.update), new[] { typeof(GameTime), typeof(GameLocation) }),
                postfix: new HarmonyMethod(typeof(TrapExecutor), nameof(TrapExecutor.Update_ShunPlayer_Postfix))
            );
            _harmony.Patch(
                original: AccessTools.Method(typeof(NPC), nameof(NPC.MovePosition)),
                prefix: new HarmonyMethod(typeof(TrapExecutor), nameof(TrapExecutor.MovePosition_SkipIfShunningPlayer_Prefix))
            );
            _harmony.Patch(
                original: AccessTools.Method(typeof(Object), nameof(Object.salePrice)),
                prefix: new HarmonyMethod(typeof(TrapExecutor), nameof(TrapExecutor.SalePrice_GetCorrectInflation_Prefix))
            );

            _harmony.Patch(
                original: AccessTools.Method(typeof(Farmer), nameof(Farmer.MovePosition)),
                postfix: new HarmonyMethod(typeof(TrapExecutor), nameof(TrapExecutor.MovePosition_SlipperyEffect_Postfix))
            );

            InitializeTemporaryBaby(logger, helper, harmony, archipelago);
            InitializeInvisibleCows(logger, helper, harmony, archipelago);
        }

        private void InitializeTemporaryBaby(ILogger logger, IModHelper helper, Harmony harmony, StardewArchipelagoClient archipelago)
        {
            TemporaryBabyInjections.Initialize(logger, helper, archipelago);
            harmony.Patch(
                original: AccessTools.Method(typeof(Child), nameof(Child.dayUpdate)),
                prefix: new HarmonyMethod(typeof(TemporaryBabyInjections), nameof(TemporaryBabyInjections.DayUpdate_TemporaryBaby_Prefix))
            );
            harmony.Patch(
                original: AccessTools.Method(typeof(Child), nameof(Child.tenMinuteUpdate)),
                prefix: new HarmonyMethod(typeof(TemporaryBabyInjections), nameof(TemporaryBabyInjections.TenMinuteUpdate_TemporaryBaby_Prefix))
            );
            harmony.Patch(
                original: AccessTools.Method(typeof(GameLocation), nameof(GameLocation.performTenMinuteUpdate)),
                prefix: new HarmonyMethod(typeof(TemporaryBabyInjections), nameof(TemporaryBabyInjections.GameLocationPerformTenMinuteUpdate_MoveBabiesAnywhere_Prefix))
            );
        }

        private void InitializeInvisibleCows(ILogger logger, IModHelper helper, Harmony harmony, StardewArchipelagoClient archipelago)
        {
            CowInjections.Initialize(logger, helper, archipelago);

            harmony.Patch(
                original: AccessTools.Method(typeof(FarmAnimal), nameof(FarmAnimal.draw), new[] { typeof(SpriteBatch) }),
                prefix: new HarmonyMethod(typeof(CowInjections), nameof(CowInjections.Draw_InvisibleCow_Prefix))
            );

            harmony.Patch(
                original: AccessTools.Method(typeof(FarmAnimal), nameof(FarmAnimal.dayUpdate)),
                prefix: new HarmonyMethod(typeof(CowInjections), nameof(CowInjections.DayUpdate_InvisibleCow_Prefix))
            );

            harmony.Patch(
                original: AccessTools.Method(typeof(FarmAnimal), nameof(FarmAnimal.farmerPushing)),
                prefix: new HarmonyMethod(typeof(CowInjections), nameof(CowInjections.FarmerPushing_TakeLongerToReact_Prefix))
            );

            harmony.Patch(
                original: AccessTools.Method(typeof(FarmAnimal), nameof(FarmAnimal.setRandomPosition)),
                prefix: new HarmonyMethod(typeof(CowInjections), nameof(CowInjections.SetRandomPosition_DontLookForProduceArea_Prefix))
            );

            harmony.Patch(
                original: AccessTools.Method(typeof(FarmAnimal), nameof(FarmAnimal.pet)),
                prefix: new HarmonyMethod(typeof(CowInjections), nameof(CowInjections.Pet_DontShowMenu_Prefix))
            );
        }

        public bool IsTrap(string unlockName)
        {
            return _traps.ContainsKey(unlockName);
        }

        public LetterAttachment GenerateTrapLetter(ReceivedItem unlock)
        {
            return new LetterTrapAttachment(unlock, unlock.ItemName);
        }

        public string ExecuteRandomTrapImmediately(int seed)
        {
            var random = Utility.CreateRandom(Game1.uniqueIDForThisGame, seed);
            var trapNames = _traps.Keys.Where(x => x.EndsWith(" Trap") && !x.Contains("_")).Distinct().OrderBy(x => x).ToArray();
            var randomIndex = random.Next(0, trapNames.Length);
            var randomTrap = trapNames[randomIndex];
            ExecuteTrapImmediately(randomTrap);
            return randomTrap;
        }

        public bool TryExecuteTrapImmediately(string trapName)
        {
            ExecuteTrapImmediately(trapName);
            return true;
        }

        public void ExecuteTrapImmediately(string trapName)
        {
            if (!_traps.ContainsKey(trapName))
            {
                _logger.LogError($"Trap {trapName} Not found");
                return;
            }

            _queuedTraps.Enqueue(new QueuedItemTrap(trapName, TrapExecutor, _traps[trapName]));
        }

        public void DequeueTrap()
        {
            if (_queuedTraps.IsEmpty)
            {
                return;
            }

            if (!TrapExecutor.CanGetTrappedRightNow())
            {
                return;
            }

            if (!_queuedTraps.TryDequeue(out var trap))
            {
                return;
            }
            
            lock (_trapLock)
            {
                _logger.LogDebug($"Executing Trap {trap.Name}");
                trap.ExecuteNow();
            }
        }

        private void RegisterTraps()
        {
            _traps.Add(BURNT, (executor) => executor.AddBurntDebuff());
            _traps.Add(DARKNESS, (executor) => executor.AddDarknessDebuff());
            _traps.Add(FROZEN, (executor) => executor.AddFrozenDebuff());
            _traps.Add(JINXED, (executor) => executor.AddJinxedDebuff());
            _traps.Add(NAUSEATED, (executor) => executor.AddNauseatedDebuff());
            _traps.Add(SLIMED, (executor) => executor.AddSlimedDebuff());
            _traps.Add(WEAKNESS, (executor) => executor.AddWeaknessDebuff());
            _traps.Add(TAXES, (executor) => executor.ChargeTaxes());
            _traps.Add(RANDOM_TELEPORT, (executor) => executor.TeleportRandomly());
            _traps.Add(CROWS, (executor) => executor.SendCrows());
            _traps.Add(MONSTERS, (executor) => executor.SpawnMonsters());
            // _traps.Add(ENTRANCE_RESHUFFLE, );
            _traps.Add(DEBRIS, (executor) => executor.CreateDebris());
            _traps.Add(SHUFFLE, (executor) => executor.ShuffleInventory());
            // _traps.Add(WINTER, );
            _traps.Add(PARIAH, (executor) => executor.BecomePariah());
            _traps.Add(DROUGHT, (executor) => executor.PerformDroughtTrap());
            _traps.Add(TIME_FLIES, (executor) => executor.SkipTimeForward());
            _traps.Add(BABIES, (executor) => executor.SpawnTemporaryBabies());
            _traps.Add(MEOW, (executor) => executor.PlayMeows());
            _traps.Add(BARK, (executor) => executor.PlayBarks());
            // _traps.Add(DEPRESSION, (executor) => executor.ForceNextMultisleep());
            _traps.Add(UNGROWTH, (executor) => executor.UngrowThings());
            _traps.Add(INFLATION, (executor) => executor.ActivateInflation());
            _traps.Add(BOMB, (executor) => executor.Explode());
            _traps.Add(NUDGE, (executor) => executor.NudgePlayerItems());

            _traps.Add(BUTTERFINGERS, (executor) => executor.Butterfingers());
            _traps.Add(SALE, (executor) => executor.SellItems());
            // _traps.Add(EXOTIC, (executor) => executor.Exotic());
            _traps.Add(ENCUMBERED, (executor) => executor.EncumberPlayer());
            _traps.Add(SPOILED, (executor) => executor.SpoilItems());
            _traps.Add(SUPER_MONSTER, (executor) => executor.SpawnSuperMonsters());
            _traps.Add(WE_MOO_UNSEEN, (executor) => executor.SpawnInvisibleCows());
            //_traps.Add(CONSTRUCTION, (executor) => executor.Construction());
            //_traps.Add(ERROR, (executor) => executor.Error());
            //_traps.Add(CUTSCENE, (executor) => executor.PlayCutscene());
            _traps.Add(LORAX, (executor) => executor.GrowTrees());
            _traps.Add(CLIMATE_CHANGE, (executor) => executor.ChangeWeather());
            _traps.Add(NOISE, (executor) => executor.PlayNoises());
            _traps.Add(FISHING, (executor) => executor.CatchFish());
            _traps.Add(MENU, (executor) => executor.OpenMenus());
            _traps.Add(EMOTE, (executor) => executor.PerformEmotes());
            _traps.Add(MAKEOVER, (executor) => executor.PerformMakeover());
            _traps.Add(BACK_TO_SCHOOL, (executor) => executor.BackToSchool());
            _traps.Add(TIRED, (executor) => executor.Tired());
            _traps.Add(INJURY, (executor) => executor.Injury());
            _traps.Add(REVERSE, (executor) => executor.ReverseControls());

            _traps.Add(ZELDA, (executor) => executor.QueueZeldaAnimations());
            _traps.Add(SHORTS, (executor) => executor.SpawnPurpleShorts());
            _traps.Add(ZOOM, (executor) => executor.MessUpZoom());
            _traps.Add(SLIPPERY, (executor) => executor.MakeSlippery());

            var trapsTrapKeys = _traps.Keys.ToArray();
            _traps.Add(TRAPS, (_) => ExecuteTrapsTrap(trapsTrapKeys));

            RegisterTrapsWithTrapSuffix();
            RegisterTrapsWithDifferentSpace();
            RegisterTrapsWithDifferentCasing();
        }

        private void RegisterTrapsWithDifferentSpace()
        {
            foreach (var trapName in _traps.Keys.ToArray())
            {
                var differentSpacedTrapName = trapName.Replace(" ", "_");
                if (differentSpacedTrapName != trapName)
                {
                    _traps.Add(differentSpacedTrapName, _traps[trapName]);
                }
                differentSpacedTrapName = trapName.Replace(" ", "");
                if (differentSpacedTrapName != trapName)
                {
                    _traps.Add(differentSpacedTrapName, _traps[trapName]);
                }
            }
        }

        private void RegisterTrapsWithTrapSuffix()
        {
            foreach (var trapName in _traps.Keys.ToArray())
            {
                var trapWithSuffix = $"{trapName} Trap";
                _traps.Add(trapWithSuffix, _traps[trapName]);
            }
        }

        private void RegisterTrapsWithDifferentCasing()
        {
            foreach (var trapName in _traps.Keys.ToArray())
            {
                var trapLower = trapName.ToLower();
                var trapUpper = trapName.ToUpper();
                if (!_traps.ContainsKey(trapLower))
                {
                    _traps.Add(trapLower, _traps[trapName]);
                }
                if (!_traps.ContainsKey(trapUpper))
                {
                    _traps.Add(trapUpper, _traps[trapName]);
                }
            }
        }

        private void ExecuteTrapsTrap(string[] trapKeys)
        {
            var difficultyBalancer = TrapExecutor._difficultyBalancer;
            var numberOfTraps = difficultyBalancer.NumberOfTraps[_archipelago.SlotData.TrapItemsDifficulty];
            var random = new Random((int)Game1.stats.DaysPlayed);
            for (var i = 0; i < numberOfTraps; i++)
            {
                var randomKey = trapKeys[random.Next(trapKeys.Length)];
                _queuedTraps.Enqueue(new QueuedItemTrap(randomKey, EasierTrapExecutor, _traps[randomKey]));
            }
        }
    }
}
