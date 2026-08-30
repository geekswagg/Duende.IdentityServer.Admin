// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Threading.Tasks;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Dtos.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Services.Interfaces
{
    /// <summary>
    /// Organization and project lifecycle, plus the membership rules that decide who
    /// may do what inside a tenant.
    /// </summary>
    /// <remarks>
    /// Every method takes the acting user explicitly instead of reading an ambient
    /// principal, so the authorization decision is visible in the signature and can
    /// be tested without a request in flight.
    /// </remarks>
    public interface ITenancyService
    {
        Task<OrganizationsDto> GetOrganizationsAsync(string userId, bool isPlatformAdministrator, string search = "", int page = 1, int pageSize = 10);

        /// <summary>
        /// Returns the organization only if the user may see it, otherwise null so the
        /// caller can answer 404 without disclosing that it exists.
        /// </summary>
        Task<OrganizationDto> GetOrganizationAsync(string organizationSlug, string userId, bool isPlatformAdministrator);

        /// <summary>
        /// Creates an organization and makes the creator its first owner in a single
        /// unit of work, so an organization can never exist with nobody able to manage it.
        /// </summary>
        Task<OrganizationDto> CreateOrganizationAsync(OrganizationDto organization, string userId);

        Task<int> UpdateOrganizationAsync(OrganizationDto organization, string userId, bool isPlatformAdministrator);

        Task<int> DeleteOrganizationAsync(Guid organizationId, string userId, bool isPlatformAdministrator);

        Task<ProjectsDto> GetProjectsAsync(Guid organizationId, string userId, bool isPlatformAdministrator, string search = "", int page = 1, int pageSize = 10);

        Task<ProjectDto> GetProjectAsync(Guid organizationId, string projectSlug, string userId, bool isPlatformAdministrator);

        Task<ProjectDto> CreateProjectAsync(ProjectDto project, string userId, bool isPlatformAdministrator);

        Task<int> UpdateProjectAsync(ProjectDto project, string userId, bool isPlatformAdministrator);

        Task<int> DeleteProjectAsync(Guid organizationId, Guid projectId, string userId, bool isPlatformAdministrator);

        Task<OrganizationMembersDto> GetMembersAsync(Guid organizationId, string userId, bool isPlatformAdministrator, int page = 1, int pageSize = 10);

        Task<int> UpdateMemberRoleAsync(Guid organizationId, string targetUserId, OrganizationRole role, string userId, bool isPlatformAdministrator);

        Task<int> RemoveMemberAsync(Guid organizationId, string targetUserId, string userId, bool isPlatformAdministrator);

        Task<OrganizationInvitationCreatedDto> CreateInvitationAsync(OrganizationInvitationDto invitation, string userId, bool isPlatformAdministrator);

        Task<int> RevokeInvitationAsync(Guid organizationId, Guid invitationId, string userId, bool isPlatformAdministrator);

        /// <summary>
        /// Redeems an invitation token for the signed-in user, creating the membership.
        /// </summary>
        Task<OrganizationDto> AcceptInvitationAsync(string token, string userId, string userEmail);

        /// <summary>
        /// Resolves the /o/{org}/p/{project} route to concrete ids and the acting
        /// role. Returns null when either segment does not exist or the user is not
        /// entitled to it - the caller turns that into a 404.
        /// </summary>
        Task<TenantResolutionResult> ResolveAsync(string organizationSlug, string projectSlug, string userId, bool isPlatformAdministrator);
    }

    /// <summary>
    /// Outcome of resolving a tenant route.
    /// </summary>
    public class TenantResolutionResult
    {
        public Guid OrganizationId { get; set; }

        public string OrganizationSlug { get; set; }

        public Guid? ProjectId { get; set; }

        public string ProjectSlug { get; set; }

        /// <summary>
        /// Null when a platform operator is acting on a tenant they do not belong to.
        /// </summary>
        public OrganizationRole? Role { get; set; }
    }
}
