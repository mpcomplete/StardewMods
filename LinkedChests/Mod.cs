using System;
using System.Linq;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Objects;
using Pathoschild.Stardew.Common;
using Microsoft.Xna.Framework;

using SObject = StardewValley.Object;
using System.Collections.Generic;

namespace LinkedChests {
  public class LinkedChests : Mod {
    internal static IModHelper _helper;
    internal static IMonitor _monitor;

    public override void Entry(IModHelper helper) {
      _helper = helper;
      _monitor = Monitor;
      //Helper.Events.GameLoop.OneSecondUpdateTicked += this.OnUpdateTick;
      Helper.Events.GameLoop.TimeChanged += this.OnTimeChanged;
      //Helper.Events.World.ObjectListChanged += this.OnObjectListChanged;
      Helper.Events.World.ChestInventoryChanged += this.OnChestInventoryChanged;
      //Helper.Events.GameLoop.DayStarted += delegate { addiction = AddictionState.Clean; };
    }

    //private void OnUpdateTick(object sender, EventArgs e) {
    //  if (!Context.IsWorldReady)
    //    return;
    //}

    enum LinkingState {
      None,
      LinkItemAdded,
      Linked
    }
    LinkingState linkingState = LinkingState.None;
    Chest pendingLink = null;

    private void OnTimeChanged(object sender, TimeChangedEventArgs e) {
      pendingLink = null;
    }

    //private void OnObjectListChanged(object sender, ObjectListChangedEventArgs e) {
    //  foreach (var chest in GetChests()) {
    //  }
    //}

    private void OnChestInventoryChanged(object sender, ChestInventoryChangedEventArgs e) {
      _monitor.Log($"Chest inventory changed: {e.Chest.TileLocation} tint={e.Chest.playerChoiceColor.Value}");
      foreach (var chest in GetChests()) {
      }
      var items = e.Chest.GetItemsForPlayer(Game1.player.UniqueMultiplayerID);
      foreach (Item item in items) {
      }
      // put battery in, remove: LinkChests
      // else if chest in linkedChests, sync contents
    }

    private IEnumerable<Chest> GetChests() {
      var locations = CommonHelper.GetLocations();
      foreach (var location in locations) {
        foreach (var pair in location.Objects.Pairs) {
          Vector2 tile = pair.Key;
          SObject obj = pair.Value;
          if (obj is Chest chest && chest.playerChest.Value) {
            LinkedChests._monitor.Log($"Found a chest at {location.Name}:{tile} with tint {chest.playerChoiceColor.Value}");
            yield return chest;
          }
        }
      }
    }
  }
}
