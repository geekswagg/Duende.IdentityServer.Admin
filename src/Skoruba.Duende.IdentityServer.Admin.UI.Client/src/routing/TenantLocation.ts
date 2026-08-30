import { getBaseHref } from "@/lib/utils";

export interface TenantLocation {
  organizationSlug?: string;
  projectSlug?: string;
}

const TENANT_PATTERN = /^o\/([^/]+)(?:\/p\/([^/]+))?(?:\/|$)/;

/**
 * Strips the app base href off a pathname, leaving the route the SPA owns.
 */
const withoutBaseHref = (pathname: string): string => {
  const baseHref = getBaseHref();

  const relative = pathname.startsWith(baseHref)
    ? pathname.slice(baseHref.length)
    : pathname.replace(/^\//, "");

  return relative.replace(/^\//, "");
};

/**
 * Reads the tenant out of the address bar.
 *
 * The URL is the only place the current tenant is recorded. Nothing is kept in
 * storage, so a link opens the tenant it names and two tabs can sit in different
 * projects at once.
 */
export const getTenantFromLocation = (
  pathname: string = window.location.pathname,
): TenantLocation => {
  const match = TENANT_PATTERN.exec(withoutBaseHref(pathname));

  if (!match) {
    return {};
  }

  return {
    organizationSlug: decodeURIComponent(match[1]),
    projectSlug: match[2] ? decodeURIComponent(match[2]) : undefined,
  };
};

/**
 * Router basename for a project. Mounting the project screens under this prefix
 * lets every existing route and navigation call keep its plain path (/clients,
 * /api-scopes) while the address bar still carries the tenant.
 */
export const getProjectBasename = (
  organizationSlug: string,
  projectSlug: string,
): string => {
  const baseHref = getBaseHref();

  return `${baseHref}o/${encodeURIComponent(organizationSlug)}/p/${encodeURIComponent(projectSlug)}`;
};

/**
 * Moves to another tenant with a full document navigation rather than a client
 * side route change.
 *
 * The router basename is fixed when the router is created, so the switch needs a
 * reload regardless. It also drops the in-memory query cache, which is what we
 * want: no data fetched for one project can be served to the next.
 */
export const navigateToTenant = (path: string): void => {
  const baseHref = getBaseHref();
  const target = `${baseHref}${path.replace(/^\//, "")}`;

  window.location.assign(target);
};

/**
 * Tenant slugs for the generated API client, read at call time.
 *
 * The tenant is fixed for the lifetime of a page load - switching project does a
 * full navigation - so reading it from the address bar here is stable, and it
 * saves threading two slugs through every service function and component.
 */
export const currentOrganizationSlug = (): string =>
  getTenantFromLocation().organizationSlug ?? "";

export const currentProjectSlug = (): string =>
  getTenantFromLocation().projectSlug ?? "";
