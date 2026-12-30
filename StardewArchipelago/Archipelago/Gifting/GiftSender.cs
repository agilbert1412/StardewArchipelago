using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Archipelago.Gifting.Net.Versioning.Gifts;
using Archipelago.Gifting.Net.Versioning.Gifts.Current;
using Microsoft.Xna.Framework;
using StardewArchipelago.Constants.Modded;
using StardewArchipelago.Stardew;
using StardewValley;
using Object = StardewValley.Object;
using KaitoKid.Utilities.Interfaces;
using StardewArchipelago.Bundles;
using StardewArchipelago.Locations.CodeInjections.Vanilla.Bundles;

namespace StardewArchipelago.Archipelago.Gifting
{
    public class GiftSender
    {
        private readonly ILogger _logger;
        private readonly StardewArchipelagoClient _archipelago;
        internal GiftGenerator GiftGenerator { get; }

        public GiftSender(ILogger logger, StardewArchipelagoClient archipelago, StardewItemManager itemManager)
        {
            _logger = logger;
            _archipelago = archipelago;
            GiftGenerator = new GiftGenerator(_logger, itemManager);
        }

        public void SendGift(string slotName, bool isTrap)
        {
            try
            {
                if (TrySendGiftToBundle(slotName))
                {
                    return;
                }

                if (!_archipelago.PlayerExists(slotName))
                {
                    Game1.chatBox?.addMessage($"Could not find player named {slotName}", Color.Gold);
                    return;
                }

                var giftObject = Game1.player.ActiveObject;
                if (!GiftGenerator.TryCreateGiftItem(giftObject, isTrap, out var giftItem, out var giftTraits, out var errorMessage))
                {
                    Game1.chatBox?.addMessage(errorMessage, Color.Gold);
                    return;
                }

                var canGift = _archipelago.GiftingService.CanGiftToPlayer(slotName, giftTraits.Select(x => x.Trait));
                var giftOrTrap = isTrap ? "trap" : "gift";
                if (!canGift.CanGift)
                {
                    Game1.chatBox?.addMessage(canGift.Message, Color.Gold);
                    return;
                }

                var tax = GetTaxForItem(giftObject, out var itemValue, out var taxRate);
                if (Game1.player.Money < tax)
                {
                    GiveCantAffordTaxFeedbackToPlayer(itemValue, tax, taxRate);
                    return;
                }


                var result = _archipelago.GiftingService.SendGift(giftItem, giftTraits, slotName);
                _logger.LogInfo($"Sending {giftOrTrap} of {giftItem.Amount} {giftItem.Name} to {slotName} with {giftTraits.Length} traits. [ID: {result.GiftId}]");
                if (!result.Success)
                {
                    _logger.LogError($"Gift Failed to send properly");
                    Game1.chatBox?.addMessage($"Unknown Error occurred while sending {giftOrTrap}.", Color.Red);
                    return;
                }

                Game1.player.ActiveObject = null;
                Game1.player.Money -= tax;
                GiveJojaPrimeInformationToPlayer(slotName, giftOrTrap, giftItem);
                GiveTaxFeedbackToPlayer(slotName, tax);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Unknown error occurred while attempting to process gift command.{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}StackTrace: {ex.StackTrace}");
                Game1.chatBox?.addMessage($"Could not complete gifting operation. Check SMAPI for error details.", Color.Red);
                return;
            }
        }

