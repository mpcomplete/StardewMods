using System;
using System.Linq;
using Microsoft.Xna.Framework;
using PyTK.CustomElementHandler;
using PyTK.Extensions;
using PyTK.Types;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buffs;
using StardewValley.Menus;

namespace IntravenousCoffee {
  public class IntravenousCoffeeMod : Mod {
    const int kCoffeeDurationMillis = (1 * 60 + 23) * 1000;  // 1:23 min
    const int kWithdrawalDurationMillis = 2 * 60 * 60 * 1000; // 2 hours
    const string kCoffeeBuffId = "mpcomplete.IntravenousCoffee.CoffeeDrip";
    const string kWithdrawalBuffId = "mpcomplete.IntravenousCoffee.CoffeeWithdrawal";

    //internal static EventHandler<MenuChangedEventArgs> addtoshop;

    internal static IModHelper _helper;
    internal static IMonitor _monitor;

    private enum AddictionState {
      Clean,
      Addicted,
      Withdrawal
    };
    AddictionState addiction = AddictionState.Clean;

    public override void Entry(IModHelper helper) {
      _helper = helper;
      _monitor = Monitor;

      Helper.Events.Input.ButtonPressed += this.InputEvents_ButtonPressed;
      Helper.Events.GameLoop.GameLaunched += OnGameLaunched;
      Helper.Events.GameLoop.OneSecondUpdateTicked += this.GameEvents_UpdateTick;
      Helper.Events.GameLoop.DayStarted += delegate { addiction = AddictionState.Clean; };
    }

    private void OnGameLaunched(object sender, GameLaunchedEventArgs e) {
      IntravenousCoffeeTool tool = new IntravenousCoffeeTool();
      CustomObjectData.newObject("mpcomplete.IntravenousCoffee.Tool", IntravenousCoffeeTool.textureFull, Color.White, tool.Name, tool.description, 0, customType: typeof(IntravenousCoffeeTool));

      // Add it to the Hospital shop.
      new InventoryItem(tool, 10000, 1).addToShop(
          (ShopMenu shop) => shop.getForSale().Exists(
              (ISalable item) => item.Name == "Energy Tonic" || item.Name == "Muscle Remedy"
          )
      );
    }

    private void InputEvents_ButtonPressed(object sender, ButtonPressedEventArgs e) {
      if (!Context.IsWorldReady)
        return;

      try {
        // HACK: This prevents the IV bag from being used as a tool. There must be a better way
        // to do this.
        if (e.Button.IsUseToolButton()
            && Game1.player.CurrentTool as IntravenousCoffeeTool != null
            && Game1.activeClickableMenu == null) {
          Helper.Input.Suppress(e.Button);
        }
      } catch (Exception ex) {
        _monitor.Log($"Error handling input '{e.Button}': {ex}", LogLevel.Error);
      }
    }

    private void GameEvents_UpdateTick(object sender, EventArgs e) {
      if (!Context.IsWorldReady)
        return;

      removeDrinkBuff(true);

      // Wait till the buff runs out.
      if (Game1.player.hasBuff(kCoffeeBuffId) || Game1.player.hasBuff(kWithdrawalBuffId))
        return;

      // Find an IV bag with coffee remaining.
      IntravenousCoffeeTool ivTool = Game1.player.Items.Where(
          (i) => (i is IntravenousCoffeeTool iv && iv.hasCoffee())).FirstOrDefault()
          as IntravenousCoffeeTool;

      if (ivTool != null) {
        // Consume some coffee.
        ivTool.consumeCoffee();
        addCoffeeBuff();
        this.addiction = AddictionState.Addicted;  // caffeine's a hell of a drug
        removeDrinkBuff(false);
      } else if (this.addiction == AddictionState.Addicted) {
        // Ran out of coffee. Go into withdrawal.
        addWithdrawalBuff();
        this.addiction = AddictionState.Withdrawal;
      } else if (this.addiction == AddictionState.Withdrawal) {
        // Withdrawal buff wore off (also happens when player sleeps). We made it.
        this.addiction = AddictionState.Clean;
      }
    }

    private void addCoffeeBuff() {
      if (Game1.player.hasBuff(kCoffeeBuffId))
        return;

      Buff buff = new Buff(
        kCoffeeBuffId,
        "IntravenousCoffee",
        "Coffee Drip",
        kCoffeeDurationMillis,
        Game1.buffsIcons,
        9,
        new BuffEffects { Speed = { 1 } },
        false
      );
      buff.description = "+1 Speed";
      Game1.player.buffs.Apply(buff);
    }

    private void addWithdrawalBuff() {
      if (Game1.player.hasBuff(kWithdrawalBuffId))
        return;

      Buff buff = new Buff(
        kWithdrawalBuffId,
        "IntravenousCoffee",
        "Coffee Withdrawal",
        kWithdrawalDurationMillis,
        Game1.buffsIcons,
        9,
        new BuffEffects { Speed = { -1 } },
        true
      );
      buff.description = "-1 Speed";
      Game1.player.buffs.Apply(buff);
    }

    private void removeDrinkBuff(bool warn) {
      if (Game1.player.buffs.AppliedBuffs.TryGetValue("Coffee", out var drinkBuff)) {
        if (this.addiction != AddictionState.Clean && drinkBuff != null) {
          drinkBuff.millisecondsDuration = 1;
          if (warn)
            Game1.showRedMessage("Ingested coffee fails to satisfy your coffee addiction.");
        }
      }
    }
  }
}
