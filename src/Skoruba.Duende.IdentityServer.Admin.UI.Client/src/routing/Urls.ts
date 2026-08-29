export const ClientEditUrl = "/client/:clientId";
export const ClientCloneUrl = "/client/clone/:clientId";
export const ClientsUrl = "/clients";
export const HomeUrl = "/";
export const NotFoundUrl = "*";
export const AccessDeniedUrl = "/access-denied";
export const UnauthorizedUrl = "/unauthorized";

export const ApiResourceEditUrl = "/api-resource/:resourceId";
export const ApiResourceCreateUrl = "/api-resource";
export const ApiResourcesUrl = "/api-resources";

export const ApiScopeEditUrl = "/api-scope/:scopeId";
export const ApiScopeCreateUrl = "/api-scope";
export const ApiScopesUrl = "/api-scopes";

export const IdentityResourceEditUrl = "/identity-resource/:resourceId";
export const IdentityResourceCreateUrl = "/identity-resource";
export const IdentityResourcesUrl = "/identity-resources";

export const UserEditUrl = "/user-profile/:userId";
export const UsersUrl = "/users";
export const UserCreateUrl = "/user-profile";

export const RoleEditUrl = "/role/:roleId";
export const RoleCreateUrl = "/role";
export const RolesUrl = "/roles";
export const RoleUsersUrl = "/role/:roleId/users";

export const IdentityProviderEditUrl = "/identity-provider/:providerId";
export const IdentityProviderCreateUrl = "/identity-provider";
export const IdentityProvidersUrl = "/identity-providers";

export const KeysUrl = "/keys";

export const ConfigurationIssuesUrl = "/configuration-issues";
export const ConfigurationRulesUrl = "/configuration-rules";
export const AuditLogsUrl = "/audit-logs";

/**
 * Tenant routing.
 *
 * Everything that belongs to a project lives under /o/{org}/p/{project}, so a URL
 * always says which tenant it refers to and a link can be shared without the
 * recipient landing in the wrong one. Organization-level screens sit one level up.
 */
export const OrganizationsUrl = "/organizations";
export const OrganizationCreateUrl = "/organizations/new";
export const AcceptInvitationUrl = "/invitations/accept";

export const OrganizationSegment = "/o/:organizationSlug";
export const ProjectSegment = "/o/:organizationSlug/p/:projectSlug";

export const OrganizationProjectsUrl = OrganizationSegment;
export const OrganizationMembersUrl = `${OrganizationSegment}/members`;
export const OrganizationSettingsUrl = `${OrganizationSegment}/settings`;
export const ProjectCreateUrl = `${OrganizationSegment}/projects/new`;

/** Builds the organization-level path for a slug. */
export const organizationPath = (organizationSlug: string, suffix = ""): string =>
  `/o/${organizationSlug}${suffix}`;

/** Builds a project-scoped path, e.g. projectPath("acme", "prod", "/clients"). */
export const projectPath = (
  organizationSlug: string,
  projectSlug: string,
  suffix = "",
): string => `/o/${organizationSlug}/p/${projectSlug}${suffix}`;
