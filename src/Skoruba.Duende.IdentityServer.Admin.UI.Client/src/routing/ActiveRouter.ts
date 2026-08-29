import type { createBrowserRouter } from "react-router-dom";

// Derived from the factory rather than imported from @remix-run/router, which
// is a transitive dependency and not one this package declares.
type AppRouter = ReturnType<typeof createBrowserRouter>;

/**
 * Holds whichever router the app mounted for this page load.
 *
 * There are two - the tenant portal and the project area - and which one applies
 * depends on the URL, so non-React code such as the global error handler cannot
 * import a single router instance any more. It asks here instead.
 */
let activeRouter: AppRouter | null = null;

export const setActiveRouter = (router: AppRouter): void => {
  activeRouter = router;
};

/**
 * Navigates without a React context. Falls back to a document navigation if the
 * router has not been mounted yet, which can happen if a request fails during
 * the very first render.
 */
export const navigateFromOutsideReact = (path: string): void => {
  if (activeRouter) {
    void activeRouter.navigate(path);
    return;
  }

  window.location.assign(path);
};