        private bool TrySendGiftToBundle(string slotName)
        {
            if (!slotName.Equals("Bundle", StringComparison.InvariantCultureIgnoreCase) &&
                !slotName.Equals("Cooperation Bundle", StringComparison.InvariantCultureIgnoreCase))
            {
                return false;
            }

            slotName = MemeBundleNames.COOPERATION + " Bundle";

            var giftObject = Game1.player.ActiveObject;
            if (giftObject == null)
            {
                return false;
            }

            if (!ArchipelagoJunimoNoteMenu.IsBundleRemaining(MemeBundleNames.COOPERATION))
            {
                return false;
            }

            var tax = GetTaxForItem(giftObject, out var itemValue, out var taxRate);
            tax *= 2;
            taxRate *= 2;
            if (Game1.player.Money < tax)
            {
                GiveCantAffordTaxFeedbackToPlayer(itemValue, tax, taxRate);
                return true;
            }

            var donatedAmount = ArchipelagoJunimoNoteMenu.TryDonateToBundle(MemeBundleNames.COOPERATION, giftObject.Name, giftObject.Stack);
            if (donatedAmount <= 0)
            {
                return false;
            }

            Game1.player.Money -= tax;
            GiveJojaPrimeInformationToPlayer(slotName, "gift", giftObject.Name, donatedAmount);
            GiveTaxFeedbackToPlayer(slotName, tax);
            Game1.player.ActiveObject.Stack -= donatedAmount;
            if (Game1.player.ActiveObject.Stack <= 0)
            {
                Game1.player.ActiveObject = null;
            }
            return true;
        }

