// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;

/// <summary>
/// A user's capability level inside a single organization. Values are ordered so
/// that a numeric comparison expresses "at least this much authority".
/// </summary>
public enum OrganizationRole
{
    /// <summary>Read-only access to the organization's projects and their applications.</summary>
    Member = 0,

    /// <summary>May create and manage projects, applications and resources.</summary>
    Admin = 1,

    /// <summary>Everything an Admin may do, plus managing members and deleting the organization.</summary>
    Owner = 2
}
