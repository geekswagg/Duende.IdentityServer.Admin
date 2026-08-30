import React, { createContext, useContext, useEffect, useMemo } from "react";
import { useBranding, defaultBranding } from "@/services/BrandingService";
import { Branding } from "@/models/Tenancy/TenancyModels";

interface IBrandingContext {
  branding: Branding;
  isLoading: boolean;
}

const BrandingContext = createContext<IBrandingContext>({
  branding: defaultBranding,
  isLoading: true,
});

export const useBrandingContext = () => useContext(BrandingContext);

/**
 * Supplies white-label values to the whole shell and applies the ones that live
 * outside React - the document title, the favicon and the brand accent colour.
 */
export const BrandingProvider = ({
  children,
}: {
  children: React.ReactNode;
}) => {
  const { data, isLoading } = useBranding();

  const branding = useMemo(() => data ?? defaultBranding, [data]);

  // The document title is owned by useDocumentTitle, which also knows the
  // current tenant. Setting it here as well would overwrite that, because a
  // parent effect runs after its children.

  useEffect(() => {
    if (!branding.faviconUrl) {
      return;
    }

    const link = document.querySelector<HTMLLinkElement>('link[rel="icon"]');

    if (link) {
      link.href = branding.faviconUrl;
    }
  }, [branding.faviconUrl]);

  useEffect(() => {
    if (!branding.primaryColor) {
      return;
    }

    // Exposed as a custom property so a deployment can re-tint the UI from
    // configuration alone, with no Tailwind rebuild.
    document.documentElement.style.setProperty(
      "--brand-primary",
      branding.primaryColor,
    );
  }, [branding.primaryColor]);

  const value = useMemo(
    () => ({ branding, isLoading }),
    [branding, isLoading],
  );

  return (
    <BrandingContext.Provider value={value}>
      {children}
    </BrandingContext.Provider>
  );
};