        public async Task SendSilentGift(string slotName, Object silentGiftItem)
        {
            try
            {
                if (!_archipelago.PlayerExists(slotName))
                {
                    return;
                }

                if (!GiftGenerator.TryCreateGiftItem(silentGiftItem, false, out var giftItem, out var giftTraits, out var errorMessage))
                {
                    return;
                }

                var canGift = await _archipelago.GiftingService.CanGiftToPlayerAsync(slotName, giftTraits.Select(x => x.Trait));
                if (!canGift.CanGift)
                {
                    return;
                }

                var result = await _archipelago.GiftingService.SendGiftAsync(giftItem, giftTraits, slotName);
                if (!result.Success)
                {
                    _logger.LogWarning($"Silent gift failed to send properly.");
                    return;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Unknown error occurred while attempting to process silent gift.{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}StackTrace: {ex.StackTrace}");
                return;
            }
        }

        private int GetTaxForItem(Object giftObject)
        {
            return GetTaxForItem(giftObject, out _, out _);
        }

        private int GetTaxForItem(Object giftObject, out int itemValue, out double taxRate)
        {
            itemValue = giftObject.Price * giftObject.Stack;
            taxRate = GetTaxRate();
            var tax = (int)Math.Round(taxRate * itemValue);
            return tax;
        }

        public List<Object> SendShuffleGifts(Dictionary<string, List<Object>> targets)
        {
            var objectsFailedToSend = new List<Object>();
            var totalTax = 0;
            foreach (var (player, gifts) in targets)
            {
                _logger.LogDebug($"Attempting to send {gifts.Count} gifts to {player}");
                foreach (var giftObject in gifts)
                {
                    if (TrySendShuffleGift(giftObject, player, out var tax))
                    {
                        totalTax += tax;
                    }
                    else
                    {
                        objectsFailedToSend.Add(giftObject);
                    }
                }
                _logger.LogDebug($"Finished sending {gifts.Count} gifts to {player}");
            }

            Game1.player.Money = Math.Max(0, Game1.player.Money - totalTax);
            GiveTaxFeedbackToPlayer(null, totalTax);

            return objectsFailedToSend;
        }

        private bool TrySendShuffleGift(Object giftObject, string player, out int tax)
        {
            tax = 0;
            try
            {
                if (!GiftGenerator.TryCreateGiftItem(giftObject, false, out var giftItem, out var giftTraits, out _))
                {
                    _logger.LogDebug($"Could not create a proper gift out of {giftObject.Name}");
                    return false;
                }

                giftTraits = giftTraits.Append(new GiftTrait("Shuffle", 1, 1)).ToArray();

                if (!_archipelago.MakeSureConnected())
                {
                    _logger.LogDebug($"Currently Disconnected from Archipelago");
                    return false;
                }

                var result = _archipelago.GiftingService.SendGift(giftItem, giftTraits, player);
                if (!result.Success)
                {
                    _logger.LogDebug($"Gift failed to send but did not crash");
                    return false;
                }

                _logger.LogDebug($"Gift sent successfully!");
                tax = GetTaxForItem(giftObject);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Unknown error occurred while attempting to gift.{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}StackTrace: {ex.StackTrace}");
                return false;
            }
        }

        public bool CanGiftObject(Object giftObject)
        {
            return GiftGenerator.TryCreateGiftItem(giftObject, false, out _, out _, out _);
        }

        public List<string> GetAllPlayersThatCanReceiveShuffledItems()
        {
            var validTargets = new List<string>();
            if (!_archipelago.MakeSureConnected(0))
            {
                return validTargets;
            }

            var currentPlayer = _archipelago.GetCurrentPlayer();
            if (currentPlayer == null)
            {
                return validTargets;
            }

            foreach (var player in _archipelago.GetAllPlayers())
            {
                if (player.Slot == currentPlayer.Slot || player.Game != currentPlayer.Game)
                {
                    continue;
                }

                validTargets.Add(player.Name);
            }

            return validTargets;
        }

        private double GetTaxRate()
        {
            if (_archipelago.SlotData.Mods.HasMod(ModNames.AYEISHA) && IsAyeishaHere(out var ayeisha))
            {
                return 0.25 - (Game1.player.getFriendshipHeartLevelForNPC(ayeisha.Name) * 0.025);
            }

            return 0.25;
        }

        private bool IsAyeishaHere(out NPC ayeisha)
        {
            // I'd like this interaction to work even if Ayeisha is installed as unsupported
            //if (!_archipelago.SlotData.Mods.HasMod(ModNames.AYEISHA))
            //{
            //    ayeisha = null;
            //    return false;
            //}

            foreach (var character in Game1.currentLocation.characters)
            {
                if (character.Name.Contains("Ayeisha", StringComparison.InvariantCultureIgnoreCase))
                {
                    ayeisha = character;
                    return true;
                }
            }

            ayeisha = null;
            return false;
        }

        private void GiveJojaPrimeInformationToPlayer(string recipient, string giftOrTrap, GiftItem giftItem)
        {
            GiveJojaPrimeInformationToPlayer(recipient, giftOrTrap, giftItem.Name, giftItem.Amount);
        }

        private void GiveJojaPrimeInformationToPlayer(string recipient, string giftOrTrap, string giftName, int giftAmount)
        {
            if (IsAyeishaHere(out _))
            {
                return;
            }

            Game1.chatBox?.addMessage($"{recipient} will receive your {giftOrTrap} of {giftAmount} {giftName} within 1 business day", Color.Gold);
        }

        private void GiveTaxFeedbackToPlayer(string recipient, int tax)
        {
            if (IsAyeishaHere(out var ayeisha))
            {
                var tomorrowSentence = recipient == null ? $"It will get there tomorrow!" : $"It will reach {recipient} tomorrow!";
                var dialogue = new Dialogue(ayeisha, null, $"Sure, I'll deliver that package! {tomorrowSentence} That will cost you {tax}g.");
                ayeisha.setNewDialogue(dialogue);
                Game1.drawDialogue(ayeisha);
                return;
            }

            Game1.chatBox?.addMessage($"You have been charged a tax of {tax}g", Color.Gold);
            Game1.chatBox?.addMessage($"Thank you for using Joja Prime", Color.Gold);
        }

        private void GiveCantAffordTaxFeedbackToPlayer(int itemValue, int tax, double taxRate)
        {
            if (IsAyeishaHere(out var ayeisha))
            {
                ayeisha.setNewDialogue($"Sorry {Game1.player.Name}, but it costs {tax}g to deliver this...");
                Game1.drawDialogue(ayeisha);
                return;
            }

            Game1.chatBox?.addMessage($"You cannot afford tax for this item", Color.Gold);
            Game1.chatBox?.addMessage($"The tax is {taxRate * 100}% of the item's value of {itemValue}g, so you must pay {tax}g to send it",
                Color.Gold);
        }
    }
}
