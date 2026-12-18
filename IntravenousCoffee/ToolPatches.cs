using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.ItemTypeDefinitions;
using SObject = StardewValley.Object;

namespace IntravenousCoffee;

/// GenericTool doesn't accept attachments on its own, so these patches let the ivbag take coffee
/// through the same inventory interactions as bait on a fishing rod. Only affects the ivbag.
internal static class ToolPatches {
  public static void Apply(string harmonyId) {
    var harmony = new Harmony(harmonyId);

    harmony.Patch(
        AccessTools.Method(typeof(Farmer), nameof(Farmer.BeginUsingTool)),
        prefix: new HarmonyMethod(typeof(ToolPatches), nameof(BeginUsingTool)));

    // Patch every overload of canThisBeAttached so it works whichever one the game calls.
    foreach (var method in AccessTools.GetDeclaredMethods(typeof(Tool)).Where(m => m.Name == nameof(Tool.canThisBeAttached)))
      harmony.Patch(method, postfix: new HarmonyMethod(typeof(ToolPatches), nameof(canThisBeAttached)));
    harmony.Patch(
        AccessTools.Method(typeof(Tool), nameof(Tool.attach)),
        prefix: new HarmonyMethod(typeof(ToolPatches), nameof(attach)));

    // Refresh the sprite right before the ivbag is drawn, so it is always correct no matter how
    // the contents changed (loading, unloading, stacking, consumption, multiplayer sync).
    var drawMethods = AccessTools.GetDeclaredMethods(typeof(Tool)).Where(m => m.Name == nameof(Tool.drawInMenu)).ToList();
    if (drawMethods.Count == 0)
      ModEntry.Instance.Monitor.Log("Couldn't find Tool.drawInMenu to patch; the IV bag sprite won't change with its contents.", StardewModdingAPI.LogLevel.Warn);
    foreach (var method in drawMethods)
      harmony.Patch(method, prefix: new HarmonyMethod(typeof(ToolPatches), nameof(drawInMenu)));

    // Attachment slot
    var slotMethod = AccessTools.Method(typeof(Tool), "DrawAttachmentSlot");
    if (slotMethod is null)
      ModEntry.Instance.Monitor.Log("Couldn't find Tool.DrawAttachmentSlot to patch; the custom attachment slot sprite won't be drawn.", StardewModdingAPI.LogLevel.Warn);
    else
      harmony.Patch(slotMethod, prefix: new HarmonyMethod(typeof(ToolPatches), nameof(DrawAttachmentSlot)));
  }

  // Prevent using the IV bag tool.
  private static bool BeginUsingTool(Farmer __instance) {
    if (__instance.CurrentTool?.ItemId != ModEntry.kToolId)
      return true;  // default behavior
    return false;  // deny
  }

  // __args is used instead of named parameters so this doesn't depend on the game's parameter names.
  private static void canThisBeAttached(Tool __instance, object[] __args, ref bool __result) {
    if (__instance.ItemId != ModEntry.kToolId)
      return;

    var item = __args.Length > 0 ? __args[0] as SObject : null;
    __result = item is null || ModEntry.Instance.IsAccepted(item); // null = removing the attachment
  }

  private static bool attach(Tool __instance, object[] __args, ref SObject __result) {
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

  private static bool drawInMenu(Tool __instance, SpriteBatch spriteBatch, Vector2 location, float scaleSize, float transparency, float layerDepth, StackDrawType drawStackNumber, Color color) {
    if (__instance.ItemId != ModEntry.kToolId)
      return true; // vanilla draw for every other tool
    // Same as vanilla Tool.drawInMenu, except GetSourceRect receives the frame to use.
    __instance.AdjustMenuDrawForRecipes(ref transparency, ref scaleSize);
    ParsedItemData data = ItemRegistry.GetDataOrErrorItem(__instance.QualifiedItemId);
    spriteBatch.Draw(
        data.GetTexture(),
        location + new Vector2(32f, 32f),
        data.GetSourceRect(0, ModEntry.Instance.GetSpriteFrame(__instance)),
        color * transparency,
        0f,
        new Vector2(8f, 8f),
        4f * scaleSize,
        SpriteEffects.None,
        layerDepth);
    __instance.DrawMenuIcons(spriteBatch, location, scaleSize, transparency, layerDepth, drawStackNumber, color);
    return false;
  }

  private static bool DrawAttachmentSlot(Tool __instance, int slot, SpriteBatch b, int x, int y) {
    var texture = ModEntry.Instance.Helper.GameContent.Load<Texture2D>(ModEntry.kAttachmentSlotAsset);
    b.Draw(texture, new Rectangle(x, y, 64, 64), Color.White);

    // Draw the loaded coffee on top of the slot sprite.
    if (slot < __instance.attachments.Count)
      __instance.attachments[slot]?.drawInMenu(b, new(x, y), 1f);

    return false;
  }
}
