// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;

/// <summary>
/// A workspace inside an organization. A project owns IdentityServer clients,
/// API resources, API scopes and identity resources; it is the unit the tenant
/// query filters key on.
/// </summary>
public class Project
{
    public Guid Id { get; set; }

    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; }

    /// <summary>
    /// URL-safe identifier, unique within the owning organization. Appears in
    /// admin routes as /o/{orgSlug}/p/{slug}.
    /// </summary>
    public string Slug { get; set; }

    public string Name { get; set; }

    public string Description { get; set; }

    /// <summary>
    /// Free-form environment label ("development", "staging", "production") used
    /// for grouping and for environment-aware configuration rules.
    /// </summary>
    public string Environment { get; set; }

    public bool IsActive { get; set; } = true;

    public string CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
