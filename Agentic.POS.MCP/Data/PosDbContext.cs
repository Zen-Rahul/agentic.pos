using System;
using System.Collections.Generic;
using Agentic.POS.MCP.Models;
using Microsoft.EntityFrameworkCore;

namespace Agentic.POS.MCP.Data;

public partial class PosDbContext : DbContext
{
    public PosDbContext(DbContextOptions<PosDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<CheeseOption> CheeseOptions { get; set; }

    public virtual DbSet<Item> Items { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<Pizza> Pizzas { get; set; }

    public virtual DbSet<Sauce> Sauces { get; set; }

    public virtual DbSet<Topping> Toppings { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CheeseOption>(entity =>
        {
            entity.HasIndex(e => e.PizzaId, "IX_CheeseOptions_PizzaId");

            entity.Property(e => e.ExtraCheesePrice).HasColumnType("decimal(18, 2)");
            entity.Property(e => e.Price).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Pizza).WithMany(p => p.CheeseOptions).HasForeignKey(d => d.PizzaId);
        });

        modelBuilder.Entity<Item>(entity =>
        {
            entity.Property(e => e.Price).HasColumnType("decimal(18, 2)");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasIndex(e => e.UserId, "IX_Orders_UserId");

            entity.Property(e => e.Value).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.User).WithMany(p => p.Orders).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<Pizza>(entity =>
        {
            entity.HasIndex(e => e.OrderId, "IX_Pizzas_OrderId");

            entity.Property(e => e.BasePrice).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Order).WithMany(p => p.Pizzas).HasForeignKey(d => d.OrderId);
        });

        modelBuilder.Entity<Sauce>(entity =>
        {
            entity.HasIndex(e => e.PizzaId, "IX_Sauces_PizzaId");

            entity.Property(e => e.Price).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Pizza).WithMany(p => p.Sauces).HasForeignKey(d => d.PizzaId);
        });

        modelBuilder.Entity<Topping>(entity =>
        {
            entity.HasIndex(e => e.PizzaId, "IX_Toppings_PizzaId");

            entity.Property(e => e.Price).HasColumnType("decimal(18, 2)");

            entity.HasOne(d => d.Pizza).WithMany(p => p.Toppings).HasForeignKey(d => d.PizzaId);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(e => e.MobileNumber).HasMaxLength(10);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
