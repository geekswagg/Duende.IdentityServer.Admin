// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;

namespace Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Shared.ExceptionHandling
{
    /// <summary>
    /// The caller is authenticated but is not allowed to act on this organization or
    /// project - either they hold too low a role, or they are not a member at all.
    /// </summary>
    /// <remarks>
    /// Mapped to 403 rather than 400 by the API exception filter. Existence of a
    /// tenant is only ever revealed to its own members: resolution of an unknown or
    /// unauthorized slug returns 404 before this exception can be reached, so a
    /// 403 already implies the caller belongs to the organization.
    /// </remarks>
    public class TenantAccessDeniedException : Exception
    {
        public TenantAccessDeniedException(string message) : base(message)
        {
        }

        public TenantAccessDeniedException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
