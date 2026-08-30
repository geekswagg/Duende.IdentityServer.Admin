// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Repositories.Interfaces;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Interfaces;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Extensions.Common;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Extensions.Extensions;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Repositories;

public class TenancyRepository<TDbContext>(TDbContext dbContext) : ITenancyRepository
    where TDbContext : DbContext, IAdminTenancyDbContext
{
    private readonly TDbContext _dbContext = dbContext;

    public async Task<PagedList<Organization>> GetOrganizationsForUserAsync(string userId, string search = "", int page = 1, int pageSize = 10)
    {
        // Joining through memberships is what makes this safe: a user who is not a
        // member of an organization cannot page it into view at all.
        var query = from organization in _dbContext.Organizations
                    join membership in _dbContext.OrganizationMemberships
                        on organization.Id equals membership.OrganizationId
                    where membership.UserId == userId
                    select organization;

        return await ToPagedOrganizationsAsync(query, search, page, pageSize);
    }

    public async Task<PagedList<Organization>> GetAllOrganizationsAsync(string search = "", int page = 1, int pageSize = 10)
    {
        return await ToPagedOrganizationsAsync(_dbContext.Organizations.AsQueryable(), search, page, pageSize);
    }

    private static async Task<PagedList<Organization>> ToPagedOrganizationsAsync(IQueryable<Organization> query, string search, int page, int pageSize)
    {
        pageSize = QueryableExtensions.NormalizePageSize(pageSize);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x => x.Name.Contains(search) || x.Slug.Contains(search));
        }

        var totalCount = await query.CountAsync();

        var organizations = await query
            .AsNoTracking()
            .PageBy(x => x.Name, page, pageSize, orderByDescending: false)
            .ToListAsync();

        var pagedList = new PagedList<Organization>
        {
            TotalCount = totalCount,
            PageSize = pageSize
        };

        pagedList.Data.AddRange(organizations);

        return pagedList;
    }

    public Task<Organization> GetOrganizationAsync(Guid organizationId)
    {
        return _dbContext.Organizations
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == organizationId);
    }

    public Task<Organization> GetOrganizationBySlugAsync(string slug)
    {
        return _dbContext.Organizations
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Slug == slug);
    }

    public Task<bool> OrganizationSlugExistsAsync(string slug, Guid? excludingOrganizationId = null)
    {
        return _dbContext.Organizations
            .AnyAsync(x => x.Slug == slug && (excludingOrganizationId == null || x.Id != excludingOrganizationId));
    }

    public async Task<Organization> AddOrganizationAsync(Organization organization)
    {
        organization.CreatedAt = DateTime.UtcNow;

        await _dbContext.Organizations.AddAsync(organization);
        await _dbContext.SaveChangesAsync();

        return organization;
    }

    public async Task<int> UpdateOrganizationAsync(Organization organization)
    {
        var existing = await _dbContext.Organizations.SingleOrDefaultAsync(x => x.Id == organization.Id);

        if (existing == null)
        {
            return 0;
        }

        existing.Name = organization.Name;
        existing.Description = organization.Description;
        existing.IsActive = organization.IsActive;
        existing.UpdatedAt = DateTime.UtcNow;

        return await _dbContext.SaveChangesAsync();
    }

    public async Task<int> DeleteOrganizationAsync(Guid organizationId)
    {
        var existing = await _dbContext.Organizations.SingleOrDefaultAsync(x => x.Id == organizationId);

        if (existing == null)
        {
            return 0;
        }

        // Projects, memberships and invitations cascade at the database level.
        _dbContext.Organizations.Remove(existing);

        return await _dbContext.SaveChangesAsync();
    }

    public async Task<PagedList<Project>> GetProjectsAsync(Guid organizationId, string search = "", int page = 1, int pageSize = 10)
    {
        pageSize = QueryableExtensions.NormalizePageSize(pageSize);

        var query = _dbContext.Projects.Where(x => x.OrganizationId == organizationId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x => x.Name.Contains(search) || x.Slug.Contains(search));
        }

        var totalCount = await query.CountAsync();

        var projects = await query
            .AsNoTracking()
            .PageBy(x => x.Name, page, pageSize, orderByDescending: false)
            .ToListAsync();

        var pagedList = new PagedList<Project>
        {
            TotalCount = totalCount,
            PageSize = pageSize
        };

        pagedList.Data.AddRange(projects);

        return pagedList;
    }

    public Task<Project> GetProjectAsync(Guid projectId)
    {
        return _dbContext.Projects
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == projectId);
    }

    public Task<Project> GetProjectBySlugAsync(Guid organizationId, string slug)
    {
        return _dbContext.Projects
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.OrganizationId == organizationId && x.Slug == slug);
    }

    public Task<bool> ProjectSlugExistsAsync(Guid organizationId, string slug, Guid? excludingProjectId = null)
    {
        return _dbContext.Projects
            .AnyAsync(x => x.OrganizationId == organizationId
                           && x.Slug == slug
                           && (excludingProjectId == null || x.Id != excludingProjectId));
    }

    public async Task<Project> AddProjectAsync(Project project)
    {
        project.CreatedAt = DateTime.UtcNow;

        await _dbContext.Projects.AddAsync(project);
        await _dbContext.SaveChangesAsync();

        return project;
    }

    public async Task<int> UpdateProjectAsync(Project project)
    {
        var existing = await _dbContext.Projects.SingleOrDefaultAsync(x => x.Id == project.Id);

        if (existing == null)
        {
            return 0;
        }

        existing.Name = project.Name;
        existing.Description = project.Description;
        existing.Environment = project.Environment;
        existing.IsActive = project.IsActive;
        existing.UpdatedAt = DateTime.UtcNow;

        return await _dbContext.SaveChangesAsync();
    }

    public async Task<int> DeleteProjectAsync(Guid projectId)
    {
        var existing = await _dbContext.Projects.SingleOrDefaultAsync(x => x.Id == projectId);

        if (existing == null)
        {
            return 0;
        }

        _dbContext.Projects.Remove(existing);

        return await _dbContext.SaveChangesAsync();
    }

    public async Task<PagedList<OrganizationMembership>> GetMembersAsync(Guid organizationId, int page = 1, int pageSize = 10)
    {
        pageSize = QueryableExtensions.NormalizePageSize(pageSize);

        var query = _dbContext.OrganizationMemberships.Where(x => x.OrganizationId == organizationId);

        var totalCount = await query.CountAsync();

        var members = await query
            .AsNoTracking()
            .PageBy(x => x.CreatedAt, page, pageSize, orderByDescending: false)
            .ToListAsync();

        var pagedList = new PagedList<OrganizationMembership>
        {
            TotalCount = totalCount,
            PageSize = pageSize
        };

        pagedList.Data.AddRange(members);

        return pagedList;
    }

    public Task<OrganizationMembership> GetMembershipAsync(Guid organizationId, string userId)
    {
        return _dbContext.OrganizationMemberships
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.OrganizationId == organizationId && x.UserId == userId);
    }

    public Task<List<OrganizationMembership>> GetMembershipsForUserAsync(string userId)
    {
        return _dbContext.OrganizationMemberships
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .ToListAsync();
    }

    public async Task<OrganizationMembership> AddMemberAsync(OrganizationMembership membership)
    {
        membership.CreatedAt = DateTime.UtcNow;

        await _dbContext.OrganizationMemberships.AddAsync(membership);
        await _dbContext.SaveChangesAsync();

        return membership;
    }

    public async Task<int> UpdateMemberRoleAsync(Guid organizationId, string userId, OrganizationRole role)
    {
        var existing = await _dbContext.OrganizationMemberships
            .SingleOrDefaultAsync(x => x.OrganizationId == organizationId && x.UserId == userId);

        if (existing == null)
        {
            return 0;
        }

        existing.Role = role;
        existing.UpdatedAt = DateTime.UtcNow;

        return await _dbContext.SaveChangesAsync();
    }

    public async Task<int> RemoveMemberAsync(Guid organizationId, string userId)
    {
        var existing = await _dbContext.OrganizationMemberships
            .SingleOrDefaultAsync(x => x.OrganizationId == organizationId && x.UserId == userId);

        if (existing == null)
        {
            return 0;
        }

        _dbContext.OrganizationMemberships.Remove(existing);

        return await _dbContext.SaveChangesAsync();
    }

    public Task<int> CountOwnersAsync(Guid organizationId)
    {
        return _dbContext.OrganizationMemberships
            .CountAsync(x => x.OrganizationId == organizationId && x.Role == OrganizationRole.Owner);
    }

    public Task<List<OrganizationInvitation>> GetInvitationsAsync(Guid organizationId)
    {
        return _dbContext.OrganizationInvitations
            .AsNoTracking()
            .Where(x => x.OrganizationId == organizationId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();
    }

    public Task<OrganizationInvitation> GetInvitationByTokenHashAsync(string tokenHash)
    {
        return _dbContext.OrganizationInvitations
            .SingleOrDefaultAsync(x => x.TokenHash == tokenHash);
    }

    public async Task<OrganizationInvitation> AddInvitationAsync(OrganizationInvitation invitation)
    {
        invitation.CreatedAt = DateTime.UtcNow;

        await _dbContext.OrganizationInvitations.AddAsync(invitation);
        await _dbContext.SaveChangesAsync();

        return invitation;
    }

    public async Task<int> UpdateInvitationAsync(OrganizationInvitation invitation)
    {
        _dbContext.OrganizationInvitations.Update(invitation);

        return await _dbContext.SaveChangesAsync();
    }
}
