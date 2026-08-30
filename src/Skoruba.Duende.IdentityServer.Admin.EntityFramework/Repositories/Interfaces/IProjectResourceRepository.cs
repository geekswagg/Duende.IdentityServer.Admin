// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Repositories.Interfaces
{
    /// <summary>
    /// Cross-project queries over the IdentityServer configuration entities.
    /// </summary>
    /// <remarks>
    /// Everything here deliberately runs with the tenant query filters disabled: these
    /// are the operations that need to see across projects (counting applications for
    /// a project list, emptying a project on delete). Each method therefore takes the
    /// project ids explicitly and the caller is responsible for having authorized them.
    /// </remarks>
    public interface IProjectResourceRepository
    {
        /// <summary>
        /// Number of clients registered per project, for the given projects. Projects
        /// with no clients are absent from the dictionary rather than mapped to zero.
        /// </summary>
        Task<Dictionary<Guid, int>> CountClientsByProjectAsync(IReadOnlyCollection<Guid> projectIds);

        /// <summary>
        /// Whether a project still owns any client, API resource, API scope or
        /// identity resource. Used to refuse a delete that would strand live config.
        /// </summary>
        Task<bool> HasResourcesAsync(Guid projectId);

        /// <summary>
        /// Removes every configuration entity owned by the project. Irreversible, and
        /// only reached when a caller has explicitly asked to delete a non-empty project.
        /// </summary>
        Task<int> DeleteResourcesAsync(Guid projectId);
    }
}
