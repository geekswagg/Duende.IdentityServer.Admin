import { lazy } from "react";
import { createBrowserRouter, Navigate, Outlet } from "react-router-dom";
import Layout from "@/components/Layout/Layout";
import MinimalLayout from "@/components/Layout/MinimalLayout";
import { TenantProvider } from "@/contexts/TenantContext";
import { getBaseHref } from "@/lib/utils";
import {
  AcceptInvitationUrl,
  AccessDeniedUrl,
  NotFoundUrl,
  OrganizationCreateUrl,
  OrganizationMembersUrl,
  OrganizationProjectsUrl,
  OrganizationsUrl,
  ProjectCreateUrl,
  UnauthorizedUrl,
} from "./Urls";

const Organizations = lazy(
  () => import("@/pages/Organizations/Organizations"),
);
const OrganizationCreate = lazy(
  () => import("@/pages/Organizations/OrganizationCreate"),
);
const Projects = lazy(() => import("@/pages/Projects/Projects"));
const ProjectCreate = lazy(() => import("@/pages/Projects/ProjectCreate"));
const Members = lazy(() => import("@/pages/Members/Members"));
const AcceptInvitation = lazy(
  () => import("@/pages/Invitations/AcceptInvitation"),
);
const AccessDenied = lazy(() => import("@/pages/AccessDenied/AccessDenied"));
const Unauthorized = lazy(() => import("@/pages/Unauthorized/Unauthorized"));

/**
 * Routes for everything above a project: choosing an organization, listing its
 * projects, and managing its members.
 *
 * These live in their own router because the project screens are mounted under a
 * /o/{org}/p/{project} basename, which only exists once a project has been
 * chosen. Here the organization slug is an ordinary route parameter.
 */
export const createPortalRouter = () =>
  createBrowserRouter(
    [
      {
        path: "/",
        element: (
          <TenantProvider>
            <Layout>
              <Outlet />
            </Layout>
          </TenantProvider>
        ),
        children: [
          {
            index: true,
            element: <Navigate to={OrganizationsUrl} replace />,
          },
          { path: OrganizationsUrl, element: <Organizations /> },
          { path: OrganizationCreateUrl, element: <OrganizationCreate /> },
          { path: OrganizationProjectsUrl, element: <Projects /> },
          { path: ProjectCreateUrl, element: <ProjectCreate /> },
          { path: OrganizationMembersUrl, element: <Members /> },
          { path: AcceptInvitationUrl, element: <AcceptInvitation /> },
          {
            path: NotFoundUrl,
            element: <Navigate to={OrganizationsUrl} replace />,
          },
        ],
      },
      {
        path: AccessDeniedUrl,
        element: (
          <MinimalLayout>
            <AccessDenied />
          </MinimalLayout>
        ),
      },
      {
        path: UnauthorizedUrl,
        element: (
          <MinimalLayout>
            <Unauthorized />
          </MinimalLayout>
        ),
      },
    ],
    {
      basename: getBaseHref(),
    },
  );
