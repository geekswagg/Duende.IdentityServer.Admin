// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

namespace Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Dtos.Tenancy
{
    /// <summary>
    /// Display details for a member, read from the identity store.
    /// </summary>
    public class TenantUserInfo
    {
        public string UserId { get; set; }

        public string UserName { get; set; }

        public string Email { get; set; }
    }
}
