// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System.ComponentModel.DataAnnotations;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.UI.Api.Dtos.Tenancy
{
    public class UpdateMemberRoleApiDto
    {
        [Required]
        public string UserId { get; set; }

        [Required]
        public OrganizationRole Role { get; set; }
    }
}
