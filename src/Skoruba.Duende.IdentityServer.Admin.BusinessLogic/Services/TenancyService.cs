// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Dtos.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Helpers;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Services.Interfaces;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Shared.ExceptionHandling;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Repositories.Interfaces;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Repositories.Interfaces;

namespace Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Services
{
    public class TenancyService : ITenancyService
    {
        private const int InvitationValidityDays = 14;

        private readonly ITenancyRepository _tenancyRepository;
        private readonly IProjectResourceRepository _projectResourceRepository;
        private readonly ITenantUserLookup _userLookup;

        public TenancyService(
            ITenancyRepository tenancyRepository,
            IProjectResourceRepository projectResourceRepository,
            ITenantUserLookup userLookup)
        {
            _tenancyRepository = tenancyRepository;
            _projectResourceRepository = projectResourceRepository;
            _userLookup = userLookup;
        }

        public async Task<OrganizationsDto> GetOrganizationsAsync(string userId, bool isPlatformAdministrator, string search = "", int page = 1, int pageSize = 10)
        {
            var organizations = isPlatformAdministrator
                ? await _tenancyRepository.GetAllOrganizationsAsync(search, page, pageSize)
                : await _tenancyRepository.GetOrganizationsForUserAsync(userId, search, page, pageSize);

            // One lookup for the caller's roles across every organization on the page,
            // rather than a membership query per row.
            var memberships = (await _tenancyRepository.GetMembershipsForUserAsync(userId))
                .ToDictionary(x => x.OrganizationId, x => x.Role);

            var result = new OrganizationsDto
            {
                TotalCount = organizations.TotalCount,
                PageSize = organizations.PageSize
            };

            foreach (var organization in organizations.Data)
            {
                var dto = ToDto(organization);
                dto.CurrentUserRole = memberships.TryGetValue(organization.Id, out var role) ? role : null;
                result.Organizations.Add(dto);
            }

            return result;
        }

        public async Task<OrganizationDto> GetOrganizationAsync(string organizationSlug, string userId, bool isPlatformAdministrator)
        {
            var organization = await _tenancyRepository.GetOrganizationBySlugAsync(organizationSlug);

            if (organization == null)
            {
                return null;
            }

            var membership = await _tenancyRepository.GetMembershipAsync(organization.Id, userId);

            if (membership == null && !isPlatformAdministrator)
            {
                // Same answer as "does not exist", so membership cannot be probed.
                return null;
            }

            var dto = ToDto(organization);
            dto.CurrentUserRole = membership?.Role;

            var projects = await _tenancyRepository.GetProjectsAsync(organization.Id, page: 1, pageSize: 1);
            var members = await _tenancyRepository.GetMembersAsync(organization.Id, page: 1, pageSize: 1);

            dto.ProjectCount = projects.TotalCount;
            dto.MemberCount = members.TotalCount;

            return dto;
        }

        public async Task<OrganizationDto> CreateOrganizationAsync(OrganizationDto organization, string userId)
        {
            ArgumentNullException.ThrowIfNull(organization);

            var slug = await ResolveOrganizationSlugAsync(organization);

            var entity = new Organization
            {
                Id = Guid.NewGuid(),
                Slug = slug,
                Name = organization.Name,
                Description = organization.Description,
                IsActive = true,
                CreatedByUserId = userId,
                // Seeding the first owner alongside the organization means the two rows
                // are written in one SaveChanges, so a failure cannot leave an
                // organization that nobody is able to administer.
                Members =
                {
                    new OrganizationMembership
                    {
                        Id = Guid.NewGuid(),
                        UserId = userId,
                        Role = OrganizationRole.Owner,
                        CreatedByUserId = userId,
                        CreatedAt = DateTime.UtcNow
                    }
                }
            };

            await _tenancyRepository.AddOrganizationAsync(entity);

            var dto = ToDto(entity);
            dto.CurrentUserRole = OrganizationRole.Owner;
            dto.MemberCount = 1;

            return dto;
        }

        public async Task<int> UpdateOrganizationAsync(OrganizationDto organization, string userId, bool isPlatformAdministrator)
        {
            ArgumentNullException.ThrowIfNull(organization);

            await RequireRoleAsync(organization.Id, userId, isPlatformAdministrator, OrganizationRole.Admin);

            var entity = await _tenancyRepository.GetOrganizationAsync(organization.Id);

            if (entity == null)
            {
                throw new UserFriendlyErrorPageException($"Organization {organization.Id} does not exist.");
            }

            // Slug is intentionally not updated: it is the address of every project
            // and application underneath, and renaming it would break stored links.
            entity.Name = organization.Name;
            entity.Description = organization.Description;
            entity.IsActive = organization.IsActive;

            return await _tenancyRepository.UpdateOrganizationAsync(entity);
        }

