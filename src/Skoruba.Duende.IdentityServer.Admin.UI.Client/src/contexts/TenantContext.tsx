import React, { createContext, useContext, useMemo } from "react";
import { useLocation } from "react-router-dom";
import { useOrganization } from "@/services/TenancyService";
import { getTenantFromLocation } from "@/routing/TenantLocation";
import {
  Organization,
  OrganizationRole,
  hasRole,
} from "@/models/Tenancy/TenancyModels";

interface ITenantContext {
  /** Slug taken from the address bar. Undefined outside a tenant route. */
  organizationSlug?: string;
  projectSlug?: string;
  organization?: Organization;
  role?: OrganizationRole | null;
  isLoading: boolean;
  /** May create and manage projects and applications. */
  canManageProjects: boolean;
  /** May manage members and delete the organization. */
  canManageOrganization: boolean;
}

const TenantContext = createContext<ITenantContext>({
  isLoading: false,
  canManageProjects: false,
  canManageOrganization: false,
});

/**
 * The organization and project the user is currently working in.
 */
export const useTenant = () => useContext(TenantContext);

export const TenantProvider = ({ children }: { children: React.ReactNode }) => {
  // Subscribing to the location keeps this correct across in-app navigation
  // within one organization, where the router basename does not change.
  const location = useLocation();

  const { organizationSlug, projectSlug } = useMemo(
    () => getTenantFromLocation(window.location.pathname),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [location.pathname],
  );

  const { data: organization, isLoading } = useOrganization(organizationSlug);

  const value = useMemo<ITenantContext>(() => {
    const role = organization?.currentUserRole;

    return {
      organizationSlug,
      projectSlug,
      organization,
      role,
      isLoading,
      // A platform operator viewing a tenant they do not belong to has no role
      // here; the server still permits the action and remains the authority.
      // These flags only decide which controls are worth rendering.
      canManageProjects: hasRole(role, OrganizationRole.Admin),
      canManageOrganization: hasRole(role, OrganizationRole.Owner),
    };
  }, [organizationSlug, projectSlug, organization, isLoading]);

  return (
    <TenantContext.Provider value={value}>{children}</TenantContext.Provider>
  );
};

/**
 * Slugs for tenant-scoped API calls, with a readiness flag so a query can be
 * held back rather than sent with an empty slug.
 */
export const useTenantSlugs = () => {
  const { organizationSlug, projectSlug } = useTenant();

  return {
    organizationSlug: organizationSlug ?? "",
    projectSlug: projectSlug ?? "",
    isReady: !!organizationSlug && !!projectSlug,
  };
};
