using System;
using System.Collections.Generic;

namespace RogueCSharp.Models;

public partial class Inventory
{
    public int InventoryId { get; set; }

    public int? InvCategory { get; set; }

    public string? TemplateId { get; set; }

    public string? CodeName { get; set; }

    public string? RealName { get; set; }

    public string? PluralName { get; set; }

    public int? Identified { get; set; }

    public int? Groupable { get; set; }

    public int? Assigned { get; set; }

    public int? Wieldable { get; set; }

    public int? Cursed { get; set; }

    public int? Protected { get; set; }

    public int? AmorClass { get; set; }

    public int? Increment { get; set; }

    public int? DamageInc { get; set; }

    public int? AccuracyInc { get; set; }

    public int? MinDamage { get; set; }

    public int? MaxDamage { get; set; }

    public int? ThrowingBonus { get; set; }

    public int? Probability { get; set; }

    public int? SaleValue { get; set; }

    public string? DisplayChar { get; set; }

    public string? ForeColor { get; set; }

    public string? BackColor { get; set; }

    public string? ActivateMsg { get; set; }

    public string? DeactivateMsg { get; set; }

    public virtual InvCategory? InvCategoryNavigation { get; set; }
}
