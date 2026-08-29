// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System.ComponentModel.DataAnnotations;

namespace Skoruba.Duende.IdentityServer.Admin.UI.Api.Dtos.Tenancy
{
    public class AcceptInvitationApiDto
    {
        [Required]
        public string Token { get; set; }
    }
}
