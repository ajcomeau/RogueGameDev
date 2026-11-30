using System;
using System.Collections.Generic;

namespace RogueCSharp.Models;

public partial class Monster
{
    public int MonsterId { get; set; }

    public string CharacterName { get; set; } = null!;

    public int MinStartingHp { get; set; }

    public int MaxStartingHp { get; set; }

    public int ArmorClass { get; set; }

    public int ExpReward { get; set; }

    public int MinLevel { get; set; }

    public int MaxLevel { get; set; }

    public int AppearanceProb { get; set; }

    public int MinAttackDmg { get; set; }

    public int MaxAttackDmg { get; set; }

    public string DisplayChar { get; set; } = null!;

    public string ForeColor { get; set; } = null!;

    public string BackColor { get; set; } = null!;

    public int SpecialAttackProb { get; set; }

    public string? SpecialAttack { get; set; }

    public int Aggressive { get; set; }

    public int Inertia { get; set; }

    public int CanRegenerate { get; set; }
}
