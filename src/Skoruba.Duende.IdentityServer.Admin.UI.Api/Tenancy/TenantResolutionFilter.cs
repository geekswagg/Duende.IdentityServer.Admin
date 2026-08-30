// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Services.Interfaces;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.Configuration;

namespace Skoruba.Duende.IdentityServer.Admin.UI.Api.Tenancy
{
    /// <summary>
    /// Turns the /o/{org}/p/{project} route into the tenant scope that the EF query
    /// filters read, and refuses the request when the caller has no claim to it.
    /// </summary>
    /// <remarks>
    /// Implemented as a resource filter so it runs after the authorization filters
    /// have established who the caller is, but before model binding and the action.
    /// An unknown slug and a slug the caller is not a member of both produce 404:
    /// answering 403 for the latter would let anyone enumerate which organizations
    /// exist on the deployment.
    /// </remarks>
    public class TenantResolutionFilter : IAsyncResourceFilter
    {
        private readonly ITenancyService _tenancyService;
        private readonly TenantContext _tenantContext;
        private readonly AdminApiConfiguration _adminApiConfiguration;

        public TenantResolutionFilter(
            ITenancyService tenancyService,
            TenantContext tenantContext,
            AdminApiConfiguration adminApiConfiguration)
        {
            _tenancyService = tenancyService;
            _tenantContext = tenantContext;
            _adminApiConfiguration = adminApiConfiguration;
        }

        public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            var scope = ResolveRequiredScope(context);

            if (scope == TenantScopeKind.None)
            {
                await next();
                return;
            }

            var organizationSlug = context.RouteData.Values[TenantRouteConvention.OrganizationRouteKey] as string;
            var projectSlug = context.RouteData.Values[TenantRouteConvention.ProjectRouteKey] as string;

            if (string.IsNullOrWhiteSpace(organizationSlug)
                || (scope == TenantScopeKind.Project && string.IsNullOrWhiteSpace(projectSlug)))
            {
                context.Result = new NotFoundResult();
                return;
            }

            var userId = context.HttpContext.User.GetUserId();
            var isPlatformAdministrator = context.HttpContext.User.IsPlatformAdministrator(_adminApiConfiguration);

            if (string.IsNullOrEmpty(userId))
            {
                context.Result = new NotFoundResult();
                return;
            }

            var resolution = await _tenancyService.ResolveAsync(
                organizationSlug,
                scope == TenantScopeKind.Project ? projectSlug : null,
                userId,
                isPlatformAdministrator);

            if (resolution == null)
            {
                context.Result = new NotFoundResult();
                return;
            }

            _tenantContext.IsPlatformAdministrator = isPlatformAdministrator;

            if (scope == TenantScopeKind.Project && resolution.ProjectId.HasValue)
            {
                _tenantContext.SetProject(
                    resolution.OrganizationId,
                    resolution.OrganizationSlug,
                    resolution.ProjectId.Value,
                    resolution.ProjectSlug,
                    resolution.Role);
            }
            else
            {
                _tenantContext.SetOrganization(resolution.OrganizationId, resolution.OrganizationSlug, resolution.Role);
            }

            await next();
        }

        private static TenantScopeKind ResolveRequiredScope(ResourceExecutingContext context)
        {
            if (context.ActionDescriptor is not ControllerActionDescriptor descriptor)
            {
                return TenantScopeKind.None;
            }

            var attributes = descriptor.ControllerTypeInfo.GetCustomAttributes(inherit: true);

            if (attributes.OfType<ProjectScopedAttribute>().Any())
            {
                return TenantScopeKind.Project;
            }

            return attributes.OfType<OrganizationScopedAttribute>().Any()
                ? TenantScopeKind.Organization
                : TenantScopeKind.None;
        }

        private enum TenantScopeKind
        {
            None,
            Organization,
            Project
        }
    }
}
