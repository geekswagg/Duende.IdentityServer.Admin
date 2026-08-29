// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Interfaces;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Repositories.Interfaces;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Repositories
{
    public class ProjectResourceRepository<TDbContext> : IProjectResourceRepository
        where TDbContext : DbContext, IAdminConfigurationDbContext
    {
        protected readonly TDbContext DbContext;

        public ProjectResourceRepository(TDbContext dbContext)
        {
            DbContext = dbContext;
        }

        public async Task<Dictionary<Guid, int>> CountClientsByProjectAsync(IReadOnlyCollection<Guid> projectIds)
        {
            if (projectIds == null || projectIds.Count == 0)
            {
                return new Dictionary<Guid, int>();
            }

            var counts = await DbContext.Clients
                .IgnoreQueryFilters()
                .Select(x => new { ProjectId = EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) })
                .Where(x => x.ProjectId != null && projectIds.Contains(x.ProjectId.Value))
                .GroupBy(x => x.ProjectId.Value)
                .Select(g => new { ProjectId = g.Key, Count = g.Count() })
                .ToListAsync();

            return counts.ToDictionary(x => x.ProjectId, x => x.Count);
        }

        public async Task<bool> HasResourcesAsync(Guid projectId)
        {
            if (await DbContext.Clients.IgnoreQueryFilters()
                    .AnyAsync(x => EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == projectId))
            {
                return true;
            }

            if (await DbContext.ApiResources.IgnoreQueryFilters()
                    .AnyAsync(x => EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == projectId))
            {
                return true;
            }

            if (await DbContext.ApiScopes.IgnoreQueryFilters()
                    .AnyAsync(x => EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == projectId))
            {
                return true;
            }

            return await DbContext.IdentityResources.IgnoreQueryFilters()
                .AnyAsync(x => EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == projectId);
        }

        public async Task<int> DeleteResourcesAsync(Guid projectId)
        {
            // ExecuteDelete bypasses the change tracker, so the child rows (secrets,
            // redirect URIs, scopes) are removed by the database cascades that Duende
            // already declares on those relationships.
            var removed = await DbContext.Clients.IgnoreQueryFilters()
                .Where(x => EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == projectId)
                .ExecuteDeleteAsync();

            removed += await DbContext.ApiResources.IgnoreQueryFilters()
                .Where(x => EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == projectId)
                .ExecuteDeleteAsync();

            removed += await DbContext.ApiScopes.IgnoreQueryFilters()
                .Where(x => EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == projectId)
                .ExecuteDeleteAsync();

            removed += await DbContext.IdentityResources.IgnoreQueryFilters()
                .Where(x => EF.Property<Guid?>(x, TenantConsts.ProjectIdColumn) == projectId)
                .ExecuteDeleteAsync();

            return removed;
        }
    }
}
