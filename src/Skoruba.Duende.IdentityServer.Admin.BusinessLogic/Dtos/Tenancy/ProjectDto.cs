// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.ComponentModel.DataAnnotations;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Dtos.Tenancy
{
    public class ProjectDto
    {
        public Guid Id { get; set; }

        public Guid OrganizationId { get; set; }

        public string OrganizationSlug { get; set; }

        /// <summary>
        /// Unique within the organization. Derived from the name when omitted.
        /// </summary>
        [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$", ErrorMessage = "Slug may contain lowercase letters, digits and single hyphens only.")]
        [StringLength(TenantConsts.SlugMaxLength, MinimumLength = 2)]
        public string Slug { get; set; }

        [Required]
        [StringLength(TenantConsts.NameMaxLength)]
        public string Name { get; set; }

        [StringLength(TenantConsts.DescriptionMaxLength)]
        public string Description { get; set; }

        [StringLength(TenantConsts.SlugMaxLength)]
        public string Environment { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Number of IdentityServer clients registered in this project.
        /// </summary>
        public int ApplicationCount { get; set; }
    }
}