        public async Task<int> DeleteOrganizationAsync(Guid organizationId, string userId, bool isPlatformAdministrator)
        {
            await RequireRoleAsync(organizationId, userId, isPlatformAdministrator, OrganizationRole.Owner);

            var projects = await _tenancyRepository.GetProjectsAsync(organizationId, page: 1, pageSize: 1);

            if (projects.TotalCount > 0)
            {
                throw new UserFriendlyViewException(
                    "Delete the projects in this organization before deleting the organization itself.",
                    nameof(organizationId),
                    organizationId);
            }

            return await _tenancyRepository.DeleteOrganizationAsync(organizationId);
        }

        public async Task<ProjectsDto> GetProjectsAsync(Guid organizationId, string userId, bool isPlatformAdministrator, string search = "", int page = 1, int pageSize = 10)
        {
            await RequireRoleAsync(organizationId, userId, isPlatformAdministrator, OrganizationRole.Member);

            var projects = await _tenancyRepository.GetProjectsAsync(organizationId, search, page, pageSize);

            var applicationCounts = await _projectResourceRepository.CountClientsByProjectAsync(
                projects.Data.Select(x => x.Id).ToList());

            var result = new ProjectsDto
            {
                TotalCount = projects.TotalCount,
                PageSize = projects.PageSize
            };

            foreach (var project in projects.Data)
            {
                var dto = ToDto(project);
                dto.ApplicationCount = applicationCounts.TryGetValue(project.Id, out var count) ? count : 0;
                result.Projects.Add(dto);
            }

            return result;
        }

        public async Task<ProjectDto> GetProjectAsync(Guid organizationId, string projectSlug, string userId, bool isPlatformAdministrator)
        {
            await RequireRoleAsync(organizationId, userId, isPlatformAdministrator, OrganizationRole.Member);

            var project = await _tenancyRepository.GetProjectBySlugAsync(organizationId, projectSlug);

            if (project == null)
            {
                return null;
            }

            var dto = ToDto(project);

            var counts = await _projectResourceRepository.CountClientsByProjectAsync(new[] { project.Id });
            dto.ApplicationCount = counts.TryGetValue(project.Id, out var count) ? count : 0;

            return dto;
        }

        public async Task<ProjectDto> CreateProjectAsync(ProjectDto project, string userId, bool isPlatformAdministrator)
        {
            ArgumentNullException.ThrowIfNull(project);

            await RequireRoleAsync(project.OrganizationId, userId, isPlatformAdministrator, OrganizationRole.Admin);

            var slug = await ResolveProjectSlugAsync(project);

            var entity = new Project
            {
                Id = Guid.NewGuid(),
                OrganizationId = project.OrganizationId,
                Slug = slug,
                Name = project.Name,
                Description = project.Description,
                Environment = project.Environment,
                IsActive = true,
                CreatedByUserId = userId
            };

            await _tenancyRepository.AddProjectAsync(entity);

            return ToDto(entity);
        }

        public async Task<int> UpdateProjectAsync(ProjectDto project, string userId, bool isPlatformAdministrator)
        {
            ArgumentNullException.ThrowIfNull(project);

            await RequireRoleAsync(project.OrganizationId, userId, isPlatformAdministrator, OrganizationRole.Admin);

            var entity = await _tenancyRepository.GetProjectAsync(project.Id);

            if (entity == null || entity.OrganizationId != project.OrganizationId)
            {
                throw new UserFriendlyErrorPageException($"Project {project.Id} does not exist in this organization.");
            }

            entity.Name = project.Name;
            entity.Description = project.Description;
            entity.Environment = project.Environment;
            entity.IsActive = project.IsActive;

            return await _tenancyRepository.UpdateProjectAsync(entity);
        }

