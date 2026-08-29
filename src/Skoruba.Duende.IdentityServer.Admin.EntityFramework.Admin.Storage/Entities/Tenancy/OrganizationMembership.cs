// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;

/// <summary>
/// Grants one user a role in one organization. A user with no membership row for
/// an organization cannot see it at all.
/// </summary>
public class OrganizationMembership
{
    public Guid Id { get; set; }

    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; }

    /// <summary>
    /// AspNetUsers.Id. Not a foreign key - the identity store is a separate context.
    /// </summary>
    public string UserId { get; set; }

    public OrganizationRole Role { get; set; }

    public string CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
