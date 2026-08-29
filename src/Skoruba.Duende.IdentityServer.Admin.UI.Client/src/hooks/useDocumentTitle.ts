import { useEffect } from "react";
import { useBrandingContext } from "@/contexts/BrandingContext";
import { useTenant } from "@/contexts/TenantContext";

/**
 * Keeps the browser tab title in step with the brand and the current tenant.
 *
 * With several projects open at once the product name alone is not enough to
 * tell the tabs apart, so the organization and project are appended when known.
 */
export const useDocumentTitle = () => {
  const { branding } = useBrandingContext();
  const { organizationSlug, projectSlug } = useTenant();

  useEffect(() => {
    const scope = [organizationSlug, projectSlug].filter(Boolean).join(" / ");

    document.title = scope
      ? `${scope} - ${branding.productName}`
      : branding.productName;
  }, [branding.productName, organizationSlug, projectSlug]);
};