        public async Task<int> DeleteProjectAsync(Guid organizationId, Guid projectId, string userId, bool isPlatformAdministrator)
        {
            await RequireRoleAsync(organizationId, userId, isPlatformAdministrator, OrganizationRole.Admin);

            var entity = await _tenancyRepository.GetProjectAsync(projectId);

            if (entity == null || entity.OrganizationId != organizationId)
            {
                throw new UserFriendlyErrorPageException($"Project {projectId} does not exist in this organization.");
            }

            // Refuse rather than cascade: the clients in a project may be issuing
            // tokens to live traffic, and deleting them is not something to infer
            // from a request to tidy up a workspace.
            if (await _projectResourceRepository.HasResourcesAsync(projectId))
            {
                throw new UserFriendlyViewException(
                    "This project still contains applications or resources. Remove them before deleting the project.",
                    nameof(projectId),
                    projectId);
            }

            return await _tenancyRepository.DeleteProjectAsync(projectId);
        }

        public async Task<OrganizationMembersDto> GetMembersAsync(Guid organizationId, string userId, bool isPlatformAdministrator, int page = 1, int pageSize = 10)
        {
            await RequireRoleAsync(organizationId, userId, isPlatformAdministrator, OrganizationRole.Member);

            var members = await _tenancyRepository.GetMembersAsync(organizationId, page, pageSize);

            var users = await _userLookup.GetUsersAsync(members.Data.Select(x => x.UserId).ToList());

            var result = new OrganizationMembersDto
            {
                TotalCount = members.TotalCount,
                PageSize = members.PageSize
            };

            foreach (var member in members.Data)
            {
                users.TryGetValue(member.UserId, out var user);

                result.Members.Add(new OrganizationMemberDto
                {
                    OrganizationId = member.OrganizationId,
                    UserId = member.UserId,
                    UserName = user?.UserName,
                    Email = user?.Email,
                    Role = member.Role,
                    CreatedAt = member.CreatedAt
                });
            }

            return result;
        }

        public async Task<int> UpdateMemberRoleAsync(Guid organizationId, string targetUserId, OrganizationRole role, string userId, bool isPlatformAdministrator)
        {
            await RequireRoleAsync(organizationId, userId, isPlatformAdministrator, OrganizationRole.Owner);

            var membership = await _tenancyRepository.GetMembershipAsync(organizationId, targetUserId);

            if (membership == null)
            {
                throw new UserFriendlyErrorPageException("That user is not a member of this organization.");
            }

            await GuardLastOwnerAsync(organizationId, membership, role);

            return await _tenancyRepository.UpdateMemberRoleAsync(organizationId, targetUserId, role);
        }

        public async Task<int> RemoveMemberAsync(Guid organizationId, string targetUserId, string userId, bool isPlatformAdministrator)
        {
            await RequireRoleAsync(organizationId, userId, isPlatformAdministrator, OrganizationRole.Owner);

            var membership = await _tenancyRepository.GetMembershipAsync(organizationId, targetUserId);

            if (membership == null)
            {
                return 0;
            }

            await GuardLastOwnerAsync(organizationId, membership, newRole: null);

            return await _tenancyRepository.RemoveMemberAsync(organizationId, targetUserId);
        }

        public async Task<OrganizationInvitationCreatedDto> CreateInvitationAsync(OrganizationInvitationDto invitation, string userId, bool isPlatformAdministrator)
        {
            ArgumentNullException.ThrowIfNull(invitation);

            // Handing out ownership is itself an owner-level act, so inviting an Owner
            // needs more than the Admin role that other invitations require.
            var requiredRole = invitation.Role == OrganizationRole.Owner
                ? OrganizationRole.Owner
                : OrganizationRole.Admin;

            await RequireRoleAsync(invitation.OrganizationId, userId, isPlatformAdministrator, requiredRole);

            var existingUserId = await _userLookup.FindUserIdByEmailAsync(invitation.Email);

            if (existingUserId != null)
            {
                var existingMembership = await _tenancyRepository.GetMembershipAsync(invitation.OrganizationId, existingUserId);

                if (existingMembership != null)
                {
                    throw new UserFriendlyViewException(
                        "That user is already a member of this organization.",
                        nameof(invitation.Email),
                        invitation);
                }
            }

            var token = GenerateInvitationToken();

            var entity = new OrganizationInvitation
            {
                Id = Guid.NewGuid(),
                OrganizationId = invitation.OrganizationId,
                Email = invitation.Email.Trim(),
                Role = invitation.Role,
                TokenHash = HashInvitationToken(token),
                Status = InvitationStatus.Pending,
                ExpiresAt = DateTime.UtcNow.AddDays(InvitationValidityDays),
                InvitedByUserId = userId
            };

            await _tenancyRepository.AddInvitationAsync(entity);

            return new OrganizationInvitationCreatedDto
            {
                Invitation = ToDto(entity),
                Token = token
            };
        }

