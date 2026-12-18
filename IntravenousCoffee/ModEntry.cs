using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buffs;
using StardewValley.GameData.Shops;
using StardewValley.GameData.Tools;
using SObject = StardewValley.Object;

namespace IntravenousCoffee;

public class ModEntry : Mod {
  public const string kToolId = "mpcomplete.IntravenousCoffee.Tool";

  internal const string kCoffeeBuffId = "mpcomplete.IntravenousCoffee.CoffeeDrip";
  internal const string kWithdrawalBuffId = "mpcomplete.IntravenousCoffee.CoffeeWithdrawal";
  internal const string kTextureAsset = "Mods/mpcomplete.IntravenousCoffee/Tool";
  internal const string kAttachmentSlotAsset = "Mods/mp.CoffeeFlask/AttachmentSlot";

  internal static ModEntry Instance;
  internal ModConfig Config;

  private enum AddictionState {
    Clean,
    Addicted,
    Withdrawal
  };
  AddictionState addiction = AddictionState.Clean;

  public override void Entry(IModHelper helper) {
    Instance = this;
    this.Config = helper.ReadConfig<ModConfig>();

    ToolPatches.Apply(this.ModManifest.UniqueID);

    helper.Events.Content.AssetRequested += this.OnAssetRequested;
    helper.Events.Content.LocaleChanged += this.OnLocaleChanged;
    //helper.Events.GameLoop.TimeChanged += this.OnTimeChanged;
    helper.Events.GameLoop.OneSecondUpdateTicked += this.OnUpdateTick;
    helper.Events.GameLoop.DayStarted += delegate { addiction = AddictionState.Clean; };
  }

  internal bool IsAccepted(SObject item) {
    return item != null && this.Config.AcceptedItemIds.Contains(item.QualifiedItemId);
  }

  private void OnLocaleChanged(object sender, LocaleChangedEventArgs e) {
    // Data/Tools contains translated text, which SMAPI doesn't refresh on locale change by itself.
    this.Helper.GameContent.InvalidateCache("Data/Tools");
  }

  private void OnAssetRequested(object sender, AssetRequestedEventArgs e) {
    if (e.NameWithoutLocale.IsEquivalentTo(kTextureAsset)) {
      e.LoadFromModFile<Texture2D>("assets/ivbag.png", AssetLoadPriority.Medium);
    } else if (e.NameWithoutLocale.IsEquivalentTo(kAttachmentSlotAsset)) {
      e.LoadFromModFile<Texture2D>("assets/attachment.png", AssetLoadPriority.Medium);
    } else if (e.NameWithoutLocale.IsEquivalentTo("Data/Tools")) {
      e.Edit(asset => {
        var data = asset.AsDictionary<string, ToolData>().Data;
        data[kToolId] = new ToolData {
          ClassName = "GenericTool",
          Name = kToolId,
          DisplayName = this.Helper.Translation.Get("tool.name"),
          Description = this.Helper.Translation.Get("tool.description"),
          Texture = kTextureAsset,
          SpriteIndex = 0,
          MenuSpriteIndex = -1,
          UpgradeLevel = 0,
          //ApplyUpgradeLevelToDisplayName = false,
          AttachmentSlots = 1
        };
      });
    } else if (e.NameWithoutLocale.IsEquivalentTo("Data/Shops") && this.Config.SellInShop) {
      e.Edit(asset => {
        var data = asset.AsDictionary<string, ShopData>().Data;
        if (data.TryGetValue("Carpenter", out ShopData shop)) {
          shop.Items.Add(new ShopItemData {
            Id = kToolId,
            ItemId = "(T)" + kToolId,
            Price = this.Config.ShopPrice,
            Condition = $"!PLAYER_HAS_ITEM Current (T){kToolId}"
          });
        }
      });
    }
  }

