// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Skoruba.Duende.IdentityServer.Admin.UI.Api.ExceptionHandling;
using Skoruba.Duende.IdentityServer.Shared.Configuration.Configuration.Branding;

namespace Skoruba.Duende.IdentityServer.Admin.UI.Api.Controllers
{
    /// <summary>
    /// White-label settings for the SPA.
    /// </summary>
    /// <remarks>
    /// Anonymous by design: the shell needs the product name, logo and colours before
    /// the user has signed in, and on the sign-in screen itself. Only presentation
    /// values are exposed here - nothing about tenants, users or configuration.
    /// </remarks>
    [Route("api/[controller]")]
    [ApiController]
    [TypeFilter(typeof(ControllerExceptionFilterAttribute))]
    [Produces("application/json")]
    [AllowAnonymous]
    public class BrandingController : ControllerBase
    {
        private readonly BrandingConfiguration _branding;

        public BrandingController(BrandingConfiguration branding)
        {
            _branding = branding;
        }

        [HttpGet]
        public ActionResult<BrandingConfiguration> Get()
        {
            return Ok(_branding);
        }
    }
}