        public async Task<int> RevokeInvitationAsync(Guid organizationId, Guid invitationId, string userId, bool isPlatformAdministrator)
        {
            await RequireRoleAsync(organizationId, userId, isPlatformAdministrator, OrganizationRole.Admin);

            var invitations = await _tenancyRepository.GetInvitationsAsync(organizationId);
            var invitation = invitations.SingleOrDefault(x => x.Id == invitationId);

            if (invitation == null)
            {
                return 0;
            }

            if (invitation.Status != InvitationStatus.Pending)
            {
                return 0;
            }

            invitation.Status = InvitationStatus.Revoked;

            return await _tenancyRepository.UpdateInvitationAsync(invitation);
        }

        public async Task<OrganizationDto> AcceptInvitationAsync(string token, string userId, string userEmail)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new UserFriendlyErrorPageException("This invitation link is not valid.");
            }

            var invitation = await _tenancyRepository.GetInvitationByTokenHashAsync(HashInvitationToken(token));

            // One message for every failure mode below, so a wrong token cannot be
            // distinguished from an expired or already-used one.
            const string invalid = "This invitation is no longer valid. Ask an organization owner to send a new one.";

            if (invitation == null || invitation.Status != InvitationStatus.Pending)
            {
                throw new UserFriendlyErrorPageException(invalid);
            }

            if (invitation.ExpiresAt <= DateTime.UtcNow)
            {
                invitation.Status = InvitationStatus.Expired;
                await _tenancyRepository.UpdateInvitationAsync(invitation);

                throw new UserFriendlyErrorPageException(invalid);
            }

            // The invitation names an address, not an account: redeeming it from a
            // different account would let a forwarded link move access to someone else.
            if (!string.Equals(invitation.Email, userEmail, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyErrorPageException(invalid);
            }

            var existing = await _tenancyRepository.GetMembershipAsync(invitation.OrganizationId, userId);

            if (existing == null)
            {
                await _tenancyRepository.AddMemberAsync(new OrganizationMembership
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = invitation.OrganizationId,
                    UserId = userId,
                    Role = invitation.Role,
                    CreatedByUserId = invitation.InvitedByUserId
                });
            }

            invitation.Status = InvitationStatus.Accepted;
            invitation.AcceptedAt = DateTime.UtcNow;
            invitation.AcceptedByUserId = userId;

            await _tenancyRepository.UpdateInvitationAsync(invitation);

            var organization = await _tenancyRepository.GetOrganizationAsync(invitation.OrganizationId);

            var dto = ToDto(organization);
            dto.CurrentUserRole = invitation.Role;

