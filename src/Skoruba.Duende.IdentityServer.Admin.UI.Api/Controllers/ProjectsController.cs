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
using Skoruba.Duende.IdentityServer.Admin.UI.Api.ExceptionHandling;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.Tenancy;

namespace Skoruba.Duende.IdentityServer.Admin.UI.Api.Controllers
{
    /// <summary>
    /// Projects inside one organization, served from api/o/{organizationSlug}/projects.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [OrganizationScoped]
    [TypeFilter(typeof(ControllerExceptionFilterAttribute))]
    [Produces("application/json", "application/problem+json")]
    [Authorize(Policy = AuthorizationConsts.TenantPolicy)]
    public class ProjectsController : ControllerBase
    {
        private readonly ITenancyService _tenancyService;
        private readonly ITenantContext _tenantContext;
        private readonly AdminApiConfiguration _adminApiConfiguration;

        public ProjectsController(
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

        /// <summary>
        /// The organization resolved from the route. Never taken from the request body,
        /// so a payload cannot address a different organization than the URL does.
        /// </summary>
        private Guid OrganizationId => _tenantContext.OrganizationId.GetValueOrDefault();

        [HttpGet]
        public async Task<ActionResult<ProjectsDto>> Get(string search, int page = 1, int pageSize = 10)
        {
            var projects = await _tenancyService.GetProjectsAsync(OrganizationId, UserId, IsPlatformAdministrator, search, page, pageSize);

            return Ok(projects);
        }

        [HttpGet("{projectSlug}")]
        public async Task<ActionResult<ProjectDto>> Get(string projectSlug)
        {
            var project = await _tenancyService.GetProjectAsync(OrganizationId, projectSlug, UserId, IsPlatformAdministrator);

            if (project == null)
            {
                return NotFound();
            }

            return Ok(project);
        }

        [HttpPost]
        public async Task<ActionResult<ProjectDto>> Post([FromBody] ProjectDto project)
        {
            ArgumentNullException.ThrowIfNull(project);

            project.OrganizationId = OrganizationId;

            var created = await _tenancyService.CreateProjectAsync(project, UserId, IsPlatformAdministrator);

            return CreatedAtAction(nameof(Get), new { projectSlug = created.Slug }, created);
        }

        [HttpPut]
        public async Task<IActionResult> Put([FromBody] ProjectDto project)
        {
            ArgumentNullException.ThrowIfNull(project);

            project.OrganizationId = OrganizationId;

            await _tenancyService.UpdateProjectAsync(project, UserId, IsPlatformAdministrator);

            return Ok();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _tenancyService.DeleteProjectAsync(OrganizationId, id, UserId, IsPlatformAdministrator);

            return Ok();
        }
    }
}
