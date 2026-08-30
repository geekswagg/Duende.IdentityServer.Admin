// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Threading;
using System.Threading.Tasks;
using Duende.IdentityServer.EntityFramework.DbContexts;
using Duende.IdentityServer.EntityFramework.Entities;
using Microsoft.EntityFrameworkCore;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Interfaces;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Shared.DbContexts
{
    public class IdentityServerConfigurationDbContext : ConfigurationDbContext<IdentityServerConfigurationDbContext>, IAdminConfigurationDbContext
    {
        private readonly ITenantContext _tenantContext;

        /// <summary>
        /// The IdentityServer configuration entities a project owns. Everything else
        /// in this context (identity providers, signing keys) stays deployment-wide.
        /// </summary>
        private static readonly Type[] ProjectOwnedTypes =
        {
            typeof(Client),
            typeof(ApiResource),
            typeof(ApiScope),
            typeof(IdentityResource)
        };

        public IdentityServerConfigurationDbContext(DbContextOptions<IdentityServerConfigurationDbContext> options)
            : this(options, null)
        {
        }

        /// <summary>
        /// Constructor used at runtime. The dependency-injection container picks this
        /// overload whenever <see cref="ITenantContext"/> is registered; the shorter
        /// one keeps the context usable from tests and design-time tooling that have
        /// no tenancy services.
        /// </summary>
        public IdentityServerConfigurationDbContext(DbContextOptions<IdentityServerConfigurationDbContext> options, ITenantContext tenantContext)
            : base(options)
        {
            _tenantContext = tenantContext;
        }

        /// <summary>
        /// Whether the tenant query filters are engaged. False for the IdentityServer
        /// runtime, for platform operators who have not entered a project, and for
        /// migrations and seeding.
        /// </summary>
        public bool TenantFilterEnabled => _tenantContext is { IsScoped: true };

        /// <summary>
        /// Project the current unit of work is scoped to. Read by the query filters,
        /// so EF turns it into a query parameter rather than baking it into the model.
        /// </summary>
        public Guid? CurrentProjectId => _tenantContext?.ProjectId;

        public DbSet<ApiResourceProperty> ApiResourceProperties { get; set; }

        public DbSet<IdentityResourceProperty> IdentityResourceProperties { get; set; }

        public DbSet<ApiResourceSecret> ApiSecrets { get; set; }

        public DbSet<ApiScopeClaim> ApiScopeClaims { get; set; }

        public DbSet<IdentityResourceClaim> IdentityClaims { get; set; }

        public DbSet<ApiResourceClaim> ApiResourceClaims { get; set; }

        public DbSet<ClientGrantType> ClientGrantTypes { get; set; }

        public DbSet<ClientScope> ClientScopes { get; set; }

        public DbSet<ClientSecret> ClientSecrets { get; set; }

        public DbSet<ClientPostLogoutRedirectUri> ClientPostLogoutRedirectUris { get; set; }

        public DbSet<ClientIdPRestriction> ClientIdPRestrictions { get; set; }

        public DbSet<ClientRedirectUri> ClientRedirectUris { get; set; }

        public DbSet<ClientClaim> ClientClaims { get; set; }

        public DbSet<ClientProperty> ClientProperties { get; set; }

        public DbSet<ApiScopeProperty> ApiScopeProperties { get; set; }

        public DbSet<ApiResourceScope> ApiResourceScopes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigureTenantOwnership(modelBuilder);
        }

        /// <summary>
        /// Adds the owning-project column to the Duende entities as a shadow property.
        /// They come from a NuGet package and cannot carry the field themselves, and a
        /// shadow property still produces a real, indexed column that global query
        /// filters can key on - unlike a join table, which every repository would have
        /// to remember to join.
        /// </summary>
        private void ConfigureTenantOwnership(ModelBuilder modelBuilder)
        {
            foreach (var clrType in ProjectOwnedTypes)
            {
                var entity = modelBuilder.Entity(clrType);

                entity.Property<Guid?>(TenantConsts.ProjectIdColumn);
                entity.HasIndex(TenantConsts.ProjectIdColumn);
            }

            // No foreign key to Projects: that table lives in AdminConfigurationDbContext
            // and may be pointed at a different database. Referential integrity is kept
            // by the project-deletion path, which reassigns or removes owned resources.
            modelBuilder.Entity<Client>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ApiResource>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ApiScope>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<IdentityResource>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            ConfigureDependentTenantFilters(modelBuilder);
        }

        /// <summary>
        /// Repeats each owner filter on the child collections.
        /// </summary>
        /// <remarks>
        /// Filtering only the four owners is not enough. The children are exposed as
        /// their own DbSets and the repositories look several of them up by primary
        /// key alone - GetClientSecretAsync(id) is the clearest example - so without a
        /// filter of their own a caller in one project could read a secret belonging
        /// to another simply by guessing an integer. Keying each child off its owner
        /// closes that path and is also what EF asks for to keep the model consistent.
        /// </remarks>
        private void ConfigureDependentTenantFilters(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ClientSecret>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.Client, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ClientClaim>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.Client, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ClientProperty>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.Client, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ClientScope>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.Client, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ClientGrantType>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.Client, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ClientRedirectUri>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.Client, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ClientPostLogoutRedirectUri>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.Client, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ClientIdPRestriction>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.Client, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ClientCorsOrigin>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.Client, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ApiResourceSecret>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.ApiResource, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ApiResourceClaim>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.ApiResource, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ApiResourceProperty>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.ApiResource, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ApiResourceScope>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.ApiResource, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ApiScopeClaim>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.Scope, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<ApiScopeProperty>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.Scope, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<IdentityResourceClaim>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.IdentityResource, TenantConsts.ProjectIdColumn) == CurrentProjectId);

            modelBuilder.Entity<IdentityResourceProperty>()
                .HasQueryFilter(x => !TenantFilterEnabled || EF.Property<Guid?>(x.IdentityResource, TenantConsts.ProjectIdColumn) == CurrentProjectId);
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            StampOwningProject();

            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            StampOwningProject();

            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        /// <summary>
        /// Writes the owning project onto tenant-owned rows on the way to the database.
        /// Inserts inherit the current project; updates are pinned back to it so that a
        /// tampered payload cannot move a client into another project.
        /// </summary>
        private void StampOwningProject()
        {
            if (!TenantFilterEnabled)
            {
                return;
            }

            var projectId = CurrentProjectId;

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.State != EntityState.Added && entry.State != EntityState.Modified)
                {
                    continue;
                }

                if (Array.IndexOf(ProjectOwnedTypes, entry.Metadata.ClrType) < 0)
                {
                    continue;
                }

                entry.Property(TenantConsts.ProjectIdColumn).CurrentValue = projectId;
            }
        }

        /// <summary>
        /// Reads the owning project of a tracked or attached tenant-owned entity.
        /// </summary>
        public Guid? GetOwningProjectId(object entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            return (Guid?)Entry(entity).Property(TenantConsts.ProjectIdColumn).CurrentValue;
        }

        /// <summary>
        /// Assigns a tenant-owned entity to a project. Only meaningful for platform
        /// operators working unscoped - inside a project scope the value is overwritten
        /// on save by <see cref="StampOwningProject"/>.
        /// </summary>
        public void SetOwningProjectId(object entity, Guid? projectId)
        {
            ArgumentNullException.ThrowIfNull(entity);

            Entry(entity).Property(TenantConsts.ProjectIdColumn).CurrentValue = projectId;
        }
    }
}
