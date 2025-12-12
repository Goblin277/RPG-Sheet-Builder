using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Scaffolding.Internal;

namespace TEST_rpg_sheet_maker.Models;

public partial class AppDbContext : DbContext
{
    public AppDbContext()
    {
    }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<CharacterSheets> CharacterSheets { get; set; }

    public virtual DbSet<ElementTypes> ElementTypes { get; set; }

    public virtual DbSet<TemplateElements> TemplateElements { get; set; }

    public virtual DbSet<Templates> Templates { get; set; }

    public virtual DbSet<Users> Users { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseMySql("server=localhost;database=rpg_sheet_builder;user=root;password=vash_parol", Microsoft.EntityFrameworkCore.ServerVersion.Parse("9.0.1-mysql"));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .UseCollation("utf8mb4_unicode_ci")
            .HasCharSet("utf8mb4");

        modelBuilder.Entity<CharacterSheets>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.HasIndex(e => e.OwnerId, "OwnerId");

            entity.HasIndex(e => e.TemplateId, "TemplateId");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.Data).HasColumnType("json");
            entity.Property(e => e.Title).HasMaxLength(100);
            entity.Property(e => e.UpdatedAt)
                .ValueGeneratedOnAddOrUpdate()
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Owner).WithMany(p => p.CharacterSheets)
                .HasForeignKey(d => d.OwnerId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("charactersheets_ibfk_2");

            entity.HasOne(d => d.Template).WithMany(p => p.CharacterSheets)
                .HasForeignKey(d => d.TemplateId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("charactersheets_ibfk_1");
        });

        modelBuilder.Entity<ElementTypes>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.DefaultHeight).HasDefaultValueSql("'30'");
            entity.Property(e => e.DefaultProperties).HasColumnType("json");
            entity.Property(e => e.DefaultWidth).HasDefaultValueSql("'100'");
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<TemplateElements>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.HasIndex(e => e.ElementTypeId, "ElementTypeId");

            entity.HasIndex(e => e.TemplateId, "TemplateId");

            entity.Property(e => e.Properties).HasColumnType("json");
            entity.Property(e => e.X).HasDefaultValueSql("'0'");
            entity.Property(e => e.Y).HasDefaultValueSql("'0'");

            entity.HasOne(d => d.ElementType).WithMany(p => p.TemplateElements)
                .HasForeignKey(d => d.ElementTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("templateelements_ibfk_2");

            entity.HasOne(d => d.Template).WithMany(p => p.TemplateElements)
                .HasForeignKey(d => d.TemplateId)
                .HasConstraintName("templateelements_ibfk_1");
        });

        modelBuilder.Entity<Templates>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.HasIndex(e => e.AuthorId, "AuthorId");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.Title).HasMaxLength(100);

            entity.HasOne(d => d.Author).WithMany(p => p.Templates)
                .HasForeignKey(d => d.AuthorId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("templates_ibfk_1");
        });

        modelBuilder.Entity<Users>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.HasIndex(e => e.Email, "Email").IsUnique();

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("datetime");
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.Username).HasMaxLength(100);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
