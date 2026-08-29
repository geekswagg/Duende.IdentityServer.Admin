// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.ComponentModel.DataAnnotations;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Dtos.Tenancy
{
    public class OrganizationDto
    {
        public Guid Id { get; set; }

        /// <summary>
        /// Left empty on create and derived from the name; supplying it explicitly
        /// pins the URL segment. Ignored on update, because changing it would break
        /// every bookmark and every stored deep link into the organization.
        /// </summary>
        [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$", ErrorMessage = "Slug may contain lowercase letters, digits and single hyphens only.")]
        [StringLength(TenantConsts.SlugMaxLength, MinimumLength = 2)]
        public string Slug { get; set; }

        [Required]
        [StringLength(TenantConsts.NameMaxLength)]
        public string Name { get; set; }

        [StringLength(TenantConsts.DescriptionMaxLength)]
        public string Description { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Role the requesting user holds here. Null for a platform operator who is
        /// not actually a member. Drives which controls the UI renders.
        /// </summary>
        public OrganizationRole? CurrentUserRole { get; set; }

        public int ProjectCount { get; set; }

        public int MemberCount { get; set; }
    }
}
