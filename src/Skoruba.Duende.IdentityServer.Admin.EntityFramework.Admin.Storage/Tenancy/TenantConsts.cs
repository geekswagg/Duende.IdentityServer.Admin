// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Tenancy;

public static class TenantConsts
{
    /// <summary>
    /// Name of the shadow column added to the IdentityServer configuration entities
    /// that a project owns. Declared as a const because EF.Property requires a
    /// compile-time constant inside query-filter expressions.
    /// </summary>
    public const string ProjectIdColumn = "ProjectId";

    /// <summary>
    /// Claim carrying the platform-operator role, i.e. staff who administer the
    /// deployment itself rather than a single tenant.
    /// </summary>
    public const string PlatformAdministratorRole = "PlatformAdministrator";

    public const int SlugMaxLength = 64;

    public const int NameMaxLength = 200;

    public const int DescriptionMaxLength = 1000;
}
