// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

namespace Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Dtos.Tenancy
{
    /// <summary>
    /// Result of creating an invitation. The raw token is returned exactly once, at
    /// creation time - only its hash is stored - so the caller must mail or display
    /// it immediately or issue a new invitation.
    /// </summary>
    public class OrganizationInvitationCreatedDto
    {
        public OrganizationInvitationDto Invitation { get; set; }

        public string Token { get; set; }
    }
}
