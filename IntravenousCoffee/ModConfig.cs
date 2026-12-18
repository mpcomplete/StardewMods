using System.Collections.Generic;

namespace IntravenousCoffee;

/// <summary>User-editable settings (config.json is generated on first run).</summary>
public class ModConfig {
  /// <summary>How often the flask acts, in 10-minute game-time ticks (6 = once per in-game hour).</summary>
  public int ApplyEveryTenMinuteTicks { get; set; } = 6;

  public int CoffeeDurationSeconds { get; set; } = 1 * 60 + 23;  // 1:23 min
  public int WithdrawalDurationSeconds { get; set; } = 2 * 60 * 60; // 2 hours

  public int FullThreshhold { get; set; } = 10;

  /// <summary>Speed bonus while the flask holds coffee. One coffee is consumed per application.</summary>
  public float BoostSpeed { get; set; } = 1f;

  /// <summary>If true, an empty flask applies a debuff.</summary>
  public bool EnablePenalty { get; set; } = true;

  /// <summary>Speed change applied by the empty-flask debuff (use a negative value).</summary>
  public float PenaltySpeed { get; set; } = -1f;

  /// <summary>Qualified item IDs that can be loaded into the flask.</summary>
  public List<string> AcceptedItemIds { get; set; } = new() { "(O)395" };

  /// <summary>Sell the flask in Robin's carpenter shop.</summary>
  public bool SellInShop { get; set; } = true;

  public int ShopPrice { get; set; } = 2000;
}
