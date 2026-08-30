// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Extensions.Common;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Repositories.Interfaces;

/// <summary>
/// Persistence for organizations, projects and organization membership.
/// </summary>
/// <remarks>
/// Every read that a tenant user can reach takes the acting user id and filters on
/// membership in the database rather than in memory, so an unauthorized identifier
/// simply returns nothing instead of relying on a caller to check afterwards.
/// </remarks>
public interface ITenancyRepository
{
    Task<PagedList<Organization>> GetOrganizationsForUserAsync(string userId, string search = "", int page = 1, int pageSize = 10);

    Task<PagedList<Organization>> GetAllOrganizationsAsync(string search = "", int page = 1, int pageSize = 10);

    Task<Organization> GetOrganizationAsync(Guid organizationId);

    Task<Organization> GetOrganizationBySlugAsync(string slug);

    Task<bool> OrganizationSlugExistsAsync(string slug, Guid? excludingOrganizationId = null);

    Task<Organization> AddOrganizationAsync(Organization organization);

    Task<int> UpdateOrganizationAsync(Organization organization);

    Task<int> DeleteOrganizationAsync(Guid organizationId);

    Task<PagedList<Project>> GetProjectsAsync(Guid organizationId, string search = "", int page = 1, int pageSize = 10);

    Task<Project> GetProjectAsync(Guid projectId);

    Task<Project> GetProjectBySlugAsync(Guid organizationId, string slug);

    Task<bool> ProjectSlugExistsAsync(Guid organizationId, string slug, Guid? excludingProjectId = null);

    Task<Project> AddProjectAsync(Project project);

    Task<int> UpdateProjectAsync(Project project);

    Task<int> DeleteProjectAsync(Guid projectId);

    Task<PagedList<OrganizationMembership>> GetMembersAsync(Guid organizationId, int page = 1, int pageSize = 10);

    Task<OrganizationMembership> GetMembershipAsync(Guid organizationId, string userId);

    Task<List<OrganizationMembership>> GetMembershipsForUserAsync(string userId);

    Task<OrganizationMembership> AddMemberAsync(OrganizationMembership membership);

    Task<int> UpdateMemberRoleAsync(Guid organizationId, string userId, OrganizationRole role);

    Task<int> RemoveMemberAsync(Guid organizationId, string userId);

    /// <summary>
    /// Number of members holding <see cref="OrganizationRole.Owner"/>. Used to refuse
    /// the demotion or removal that would leave an organization with no owner.
    /// </summary>
    Task<int> CountOwnersAsync(Guid organizationId);

    Task<List<OrganizationInvitation>> GetInvitationsAsync(Guid organizationId);

    Task<OrganizationInvitation> GetInvitationByTokenHashAsync(string tokenHash);

    Task<OrganizationInvitation> AddInvitationAsync(OrganizationInvitation invitation);

    Task<int> UpdateInvitationAsync(OrganizationInvitation invitation);
}
