// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

namespace Skoruba.Duende.IdentityServer.Shared.Configuration.Configuration.Branding
{
    /// <summary>
    /// White-label branding for the administration UI, the STS and outgoing e-mail.
    /// Bound from the "Branding" section of appsettings.json. Every property has a
    /// neutral default so an unconfigured deployment still renders sensibly.
    /// </summary>
    public class BrandingConfiguration
    {
        public const string SectionName = "Branding";

        /// <summary>
        /// Full product name, e.g. "Contoso Identity Platform". Used in page titles,
        /// e-mail subjects and the browser tab.
        /// </summary>
        public string ProductName { get; set; } = "Identity Platform";

        /// <summary>
        /// Compact name used where space is tight, e.g. the sidebar header.
        /// </summary>
        public string ShortName { get; set; } = "Identity";

        /// <summary>
        /// Legal entity shown in the footer copyright line.
        /// </summary>
        public string CompanyName { get; set; } = "";

        /// <summary>
        /// Absolute or app-relative URL of the primary logo (light backgrounds).
        /// </summary>
        public string LogoUrl { get; set; } = "";

        /// <summary>
        /// Optional logo variant for dark mode. Falls back to <see cref="LogoUrl"/>.
        /// </summary>
        public string LogoDarkUrl { get; set; } = "";

        /// <summary>
        /// Favicon URL served to the SPA.
        /// </summary>
        public string FaviconUrl { get; set; } = "favicon.svg";

        /// <summary>
        /// Brand accent colour as a CSS colour value. Applied as a CSS custom
        /// property so Tailwind themes pick it up without a rebuild.
        /// </summary>
        public string PrimaryColor { get; set; } = "";

        public string SupportEmail { get; set; } = "";

        public string DocsUrl { get; set; } = "";

        public string TermsUrl { get; set; } = "";

        public string PrivacyUrl { get; set; } = "";

        /// <summary>
        /// When false the "powered by" attribution is hidden in the UI footer.
        /// </summary>
        public bool ShowPoweredBy { get; set; } = true;
    }
}
