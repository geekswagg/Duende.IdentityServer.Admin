// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;

namespace Skoruba.Duende.IdentityServer.Admin.UI.Api.Tenancy
{
    /// <summary>
    /// Marks a controller whose routes are rewritten to sit under
    /// api/o/{organizationSlug}/p/{projectSlug} and whose data is confined to that
    /// project by the tenant query filters.
    /// </summary>
    /// <remarks>
    /// The route convention replaces the controller route rather than adding to it.
    /// Leaving the unprefixed route in place would expose an unscoped, unfiltered
    /// entry point to the same actions, which is precisely what tenancy has to prevent.
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class ProjectScopedAttribute : Attribute
    {
    }

    /// <summary>
    /// Marks a controller scoped to an organization but not to a single project,
    /// served under api/o/{organizationSlug}.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class OrganizationScopedAttribute : Attribute
    {
    }
}
