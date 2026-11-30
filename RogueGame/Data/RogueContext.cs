using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using RogueCSharp.Models;

namespace RogueCSharp.Data;

public partial class RogueContext : DbContext
{
    public RogueContext()
    {
    }

    public RogueContext(DbContextOptions<RogueContext> options)
        : base(options)
    {
    }

    public virtual DbSet<InvCategory> InvCategories { get; set; }

    public virtual DbSet<Inventory> Inventories { get; set; }

    public virtual DbSet<Monster> Monsters { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlite("Datasource=.\\Data\\rogue.db");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InvCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId);

            entity.HasIndex(e => e.CategoryId, "IX_InvCategories_CategoryID").IsUnique();

            entity.HasIndex(e => e.Description, "IX_InvCategories_Description").IsUnique();

            entity.Property(e => e.CategoryId)
                .ValueGeneratedNever()
                .HasColumnName("CategoryID");
        });

        modelBuilder.Entity<Inventory>(entity =>
        {
            entity.ToTable("Inventory");

            entity.Property(e => e.InventoryId).HasColumnName("InventoryID");
            entity.Property(e => e.PluralName).HasColumnType("NUMERIC");
            entity.Property(e => e.RealName).HasColumnType("NUMERIC");
            entity.Property(e => e.TemplateId).HasColumnName("TemplateID");

            entity.HasOne(d => d.InvCategoryNavigation).WithMany(p => p.Inventories).HasForeignKey(d => d.InvCategory);
        });

        modelBuilder.Entity<Monster>(entity =>
        {
            entity.HasIndex(e => e.DisplayChar, "IX_Monsters_DisplayChar").IsUnique();

            entity.HasIndex(e => e.MonsterId, "IX_Monsters_MonsterID").IsUnique();

            entity.Property(e => e.MonsterId).HasColumnName("MonsterID");
            entity.Property(e => e.ArmorClass)
                .HasDefaultValue(5)
                .HasColumnType("NUMERIC");
            entity.Property(e => e.BackColor).HasDefaultValue("Black");
            entity.Property(e => e.ForeColor).HasDefaultValue("LightGray");
            entity.Property(e => e.Inertia).HasDefaultValue(35);
            entity.Property(e => e.MaxStartingHp).HasColumnName("MaxStartingHP");
            entity.Property(e => e.MinLevel).HasColumnType("NUMERIC");
            entity.Property(e => e.MinStartingHp).HasColumnName("MinStartingHP");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
