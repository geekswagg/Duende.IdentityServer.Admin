// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Collections.Generic;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;

/// <summary>
/// The top-level tenant. Everything a customer owns - projects, applications and
/// the resources those applications use - hangs off an organization.
/// </summary>
public class Organization
{
    public Guid Id { get; set; }

    /// <summary>
    /// URL-safe identifier, unique across the deployment. Appears in admin routes
    /// as /o/{slug}. Immutable once other systems have linked to it.
    /// </summary>
    public string Slug { get; set; }

    public string Name { get; set; }

    public string Description { get; set; }

    /// <summary>
    /// A deactivated organization stays queryable for auditing but is refused at
    /// the tenant-resolution boundary, so none of its projects can be operated on.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// AspNetUsers.Id of the creator. Deliberately not a foreign key: users live in
    /// a different DbContext (and potentially a different database).
    /// </summary>
    public string CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public ICollection<Project> Projects { get; set; } = new List<Project>();

    public ICollection<OrganizationMembership> Members { get; set; } = new List<OrganizationMembership>();

    public ICollection<OrganizationInvitation> Invitations { get; set; } = new List<OrganizationInvitation>();
}
