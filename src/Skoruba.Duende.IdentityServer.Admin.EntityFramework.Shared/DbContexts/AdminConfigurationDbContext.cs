// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using Microsoft.EntityFrameworkCore;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Interfaces;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Helpers;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Shared.DbContexts;

public class AdminConfigurationDbContext : DbContext, IAdminConfigurationStoreDbContext, IAdminTenancyDbContext
{
    public DbSet<ConfigurationRule> ConfigurationRules { get; set; }

    public DbSet<Organization> Organizations { get; set; }

    public DbSet<Project> Projects { get; set; }

    public DbSet<OrganizationMembership> OrganizationMemberships { get; set; }

    public DbSet<OrganizationInvitation> OrganizationInvitations { get; set; }

    public AdminConfigurationDbContext(DbContextOptions<AdminConfigurationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureConfigurationRules(modelBuilder);
        ConfigureTenancy(modelBuilder);
        SeedDefaultRules(modelBuilder);
    }

    private void ConfigureConfigurationRules(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ConfigurationRule>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RuleType).IsRequired();
            entity.Property(e => e.ResourceType).IsRequired();
            entity.Property(e => e.IssueType).IsRequired();
            entity.Property(e => e.IsEnabled).IsRequired();
            entity.Property(e => e.Configuration).HasMaxLength(2000);
            entity.Property(e => e.MessageTemplate).HasMaxLength(500);
            entity.Property(e => e.FixDescription).HasMaxLength(1000);
            entity.Property(e => e.CreatedAt).IsRequired();

            entity.HasIndex(e => e.RuleType).IsUnique();
        });
    }

    private void ConfigureTenancy(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Organization>(entity =>
        {
            entity.ToTable(TenantTableConsts.Organizations);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Slug).IsRequired().HasMaxLength(TenantConsts.SlugMaxLength);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(TenantConsts.NameMaxLength);
            entity.Property(e => e.Description).HasMaxLength(TenantConsts.DescriptionMaxLength);
            entity.Property(e => e.CreatedByUserId).HasMaxLength(450);
            entity.Property(e => e.CreatedAt).IsRequired();

            entity.HasIndex(e => e.Slug).IsUnique();
        });

        modelBuilder.Entity<Project>(entity =>
        {
            entity.ToTable(TenantTableConsts.Projects);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Slug).IsRequired().HasMaxLength(TenantConsts.SlugMaxLength);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(TenantConsts.NameMaxLength);
            entity.Property(e => e.Description).HasMaxLength(TenantConsts.DescriptionMaxLength);
            entity.Property(e => e.Environment).HasMaxLength(TenantConsts.SlugMaxLength);
            entity.Property(e => e.CreatedByUserId).HasMaxLength(450);
            entity.Property(e => e.CreatedAt).IsRequired();

            entity.HasOne(e => e.Organization)
                .WithMany(o => o.Projects)
                .HasForeignKey(e => e.OrganizationId)
                .OnDelete(DeleteBehavior.Cascade);

            // Slugs only have to be unique inside their organization, so two
            // tenants can both own a project called "production".
            entity.HasIndex(e => new { e.OrganizationId, e.Slug }).IsUnique();
        });

        modelBuilder.Entity<OrganizationMembership>(entity =>
        {
            entity.ToTable(TenantTableConsts.OrganizationMemberships);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(450);
            entity.Property(e => e.CreatedByUserId).HasMaxLength(450);
            entity.Property(e => e.CreatedAt).IsRequired();

            entity.HasOne(e => e.Organization)
                .WithMany(o => o.Members)
                .HasForeignKey(e => e.OrganizationId)
                .OnDelete(DeleteBehavior.Cascade);

            // One row per user per organization; the role lives on the row.
            entity.HasIndex(e => new { e.OrganizationId, e.UserId }).IsUnique();

            // Drives "which organizations can I see?" on every request.
            entity.HasIndex(e => e.UserId);
        });

        modelBuilder.Entity<OrganizationInvitation>(entity =>
        {
            entity.ToTable(TenantTableConsts.OrganizationInvitations);
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(256);
            entity.Property(e => e.TokenHash).IsRequired().HasMaxLength(128);
            entity.Property(e => e.InvitedByUserId).HasMaxLength(450);
            entity.Property(e => e.AcceptedByUserId).HasMaxLength(450);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.ExpiresAt).IsRequired();

            entity.HasOne(e => e.Organization)
                .WithMany(o => o.Invitations)
                .HasForeignKey(e => e.OrganizationId)
                .OnDelete(DeleteBehavior.Cascade);

            // Redeeming an invitation is a lookup by token hash alone.
            entity.HasIndex(e => e.TokenHash).IsUnique();
            entity.HasIndex(e => new { e.OrganizationId, e.Email });
        });
    }

    private void SeedDefaultRules(ModelBuilder modelBuilder)
    {
        // Use ConfigurationRuleSeedHelper for consistent seed data across all providers
        var configurationRules = ConfigurationRuleSeedHelper.GetSeedData();

        modelBuilder.Entity<ConfigurationRule>().HasData(configurationRules);
    }
}
