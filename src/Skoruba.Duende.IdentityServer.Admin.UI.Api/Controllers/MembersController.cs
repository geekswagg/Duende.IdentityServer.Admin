// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Dtos.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Services.Interfaces;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.Configuration;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.Configuration.Constants;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.Dtos.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.ExceptionHandling;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.UI.Api.Controllers
{
    /// <summary>
    /// Membership and invitations for one organization, served from
    /// api/o/{organizationSlug}/members.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [OrganizationScoped]
    [TypeFilter(typeof(ControllerExceptionFilterAttribute))]
    [Produces("application/json", "application/problem+json")]
    [Authorize(Policy = AuthorizationConsts.TenantPolicy)]
    public class MembersController : ControllerBase
    {
        private readonly ITenancyService _tenancyService;
        private readonly ITenantContext _tenantContext;
        private readonly AdminApiConfiguration _adminApiConfiguration;

        public MembersController(
            ITenancyService tenancyService,
            ITenantContext tenantContext,
            AdminApiConfiguration adminApiConfiguration)
        {
            _tenancyService = tenancyService;
            _tenantContext = tenantContext;
            _adminApiConfiguration = adminApiConfiguration;
        }

        private string UserId => User.GetUserId();

        private bool IsPlatformAdministrator => User.IsPlatformAdministrator(_adminApiConfiguration);

        private Guid OrganizationId => _tenantContext.OrganizationId.GetValueOrDefault();

        [HttpGet]
        public async Task<ActionResult<OrganizationMembersDto>> Get(int page = 1, int pageSize = 10)
        {
            var members = await _tenancyService.GetMembersAsync(OrganizationId, UserId, IsPlatformAdministrator, page, pageSize);

            return Ok(members);
        }

        [HttpPut]
        public async Task<IActionResult> Put([FromBody] UpdateMemberRoleApiDto request)
        {
            ArgumentNullException.ThrowIfNull(request);

            await _tenancyService.UpdateMemberRoleAsync(OrganizationId, request.UserId, request.Role, UserId, IsPlatformAdministrator);

            return Ok();
        }

        [HttpDelete("{targetUserId}")]
        public async Task<IActionResult> Delete(string targetUserId)
        {
            await _tenancyService.RemoveMemberAsync(OrganizationId, targetUserId, UserId, IsPlatformAdministrator);

            return Ok();
        }

        /// <summary>
        /// Creates an invitation. The response carries the raw token once; it is not
        /// retrievable afterwards, because only its hash is stored.
        /// </summary>
        [HttpPost("invitations")]
        public async Task<ActionResult<OrganizationInvitationCreatedDto>> CreateInvitation([FromBody] OrganizationInvitationDto invitation)
        {
            ArgumentNullException.ThrowIfNull(invitation);

            invitation.OrganizationId = OrganizationId;

            var created = await _tenancyService.CreateInvitationAsync(invitation, UserId, IsPlatformAdministrator);

            return Ok(created);
        }

        [HttpDelete("invitations/{invitationId}")]
        public async Task<IActionResult> RevokeInvitation(Guid invitationId)
        {
            await _tenancyService.RevokeInvitationAsync(OrganizationId, invitationId, UserId, IsPlatformAdministrator);

            return Ok();
        }
    }
}
