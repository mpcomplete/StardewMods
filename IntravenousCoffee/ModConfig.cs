using System.Collections.Generic;

namespace IntravenousCoffee;

// User-editable settings (config.json is generated on first run)
public class ModConfig {
  public int ShopPrice { get; set; } = 2000;

  public int CoffeeDurationSeconds { get; set; } = 1 * 60 + 23;  // 1:23 min
  public int WithdrawalDurationSeconds { get; set; } = 2 * 60 * 60; // 2 hours

  public float CoffeeSpeed { get; set; } = 1f;
  public float WithdrawalSpeed { get; set; } = -1f;

  /// <summary>Qualified item IDs that can be loaded into the flask.</summary>
  public List<string> AcceptedItemIds { get; set; } = new() { "(O)395" };
}
