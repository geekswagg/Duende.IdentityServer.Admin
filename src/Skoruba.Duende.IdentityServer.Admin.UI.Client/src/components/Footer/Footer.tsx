import { LanguageSelector } from "@/components/LanguageSelector/LanguageSelector";
import { useApplicationInformation } from "@/services/InfoServices";
import { useTranslation } from "react-i18next";
import Loading from "../Loading/Loading";
import { useBrandingContext } from "@/contexts/BrandingContext";

export function Footer() {
  const { t } = useTranslation();
  const { branding } = useBrandingContext();

  const { data: applicationInfo, isLoading } = useApplicationInformation();

  return (
    <footer className="w-full border-t py-6">
      <div className="container flex flex-col items-center justify-between gap-4 px-8 md:flex-row md:px-12">
        <div className="flex flex-wrap items-center gap-x-4 gap-y-1 text-sm text-muted-foreground">
          <span>
            &copy; {new Date().getFullYear()}{" "}
            {branding.companyName || branding.productName}
          </span>
          {branding.docsUrl && (
            <a className="hover:underline" href={branding.docsUrl}>
              {t("Footer.Docs", "Docs")}
            </a>
          )}
          {branding.privacyUrl && (
            <a className="hover:underline" href={branding.privacyUrl}>
              {t("Footer.Privacy", "Privacy")}
            </a>
          )}
          {branding.termsUrl && (
            <a className="hover:underline" href={branding.termsUrl}>
              {t("Footer.Terms", "Terms")}
            </a>
          )}
          {branding.supportEmail && (
            <a
              className="hover:underline"
              href={`mailto:${branding.supportEmail}`}
            >
              {t("Footer.Support", "Support")}
            </a>
          )}
        </div>

        <div className="flex items-center gap-4">
          {isLoading ? (
            <div className="text-sm text-muted-foreground">
              {t("Footer.Version")} <Loading size="sm" />
            </div>
          ) : (
            <p className="text-sm text-muted-foreground">
              {t("Footer.Version")} {applicationInfo?.applicationVersion}
            </p>
          )}
          <LanguageSelector />
        </div>
      </div>
    </footer>
  );
}
