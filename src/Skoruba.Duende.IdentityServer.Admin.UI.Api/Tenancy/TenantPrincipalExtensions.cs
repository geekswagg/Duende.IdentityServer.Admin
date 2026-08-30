// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System.Linq;
using System.Security.Claims;
using IdentityModel;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.Configuration;

namespace Skoruba.Duende.IdentityServer.Admin.UI.Api.Tenancy
{
    public static class TenantPrincipalExtensions
    {
        /// <summary>
        /// The stable identifier a membership row points at. Prefers the OIDC subject
        /// and falls back to the framework claim for cookie-authenticated callers.
        /// </summary>
        public static string GetUserId(this ClaimsPrincipal principal)
        {
            return principal?.FindFirst(JwtClaimTypes.Subject)?.Value
                   ?? principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        /// <summary>
        /// Whether the caller administers the deployment itself. Deliberately the same
        /// role the product already used for its single global administrator, so
        /// existing operators keep their access after tenancy is switched on.
        /// </summary>
        public static bool IsPlatformAdministrator(this ClaimsPrincipal principal, AdminApiConfiguration adminApiConfiguration)
        {
            if (principal == null || string.IsNullOrEmpty(adminApiConfiguration?.AdministrationRole))
            {
                return false;
            }

            var role = adminApiConfiguration.AdministrationRole;

            return principal.Claims.Any(c =>
                (c.Type == JwtClaimTypes.Role || c.Type == $"client_{JwtClaimTypes.Role}" || c.Type == ClaimTypes.Role)
                && c.Value == role);
        }

        public static string GetEmail(this ClaimsPrincipal principal)
        {
            return principal?.FindFirst(JwtClaimTypes.Email)?.Value
                   ?? principal?.FindFirst(ClaimTypes.Email)?.Value;
        }
    }
}
