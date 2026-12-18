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

  private const string kCoffeeBuffId = "mpcomplete.IntravenousCoffee.CoffeeDrip";
  private const string kWithdrawalBuffId = "mpcomplete.IntravenousCoffee.CoffeeWithdrawal";
  private const string kTextureAsset = "Mods/mpcomplete.IntravenousCoffee/Tool";

  internal static ModEntry Instance;
  internal ModConfig Config;

  private int tickCounter;

  public override void Entry(IModHelper helper) {
    Instance = this;
    this.Config = helper.ReadConfig<ModConfig>();

    ToolPatches.Apply(this.ModManifest.UniqueID);

    helper.Events.Content.AssetRequested += this.OnAssetRequested;
    helper.Events.Content.LocaleChanged += this.OnLocaleChanged;
    helper.Events.GameLoop.TimeChanged += this.OnTimeChanged;
    helper.Events.GameLoop.SaveLoaded += (_, _) => this.tickCounter = 0;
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
      e.LoadFromModFile<Texture2D>("assets/flask.png", AssetLoadPriority.Medium);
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

  private void OnTimeChanged(object sender, TimeChangedEventArgs e) {
    if (!Context.IsWorldReady || Game1.eventUp)
      return;

    Tool flask = Game1.player.Items.OfType<Tool>().FirstOrDefault(t => t.ItemId == kToolId);
    if (flask is null) {
      this.tickCounter = 0;
      return;
    }

    if (++this.tickCounter < this.Config.ApplyEveryTenMinuteTicks)
      return;
    this.tickCounter = 0;

    SObject coffee = flask.attachments.Count > 0 ? flask.attachments[0] : null;
    bool loaded = coffee is { Stack: > 0 };

    if (loaded) {
      this.ApplyBuff(flask, boost: true);
      if (--coffee.Stack <= 0)
        flask.attachments[0] = null;
      this.SyncSprite(flask);
    } else if (this.Config.EnablePenalty) {
      this.ApplyBuff(flask, boost: false);
    }
  }

  private void ApplyBuff(Tool flask, bool boost) {
    var effects = new BuffEffects();
    effects.Speed.Value = boost ? this.Config.BoostSpeed : this.Config.PenaltySpeed;

    string key = boost ? "boost" : "penalty";

    // Remove the opposite buff so they never overlap; same-ID reapplication just refreshes the duration.
    Game1.player.buffs.Remove(boost ? kWithdrawalBuffId : kCoffeeBuffId);

    Game1.player.applyBuff(new Buff(
        id: boost ? kCoffeeBuffId : kWithdrawalBuffId,
        source: flask.DisplayName,
        displaySource: flask.DisplayName,
        duration: (boost ? this.Config.CoffeeDurationSeconds : this.Config.WithdrawalDurationSeconds) * 1000,
        iconTexture: Game1.buffsIcons,
        iconSheetIndex: 9,
        effects: effects,
        isDebuff: !boost,
        displayName: this.Helper.Translation.Get($"buff.{key}.name"),
        description: this.Helper.Translation.Get($"buff.{key}.description")));
  }

  // Picks the flask's sprite from how much coffee it holds. Frames in assets/flask.png:
  // 0 = empty, 1 = low (under the threshold), 2 = full.
  internal void SyncSprite(Tool flask) {
    if (flask is null || flask.ItemId != kToolId)
      return;

    SObject coffee = flask.attachments.Count > 0 ? flask.attachments[0] : null;
    int count = coffee?.Stack ?? 0;
    int frame = count <= 0 ? 0 : count < this.Config.FullThreshhold ? 1 : 2;

    if (flask.IndexOfMenuItemView != frame)
      flask.IndexOfMenuItemView = frame;
    if (flask.ParentSheetIndex != frame)
      flask.ParentSheetIndex = frame;
  }
}
