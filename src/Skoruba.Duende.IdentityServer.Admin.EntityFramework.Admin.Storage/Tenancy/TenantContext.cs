// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Tenancy;

/// <summary>
/// Mutable, request-scoped implementation of <see cref="ITenantContext"/>.
/// Registered as Scoped and populated once per request by the tenant-resolution
/// middleware; unresolved requests leave it in its default unscoped state.
/// </summary>
public class TenantContext : ITenantContext
{
    public bool IsScoped { get; private set; }

    public Guid? OrganizationId { get; private set; }

    public Guid? ProjectId { get; private set; }

    public string OrganizationSlug { get; private set; }

    public string ProjectSlug { get; private set; }

    public OrganizationRole? Role { get; private set; }

    public bool IsPlatformAdministrator { get; set; }

    /// <summary>
    /// Enters an organization without selecting a project. Configuration query
    /// filters stay off - organization-level screens (projects, members) do their
    /// own filtering on OrganizationId.
    /// </summary>
    public void SetOrganization(Guid organizationId, string organizationSlug, OrganizationRole? role)
    {
        OrganizationId = organizationId;
        OrganizationSlug = organizationSlug;
        Role = role;
        ProjectId = null;
        ProjectSlug = null;
        IsScoped = false;
    }

    /// <summary>
    /// Enters a project. From this point every query against the IdentityServer
    /// configuration entities is filtered to this project.
    /// </summary>
    public void SetProject(Guid organizationId, string organizationSlug, Guid projectId, string projectSlug, OrganizationRole? role)
    {
        OrganizationId = organizationId;
        OrganizationSlug = organizationSlug;
        ProjectId = projectId;
        ProjectSlug = projectSlug;
        Role = role;
        IsScoped = true;
    }

    /// <summary>
    /// Drops back to an unfiltered view. Only legitimate for platform operators and
    /// for background work such as migrations and seeding.
    /// </summary>
    public void Clear()
    {
        OrganizationId = null;
        OrganizationSlug = null;
        ProjectId = null;
        ProjectSlug = null;
        Role = null;
        IsScoped = false;
    }
}