  private void OnUpdateTick(object sender, OneSecondUpdateTickedEventArgs e) {
    if (!Context.IsWorldReady || Game1.eventUp)
      return;

    RemoveDrinkBuff(true);

    // Wait till the buff runs out.
    if (Game1.player.hasBuff(kCoffeeBuffId) || Game1.player.hasBuff(kWithdrawalBuffId))
      return;

    Tool ivbag = Game1.player.Items.OfType<Tool>().FirstOrDefault(t => t.ItemId == kToolId);

    if (ivbag != null && ivbag.attachments[0]?.Stack > 0) {
      // Consume some coffee.
      if (--ivbag.attachments[0].Stack == 0)
        ivbag.attachments[0] = null;
      this.ApplyBuff(ivbag, boost: true);
      this.addiction = AddictionState.Addicted;  // caffeine's a hell of a drug
      RemoveDrinkBuff(false);
    } else if (this.addiction == AddictionState.Addicted) {
      // Ran out of coffee. Go into withdrawal.
      this.ApplyBuff(ivbag, boost: false);
      this.addiction = AddictionState.Withdrawal;
    } else if (this.addiction == AddictionState.Withdrawal) {
      // Withdrawal buff wore off (also happens when player sleeps). We made it.
      this.addiction = AddictionState.Clean;
    }
  }

  private void ApplyBuff(Tool ivbag, bool boost) {
    var effects = new BuffEffects();
    effects.Speed.Value = boost ? this.Config.BoostSpeed : this.Config.PenaltySpeed;

    string key = boost ? "boost" : "penalty";

    // Remove the opposite buff so they never overlap; same-ID reapplication just refreshes the duration.
    Game1.player.buffs.Remove(boost ? kWithdrawalBuffId : kCoffeeBuffId);

    Game1.player.applyBuff(new Buff(
        id: boost ? kCoffeeBuffId : kWithdrawalBuffId,
        source: ivbag.DisplayName,
        displaySource: ivbag.DisplayName,
        duration: (boost ? this.Config.CoffeeDurationSeconds : this.Config.WithdrawalDurationSeconds) * 1000,
        iconTexture: Game1.buffsIcons,
        iconSheetIndex: 9,
        effects: effects,
        isDebuff: !boost,
        displayName: this.Helper.Translation.Get($"buff.{key}.name"),
        description: this.Helper.Translation.Get($"buff.{key}.description")));
  }

  // Picks the ivbag's sprite from how much coffee it holds. Frames in assets/ivbag.png:
  // 0 = empty, 1 = low (under the threshold), 2 = full.
  internal void SyncSprite(Tool ivbag) {
    if (ivbag is null || ivbag.ItemId != kToolId)
      return;

    SObject coffee = ivbag.attachments.Count > 0 ? ivbag.attachments[0] : null;
    int count = coffee?.Stack ?? 0;
    int frame = count <= 0 ? 0 : count < this.Config.FullThreshhold ? 1 : 2;

    if (ivbag.IndexOfMenuItemView != frame)
      ivbag.IndexOfMenuItemView = frame;
    if (ivbag.ParentSheetIndex != frame)
      ivbag.ParentSheetIndex = frame;
  }

  internal int GetSpriteFrame(Tool ivbag) {
    if (ivbag is null || ivbag.ItemId != kToolId)
      return 0;

    SObject coffee = ivbag.attachments.Count > 0 ? ivbag.attachments[0] : null;
    int count = coffee?.Stack ?? 0;
    int frame = count <= 0 ? 0 : count < this.Config.FullThreshhold ? 1 : 2;
    return frame;
  }

  private void RemoveDrinkBuff(bool warn) {
    if (this.addiction != AddictionState.Clean && Game1.player.buffs.AppliedBuffs.TryGetValue("drink_speed", out var drinkBuff) && drinkBuff != null) {
      drinkBuff.millisecondsDuration = 1;
      if (warn)
        Game1.showRedMessage("Ingested coffee fails to satisfy your coffee addiction.");
    }
  }
}
