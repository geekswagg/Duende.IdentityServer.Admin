// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Dtos.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Services.Interfaces;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.Configuration;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.Configuration.Constants;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.Dtos.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.ExceptionHandling;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.UI.Api.Controllers
{
    /// <summary>
    /// Organizations the signed-in user belongs to, and the entry point for creating
    /// new ones.
    /// </summary>
    /// <remarks>
    /// Not tenant-scoped: this is the screen a user lands on before they have chosen
    /// an organization. Every read is filtered by membership in the service layer.
    /// </remarks>
    [Route("api/[controller]")]
    [ApiController]
    [TypeFilter(typeof(ControllerExceptionFilterAttribute))]
    [Produces("application/json", "application/problem+json")]
    [Authorize(Policy = AuthorizationConsts.TenantPolicy)]
    public class OrganizationsController : ControllerBase
    {
        private readonly ITenancyService _tenancyService;
        private readonly AdminApiConfiguration _adminApiConfiguration;

        public OrganizationsController(ITenancyService tenancyService, AdminApiConfiguration adminApiConfiguration)
        {
            _tenancyService = tenancyService;
            _adminApiConfiguration = adminApiConfiguration;
        }

        private string UserId => User.GetUserId();

        private bool IsPlatformAdministrator => User.IsPlatformAdministrator(_adminApiConfiguration);

        [HttpGet]
        public async Task<ActionResult<OrganizationsDto>> Get(string search, int page = 1, int pageSize = 10)
        {
            var organizations = await _tenancyService.GetOrganizationsAsync(UserId, IsPlatformAdministrator, search, page, pageSize);

            return Ok(organizations);
        }

        [HttpGet("{organizationSlug}")]
        public async Task<ActionResult<OrganizationDto>> Get(string organizationSlug)
        {
            var organization = await _tenancyService.GetOrganizationAsync(organizationSlug, UserId, IsPlatformAdministrator);

            if (organization == null)
            {
                return NotFound();
            }

            return Ok(organization);
        }

        [HttpPost]
        public async Task<ActionResult<OrganizationDto>> Post([FromBody] OrganizationDto organization)
        {
            var created = await _tenancyService.CreateOrganizationAsync(organization, UserId);

            return CreatedAtAction(nameof(Get), new { organizationSlug = created.Slug }, created);
        }

        [HttpPut]
        public async Task<IActionResult> Put([FromBody] OrganizationDto organization)
        {
            await _tenancyService.UpdateOrganizationAsync(organization, UserId, IsPlatformAdministrator);

            return Ok();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _tenancyService.DeleteOrganizationAsync(id, UserId, IsPlatformAdministrator);

            return Ok();
        }

        /// <summary>
        /// Redeems an invitation token. Open to any signed-in user, since the whole
        /// point is that they are not a member yet.
        /// </summary>
        [HttpPost("accept-invitation")]
        public async Task<ActionResult<OrganizationDto>> AcceptInvitation([FromBody] AcceptInvitationApiDto request)
        {
            var organization = await _tenancyService.AcceptInvitationAsync(request?.Token, UserId, User.GetEmail());

            return Ok(organization);
        }
    }
}
