import { useQuery } from "@tanstack/react-query";
import { client } from "@skoruba/duende.identityserver.admin.api.client";
import ApiHelper from "@/helpers/ApiHelper";
import { queryKeys } from "./QueryKeys";
import { Branding } from "@/models/Tenancy/TenancyModels";

export const defaultBranding: Branding = {
  productName: "Identity Platform",
  shortName: "Identity",
  faviconUrl: "favicon.svg",
  showPoweredBy: true,
};

/**
 * Branding is served anonymously and changes only on deployment, so it is cached
 * for the life of the tab. The shell needs it before sign-in, which is why this
 * query is not gated on authentication like the rest of the API surface.
 */
export const useBranding = () =>
  useQuery({
    queryKey: [queryKeys.branding],
    staleTime: Infinity,
    gcTime: Infinity,
    retry: false,
    queryFn: async (): Promise<Branding> => {
      const brandingClient = new client.BrandingClient(
        ApiHelper.getApiBaseUrl(),
      );

      const branding = await brandingClient.get();

      // Fall back per field rather than wholesale, so a partially filled
      // configuration still renders something sensible everywhere.
      return {
        ...defaultBranding,
        ...(branding as unknown as Partial<Branding>),
      };
    },
  });
