using System;
using System.Linq;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using Pathoschild.Stardew.Common;
using Microsoft.Xna.Framework;

namespace LinkedChests {
  public class LinkedChests : Mod {
    internal static IModHelper _helper;
    internal static IMonitor _monitor;

    public override void Entry(IModHelper helper) {
      _helper = helper;
      _monitor = Monitor;

      //Helper.Events.GameLoop.GameLaunched += OnGameLaunched;
      //Helper.Events.GameLoop.OneSecondUpdateTicked += this.GameEvents_UpdateTick;
      //Helper.Events.GameLoop.DayStarted += delegate { addiction = AddictionState.Clean; };
    }

    private void OnGameLaunched(object sender, GameLaunchedEventArgs e) {
    }

    private void GameEvents_UpdateTick(object sender, EventArgs e) {
      if (!Context.IsWorldReady)
        return;

    }
  }
}
