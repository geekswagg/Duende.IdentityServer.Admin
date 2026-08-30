import "./i18n/config";
import { useEffect, useMemo } from "react";
import { useAuth } from "./contexts/AuthContext";
import { RouterProvider } from "react-router-dom";
import { createProjectRouter } from "./routing/Router";
import { createPortalRouter } from "./routing/PortalRouter";
import { getTenantFromLocation } from "./routing/TenantLocation";
import { setActiveRouter } from "./routing/ActiveRouter";
import Loading from "./components/Loading/Loading";
import { DirtyGuardProvider } from "./contexts/DirtyGuardContext";
import { BrandingProvider } from "./contexts/BrandingContext";
import { useTranslation } from "react-i18next";

const App = () => {
  const { isLoading, isAuthenticated, login } = useAuth();
  const { t } = useTranslation();

  // Which router applies is decided by the address bar and cannot change without
  // a document navigation, so it is resolved once per page load. Switching
  // project deliberately reloads, which also drops any cached tenant data.
  const router = useMemo(() => {
    const { organizationSlug, projectSlug } = getTenantFromLocation();

    const created =
      organizationSlug && projectSlug
        ? createProjectRouter()
        : createPortalRouter();

    // Let the global error handler redirect on 401/403 without importing a
    // router instance, which it can no longer do now that there are two.
    setActiveRouter(created);

    return created;
  }, []);

  useEffect(() => {
    if (!isLoading && !isAuthenticated) {
      login();
    }
  }, [isLoading, isAuthenticated, login]);

  if (isLoading) return <Loading fullscreen />;

  if (!isAuthenticated) {
    return (
      <div className="min-h-screen flex items-center justify-center">
        <div className="flex items-center gap-3 text-sm text-muted-foreground">
          <Loading size="sm" />
          <span>{t("Components.Loading.CheckingSession")}</span>
        </div>
      </div>
    );
  }

  return (
    <BrandingProvider>
      <DirtyGuardProvider>
        <RouterProvider router={router} />
      </DirtyGuardProvider>
    </BrandingProvider>
  );
};

export default App;
