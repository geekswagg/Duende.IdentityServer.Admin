import React, { useState } from "react";
import { AppWindow, FolderKanban, PlusCircle, Search, Users } from "lucide-react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import Page from "@/components/Page/Page";
import Loading from "@/components/Loading/Loading";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent } from "@/components/Card/Card";
import { useProjects } from "@/services/TenancyService";
import { useTenant } from "@/contexts/TenantContext";
import { navigateToTenant } from "@/routing/TenantLocation";
import { organizationPath } from "@/routing/Urls";

const PAGE_SIZE = 24;

/**
 * Projects inside the organization named in the URL. Opening one leaves this
 * router and re-enters the app under the project basename, which is also what
 * clears any data cached for the previous project.
 */
const Projects: React.FC = () => {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { organizationSlug, organization, canManageProjects, canManageOrganization } =
    useTenant();

  const [inputValue, setInputValue] = useState("");
  const [searchTerm, setSearchTerm] = useState("");

  const projects = useProjects(organizationSlug, searchTerm, 0, PAGE_SIZE);

  const search = () => setSearchTerm(inputValue.trim());

  const headerActions = (
    <div className="flex flex-col space-y-3 md:flex-row md:items-center md:space-x-3 md:space-y-0">
      {canManageProjects && (
        <Button
          onClick={() => navigate(organizationPath(organizationSlug!, "/projects/new"))}
        >
          <PlusCircle className="mr-2 h-4 w-4" />
          {t("Projects.AddNew", "New project")}
        </Button>
      )}

      {canManageOrganization && (
        <Button
          variant="secondary"
          onClick={() => navigate(organizationPath(organizationSlug!, "/members"))}
        >
          <Users className="mr-2 h-4 w-4" />
          {t("Projects.ManageMembers", "Members")}
        </Button>
      )}

      <div className="relative w-full md:w-72">
        <Input
          type="text"
          placeholder={t("Projects.SearchPlaceholder", "Search projects")}
          className="pr-10"
          value={inputValue}
          onChange={(event) => setInputValue(event.target.value)}
          onKeyDown={(event) => event.key === "Enter" && search()}
        />
        <Search className="pointer-events-none absolute right-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
      </div>

      <Button variant="secondary" onClick={search}>
        {t("Actions.Search")}
      </Button>
    </div>
  );

  const items = projects.data?.items ?? [];

  return (
    <Page
      title={organization?.name ?? t("Projects.PageTitle", "Projects")}
      description={t(
        "Projects.PageDescription",
        "A project holds the applications, API resources and scopes for one workload or environment.",
      )}
      icon={FolderKanban}
      accentKind="management"
      topSection={headerActions}
    >
      {projects.isLoading ? (
        <Loading fullscreen />
      ) : items.length === 0 ? (
        <div className="flex flex-col items-center justify-center gap-3 py-16 text-center">
          <FolderKanban className="h-10 w-10 text-muted-foreground" />
          <p className="text-sm text-muted-foreground">
            {searchTerm
              ? t("Projects.NoResults", "No projects match that search.")
              : t("Projects.Empty", "This organization has no projects yet.")}
          </p>
          {!searchTerm && canManageProjects && (
            <Button
              onClick={() =>
                navigate(organizationPath(organizationSlug!, "/projects/new"))
              }
            >
              <PlusCircle className="mr-2 h-4 w-4" />
              {t("Projects.CreateFirst", "Create a project")}
            </Button>
          )}
        </div>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {items.map((project) => (
            <Card
              key={project.id}
              className="cursor-pointer transition-colors hover:border-primary/50"
              onClick={() =>
                navigateToTenant(`o/${organizationSlug}/p/${project.slug}/`)
              }
            >
              <CardContent className="space-y-3 p-5">
                <div className="flex items-start justify-between gap-3">
                  <div className="min-w-0">
                    <p className="truncate font-medium">{project.name}</p>
                    <p className="truncate text-xs text-muted-foreground">
                      /{project.slug}
                    </p>
                  </div>
                  {project.environment && (
                    <Badge variant="secondary">{project.environment}</Badge>
                  )}
                </div>

                {project.description && (
                  <p className="line-clamp-2 text-sm text-muted-foreground">
                    {project.description}
                  </p>
                )}

                <div className="flex items-center gap-4 text-xs text-muted-foreground">
                  <span className="flex items-center gap-1">
                    <AppWindow className="h-3.5 w-3.5" />
                    {t("Projects.ApplicationCount", {
                      count: project.applicationCount,
                      defaultValue: "{{count}} applications",
                    })}
                  </span>
                  {!project.isActive && (
                    <Badge variant="outline">
                      {t("Projects.Inactive", "Inactive")}
                    </Badge>
                  )}
                </div>
              </CardContent>
            </Card>
          ))}
        </div>
      )}
    </Page>
  );
};

export default Projects;
