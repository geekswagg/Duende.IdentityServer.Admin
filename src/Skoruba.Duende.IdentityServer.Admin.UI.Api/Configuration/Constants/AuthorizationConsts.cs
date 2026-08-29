// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

namespace Skoruba.Duende.IdentityServer.Admin.UI.Api.Configuration.Constants
{
    public class AuthorizationConsts
    {
        public const string AdministrationPolicy = "RequireAdministratorRole";

        /// <summary>
        /// Baseline policy for the multi-tenant surface: an authenticated caller
        /// holding the admin API scope. It deliberately does not require a role -
        /// which organizations and projects the caller may touch is decided per
        /// request by the tenant resolution filter and the membership rules behind
        /// it, not by a claim on the token.
        /// </summary>
        public const string TenantPolicy = "RequireTenantAccess";
    }
}