            return dto;
        }

        public async Task<TenantResolutionResult> ResolveAsync(string organizationSlug, string projectSlug, string userId, bool isPlatformAdministrator)
        {
            if (string.IsNullOrWhiteSpace(organizationSlug))
            {
                return null;
            }

            var organization = await _tenancyRepository.GetOrganizationBySlugAsync(organizationSlug);

            if (organization == null || !organization.IsActive)
            {
                return null;
            }

            var membership = await _tenancyRepository.GetMembershipAsync(organization.Id, userId);

            if (membership == null && !isPlatformAdministrator)
            {
                return null;
            }

            var result = new TenantResolutionResult
            {
                OrganizationId = organization.Id,
                OrganizationSlug = organization.Slug,
                Role = membership?.Role
            };

            if (string.IsNullOrWhiteSpace(projectSlug))
            {
                return result;
            }

            var project = await _tenancyRepository.GetProjectBySlugAsync(organization.Id, projectSlug);

            if (project == null || !project.IsActive)
            {
                return null;
            }

            result.ProjectId = project.Id;
            result.ProjectSlug = project.Slug;

            return result;
        }

        /// <summary>
        /// Throws unless the caller holds at least <paramref name="minimumRole"/>.
        /// Platform operators bypass the check entirely.
        /// </summary>
        private async Task RequireRoleAsync(Guid organizationId, string userId, bool isPlatformAdministrator, OrganizationRole minimumRole)
        {
            if (isPlatformAdministrator)
            {
                return;
            }

            var membership = await _tenancyRepository.GetMembershipAsync(organizationId, userId);

            if (membership == null || membership.Role < minimumRole)
            {
                throw new TenantAccessDeniedException($"This action requires the {minimumRole} role in the organization.");
            }
        }

        /// <summary>
        /// Refuses a change that would leave the organization with no owner, which
        /// would make it permanently unmanageable by its own members.
        /// </summary>
        private async Task GuardLastOwnerAsync(Guid organizationId, OrganizationMembership membership, OrganizationRole? newRole)
        {
            if (membership.Role != OrganizationRole.Owner || newRole == OrganizationRole.Owner)
            {
                return;
            }

            var owners = await _tenancyRepository.CountOwnersAsync(organizationId);

            if (owners <= 1)
            {
                throw new UserFriendlyViewException(
                    "An organization must always have at least one owner. Promote another member first.",
                    nameof(membership.UserId),
                    membership.UserId);
            }
        }

        private async Task<string> ResolveOrganizationSlugAsync(OrganizationDto organization)
        {
            if (!string.IsNullOrWhiteSpace(organization.Slug))
            {
                if (await _tenancyRepository.OrganizationSlugExistsAsync(organization.Slug))
                {
                    throw new UserFriendlyViewException(
                        $"The identifier '{organization.Slug}' is already taken.",
                        nameof(organization.Slug),
                        organization);
                }

                return organization.Slug;
            }

            var slug = SlugHelper.Slugify(organization.Name, TenantConsts.SlugMaxLength);

            if (string.IsNullOrEmpty(slug))
            {
                throw new UserFriendlyViewException(
                    "An identifier could not be derived from this name. Provide one explicitly.",
                    nameof(organization.Slug),
                    organization);
            }

            // A derived slug was not chosen by the user, so a collision is resolved
            // silently instead of being reported as their mistake.
            if (await _tenancyRepository.OrganizationSlugExistsAsync(slug))
            {
                slug = SlugHelper.WithRandomSuffix(slug, TenantConsts.SlugMaxLength);
            }

            return slug;
        }

        private async Task<string> ResolveProjectSlugAsync(ProjectDto project)
        {
            if (!string.IsNullOrWhiteSpace(project.Slug))
            {
                if (await _tenancyRepository.ProjectSlugExistsAsync(project.OrganizationId, project.Slug))
                {
                    throw new UserFriendlyViewException(
                        $"The identifier '{project.Slug}' is already used by another project in this organization.",
                        nameof(project.Slug),
                        project);
                }

                return project.Slug;
            }

            var slug = SlugHelper.Slugify(project.Name, TenantConsts.SlugMaxLength);

            if (string.IsNullOrEmpty(slug))
            {
                throw new UserFriendlyViewException(
                    "An identifier could not be derived from this name. Provide one explicitly.",
                    nameof(project.Slug),
                    project);
            }

            if (await _tenancyRepository.ProjectSlugExistsAsync(project.OrganizationId, slug))
            {
                slug = SlugHelper.WithRandomSuffix(slug, TenantConsts.SlugMaxLength);
            }

            return slug;
        }

        /// <summary>
        /// 256 bits of cryptographic randomness, base64url encoded so it survives a
        /// round trip through a query string.
        /// </summary>
        private static string GenerateInvitationToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(32);

            return Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        private static string HashInvitationToken(string token)
        {
            var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token));

            return Convert.ToHexString(hash);
        }

        private static OrganizationDto ToDto(Organization entity) => new()
        {
            Id = entity.Id,
            Slug = entity.Slug,
            Name = entity.Name,
            Description = entity.Description,
            IsActive = entity.IsActive,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };

        private static ProjectDto ToDto(Project entity) => new()
        {
            Id = entity.Id,
            OrganizationId = entity.OrganizationId,
            Slug = entity.Slug,
            Name = entity.Name,
            Description = entity.Description,
            Environment = entity.Environment,
            IsActive = entity.IsActive,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };

        private static OrganizationInvitationDto ToDto(OrganizationInvitation entity) => new()
        {
            Id = entity.Id,
            OrganizationId = entity.OrganizationId,
            Email = entity.Email,
            Role = entity.Role,
            Status = entity.Status,
            ExpiresAt = entity.ExpiresAt,
            CreatedAt = entity.CreatedAt,
            AcceptedAt = entity.AcceptedAt
        };
    }
}
