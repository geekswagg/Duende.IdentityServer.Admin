// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System.Linq;
using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace Skoruba.Duende.IdentityServer.Admin.UI.Api.Tenancy
{
    /// <summary>
    /// Rewrites the routes of tenant-scoped controllers so their data can only be
    /// reached through a tenant address.
    /// </summary>
    /// <remarks>
    /// Doing this as a convention rather than by editing each controller keeps the
    /// guarantee in one place: a controller either carries a scope attribute and is
    /// unreachable without a tenant, or it does not and stays deployment-wide. There
    /// is no third state where someone forgot half of a route change.
    /// </remarks>
    public class TenantRouteConvention : IApplicationModelConvention
    {
        public const string OrganizationRouteKey = "organizationSlug";

        public const string ProjectRouteKey = "projectSlug";

        private const string ApiPrefix = "api/";

        private const string OrganizationPrefix = "api/o/{" + OrganizationRouteKey + "}";

        private const string ProjectPrefix = OrganizationPrefix + "/p/{" + ProjectRouteKey + "}";

        public void Apply(ApplicationModel application)
        {
            foreach (var controller in application.Controllers)
            {
                var prefix = ResolvePrefix(controller);

                if (prefix == null)
                {
                    continue;
                }

                foreach (var selector in controller.Selectors.Where(x => x.AttributeRouteModel?.Template != null))
                {
                    selector.AttributeRouteModel.Template = Rewrite(selector.AttributeRouteModel.Template, prefix);
                }
            }
        }

        private static string ResolvePrefix(ControllerModel controller)
        {
            if (controller.Attributes.OfType<ProjectScopedAttribute>().Any())
            {
                return ProjectPrefix;
            }

            if (controller.Attributes.OfType<OrganizationScopedAttribute>().Any())
            {
                return OrganizationPrefix;
            }

            return null;
        }

        private static string Rewrite(string template, string prefix)
        {
            // Controllers are written as "api/[controller]"; splice the tenant segments
            // in after "api/" so the rest of the template is untouched.
            var remainder = template.StartsWith(ApiPrefix, System.StringComparison.OrdinalIgnoreCase)
                ? template[ApiPrefix.Length..]
                : template;

            return string.IsNullOrEmpty(remainder) ? prefix : $"{prefix}/{remainder}";
        }
    }
}
