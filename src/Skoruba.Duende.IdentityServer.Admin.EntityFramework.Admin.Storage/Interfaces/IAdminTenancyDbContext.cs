// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Interfaces;

/// <summary>
/// Store contract for the tenancy tables. Kept separate from
/// <see cref="IAdminConfigurationStoreDbContext"/> so repositories can depend on
/// exactly the surface they use.
/// </summary>
public interface IAdminTenancyDbContext
{
    DbSet<Organization> Organizations { get; set; }

    DbSet<Project> Projects { get; set; }

    DbSet<OrganizationMembership> OrganizationMemberships { get; set; }

    DbSet<OrganizationInvitation> OrganizationInvitations { get; set; }

    int SaveChanges();

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
