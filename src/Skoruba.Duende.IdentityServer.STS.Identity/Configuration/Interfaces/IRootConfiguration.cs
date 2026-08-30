// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using Skoruba.Duende.IdentityServer.Shared.Configuration.Configuration.Identity;
using Skoruba.Duende.IdentityServer.Shared.Configuration.Configuration.Branding;

namespace Skoruba.Duende.IdentityServer.STS.Identity.Configuration.Interfaces
{
    public interface IRootConfiguration
    {
        AdminConfiguration AdminConfiguration { get; }

        RegisterConfiguration RegisterConfiguration { get; }

        /// <summary>
        /// White-label settings shared with the admin UI. Null when the host has no
        /// "Branding" section, in which case the views fall back to the older
        /// AdminConfiguration values and behave exactly as before.
        /// </summary>
        BrandingConfiguration BrandingConfiguration { get; }
    }
}