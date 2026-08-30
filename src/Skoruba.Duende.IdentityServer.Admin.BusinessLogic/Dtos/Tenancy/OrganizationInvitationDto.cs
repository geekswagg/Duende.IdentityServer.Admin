// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.ComponentModel.DataAnnotations;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Dtos.Tenancy
{
    public class OrganizationInvitationDto
    {
        public Guid Id { get; set; }

        public Guid OrganizationId { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; }

        [Required]
        public OrganizationRole Role { get; set; }

        public InvitationStatus Status { get; set; }

        public DateTime ExpiresAt { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? AcceptedAt { get; set; }
    }
}
