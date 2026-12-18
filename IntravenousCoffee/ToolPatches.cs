using System.Linq;
using HarmonyLib;
using StardewValley;
using SObject = StardewValley.Object;

namespace IntravenousCoffee;

/// GenericTool doesn't accept attachments on its own, so these patches let the ivbag take coffee
/// through the same inventory interactions as bait on a fishing rod. Only affects the ivbag.
internal static class ToolPatches {
  public static void Apply(string harmonyId) {
    var harmony = new Harmony(harmonyId);

    // Patch every overload of canThisBeAttached so it works whichever one the game calls.
    foreach (var method in AccessTools.GetDeclaredMethods(typeof(Tool)).Where(m => m.Name == nameof(Tool.canThisBeAttached))) {
      harmony.Patch(method, postfix: new HarmonyMethod(typeof(ToolPatches), nameof(CanBeAttached_Postfix)));
    }

    harmony.Patch(
        AccessTools.Method(typeof(Tool), nameof(Tool.attach)),
        prefix: new HarmonyMethod(typeof(ToolPatches), nameof(Attach_Prefix)));

    // Refresh the sprite right before the ivbag is drawn, so it is always correct no matter how
    // the contents changed (loading, unloading, stacking, consumption, multiplayer sync).
    var drawMethods = AccessTools.GetDeclaredMethods(typeof(Tool)).Where(m => m.Name == nameof(Tool.drawInMenu)).ToList();
    if (drawMethods.Count == 0)
      ModEntry.Instance.Monitor.Log("Couldn't find Tool.drawInMenu to patch; the IV bag sprite won't change with its contents.", StardewModdingAPI.LogLevel.Warn);
    foreach (var method in drawMethods)
      harmony.Patch(method, prefix: new HarmonyMethod(typeof(ToolPatches), nameof(DrawInMenu_Prefix)));
  }

  private static void DrawInMenu_Prefix(Tool __instance) {
    ModEntry.Instance.SyncSprite(__instance);
  }

  // __args is used instead of named parameters so this doesn't depend on the game's parameter names.
  private static void CanBeAttached_Postfix(Tool __instance, object[] __args, ref bool __result) {
    if (__instance.ItemId != ModEntry.kToolId)
      return;

    var item = __args.Length > 0 ? __args[0] as SObject : null;
    __result = item is null || ModEntry.Instance.IsAccepted(item); // null = removing the attachment
  }

  private static bool Attach_Prefix(Tool __instance, object[] __args, ref SObject __result) {
    if (__instance.ItemId != ModEntry.kToolId)
      return true; // run the original for every other tool

    var incoming = __args.Length > 0 ? __args[0] as SObject : null;
    var slots = __instance.attachments;

    // Right-click with empty hand: take the coffee back out.
    if (incoming is null) {
      __result = slots[0];
      slots[0] = null;
      Game1.playSound("dwop");
      return false;
    }

    if (!ModEntry.Instance.IsAccepted(incoming)) {
      __result = incoming;
      return false;
    }

    SObject current = slots[0];

    if (current is null) {
      slots[0] = incoming;
      Game1.playSound("button1");
      __result = null;
    } else if (current.QualifiedItemId == incoming.QualifiedItemId) {
      int leftover = current.addToStack(incoming);
      Game1.playSound("button1");
      if (leftover > 0) {
        incoming.Stack = leftover;
        __result = incoming;
      } else {
        __result = null;
      }
    } else {
      // Different accepted item: swap.
      slots[0] = incoming;
      Game1.playSound("button1");
      __result = current;
    }

    return false;
  }
}
