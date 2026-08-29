import { Building2, Check, ChevronsUpDown, FolderKanban } from "lucide-react";
import { useTranslation } from "react-i18next";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/DropdownMenu/DropdownMenu";
import { useTenant } from "@/contexts/TenantContext";
import { useOrganizations, useProjects } from "@/services/TenancyService";
import { navigateToTenant } from "@/routing/TenantLocation";

const MAX_ITEMS = 20;

/**
 * Shows which organization and project the user is in, and moves between them.
 *
 * Every switch is a document navigation rather than a client-side route change:
 * the project screens are mounted under a per-project router basename, and the
 * reload also guarantees no data cached for one project survives into another.
 */
export function TenantSwitcher() {
  const { t } = useTranslation();
  const { organizationSlug, projectSlug, organization } = useTenant();

  const organizations = useOrganizations("", 0, MAX_ITEMS);
  const projects = useProjects(organizationSlug, "", 0, MAX_ITEMS);

  const label = organization?.name ?? organizationSlug;

  return (
    <div className="flex min-w-0 items-center gap-1">
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <Button
            variant="ghost"
            className="h-8 max-w-[180px] gap-1 px-2 text-sm font-medium"
          >
            <Building2 className="h-4 w-4 shrink-0" />
            <span className="truncate">
              {label ?? t("Tenant.SelectOrganization", "Organizations")}
            </span>
            <ChevronsUpDown className="h-3.5 w-3.5 shrink-0 opacity-50" />
          </Button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="start" className="w-64">
          <DropdownMenuLabel>
            {t("Tenant.Organizations", "Organizations")}
          </DropdownMenuLabel>
          <DropdownMenuSeparator />
          {(organizations.data?.items ?? []).map((item) => (
            <DropdownMenuItem
              key={item.id}
              onClick={() => navigateToTenant(`o/${item.slug}`)}
            >
              <span className="flex-1 truncate">{item.name}</span>
              {item.slug === organizationSlug && <Check className="h-4 w-4" />}
            </DropdownMenuItem>
          ))}
          <DropdownMenuSeparator />
          <DropdownMenuItem onClick={() => navigateToTenant("organizations")}>
            {t("Tenant.ViewAll", "View all organizations")}
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>

      {organizationSlug && (
        <>
          <span className="text-muted-foreground">/</span>

          <DropdownMenu>
            <DropdownMenuTrigger asChild>
              <Button
                variant="ghost"
                className="h-8 max-w-[180px] gap-1 px-2 text-sm font-medium"
              >
                <FolderKanban className="h-4 w-4 shrink-0" />
                <span className="truncate">
                  {projectSlug ?? t("Tenant.SelectProject", "Select project")}
                </span>
                <ChevronsUpDown className="h-3.5 w-3.5 shrink-0 opacity-50" />
              </Button>
            </DropdownMenuTrigger>
            <DropdownMenuContent align="start" className="w-64">
              <DropdownMenuLabel>
                {t("Tenant.Projects", "Projects")}
              </DropdownMenuLabel>
              <DropdownMenuSeparator />
              {(projects.data?.items ?? []).map((item) => (
                <DropdownMenuItem
                  key={item.id}
                  onClick={() =>
                    navigateToTenant(`o/${organizationSlug}/p/${item.slug}/`)
                  }
                >
                  <span className="flex-1 truncate">{item.name}</span>
                  {item.slug === projectSlug && <Check className="h-4 w-4" />}
                </DropdownMenuItem>
              ))}
              <DropdownMenuSeparator />
              <DropdownMenuItem
                onClick={() => navigateToTenant(`o/${organizationSlug}`)}
              >
                {t("Tenant.ViewAllProjects", "View all projects")}
              </DropdownMenuItem>
            </DropdownMenuContent>
          </DropdownMenu>
        </>
      )}
    </div>
  );
}
