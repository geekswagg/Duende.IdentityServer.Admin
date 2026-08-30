// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Tenancy;

/// <summary>
/// The tenant scope in force for the current unit of work.
/// </summary>
/// <remarks>
/// Resolved per request from the /o/{org}/p/{project} route. It is deliberately
/// unscoped by default: the IdentityServer runtime (token and discovery endpoints)
/// shares the configuration DbContext and must keep seeing every client, so the
/// query filters only engage once something has explicitly entered a project.
/// </remarks>
public interface ITenantContext
{
    /// <summary>
    /// True when a project scope has been established and tenant query filters
    /// should restrict configuration data to <see cref="ProjectId"/>.
    /// </summary>
    bool IsScoped { get; }

    Guid? OrganizationId { get; }

    Guid? ProjectId { get; }

    string OrganizationSlug { get; }

    string ProjectSlug { get; }

    /// <summary>
    /// The caller's role in <see cref="OrganizationId"/>, or null when unscoped.
    /// </summary>
    OrganizationRole? Role { get; }

    /// <summary>
    /// Platform operators administer the deployment across all tenants. They run
    /// unscoped unless they explicitly enter a project.
    /// </summary>
    bool IsPlatformAdministrator { get; }
}
