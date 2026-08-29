// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System.Collections.Generic;
using System.Threading.Tasks;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Dtos.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Services.Interfaces
{
    /// <summary>
    /// The slice of the identity store that tenancy needs.
    /// </summary>
    /// <remarks>
    /// Memberships store only a user id, because the identity tables live in another
    /// DbContext. This keeps the tenancy service from taking a dependency on the
    /// heavily generic identity service just to turn ids into names.
    /// </remarks>
    public interface ITenantUserLookup
    {
        Task<Dictionary<string, TenantUserInfo>> GetUsersAsync(IReadOnlyCollection<string> userIds);

        /// <summary>
        /// Returns the user id for an e-mail address, or null when nobody has signed
        /// up with it yet - the case an invitation is designed to cover.
        /// </summary>
        Task<string> FindUserIdByEmailAsync(string email);
    }
}
