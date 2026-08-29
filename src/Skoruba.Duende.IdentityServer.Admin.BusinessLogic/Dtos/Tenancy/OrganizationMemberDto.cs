// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.ComponentModel.DataAnnotations;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Dtos.Tenancy
{
    public class OrganizationMemberDto
    {
        public Guid OrganizationId { get; set; }

        [Required]
        public string UserId { get; set; }

        /// <summary>
        /// Resolved from the identity store for display. Never used as an input.
        /// </summary>
        public string UserName { get; set; }

        public string Email { get; set; }

        [Required]
        public OrganizationRole Role { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
