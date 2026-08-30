import React, { useState } from "react";
import { Building2, PlusCircle, Search, Users, FolderKanban } from "lucide-react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import Page from "@/components/Page/Page";
import Loading from "@/components/Loading/Loading";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent } from "@/components/Card/Card";
import { useOrganizations } from "@/services/TenancyService";
import { organizationPath, OrganizationCreateUrl } from "@/routing/Urls";
import { roleLabel } from "@/models/Tenancy/TenancyModels";

const PAGE_SIZE = 24;

/**
 * The landing screen. A user with no organization sees the empty state and can
 * create one; everyone else picks the organization they want to work in.
 */
const Organizations: React.FC = () => {
  const { t } = useTranslation();
  const navigate = useNavigate();

  const [inputValue, setInputValue] = useState("");
  const [searchTerm, setSearchTerm] = useState("");

  const organizations = useOrganizations(searchTerm, 0, PAGE_SIZE);

  const search = () => setSearchTerm(inputValue.trim());

  const headerActions = (
    <div className="flex flex-col space-y-3 md:flex-row md:items-center md:space-x-3 md:space-y-0">
      <Button onClick={() => navigate(OrganizationCreateUrl)}>
        <PlusCircle className="mr-2 h-4 w-4" />
        {t("Organizations.AddNew", "New organization")}
      </Button>

      <div className="relative w-full md:w-72">
        <Input
          type="text"
          placeholder={t("Organizations.SearchPlaceholder", "Search organizations")}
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

  const items = organizations.data?.items ?? [];

  return (
    <Page
      title={t("Organizations.PageTitle", "Organizations")}
      description={t(
        "Organizations.PageDescription",
        "Each organization owns its own projects, applications and members.",
      )}
      icon={Building2}
      accentKind="management"
      topSection={headerActions}
    >
      {organizations.isLoading ? (
        <Loading fullscreen />
      ) : items.length === 0 ? (
        <div className="flex flex-col items-center justify-center gap-3 py-16 text-center">
          <Building2 className="h-10 w-10 text-muted-foreground" />
          <p className="text-sm text-muted-foreground">
            {searchTerm
              ? t("Organizations.NoResults", "No organizations match that search.")
              : t(
                  "Organizations.Empty",
                  "You are not a member of any organization yet.",
                )}
          </p>
          {!searchTerm && (
            <Button onClick={() => navigate(OrganizationCreateUrl)}>
              <PlusCircle className="mr-2 h-4 w-4" />
              {t("Organizations.CreateFirst", "Create your first organization")}
            </Button>
          )}
        </div>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {items.map((organization) => (
            <Card
              key={organization.id}
              className="cursor-pointer transition-colors hover:border-primary/50"
              onClick={() => navigate(organizationPath(organization.slug))}
            >
              <CardContent className="space-y-3 p-5">
                <div className="flex items-start justify-between gap-3">
                  <div className="min-w-0">
                    <p className="truncate font-medium">{organization.name}</p>
                    <p className="truncate text-xs text-muted-foreground">
                      /{organization.slug}
                    </p>
                  </div>
                  {organization.currentUserRole !== null &&
                    organization.currentUserRole !== undefined && (
                      <Badge variant="secondary">
                        {roleLabel(organization.currentUserRole)}
                      </Badge>
                    )}
                </div>

                {organization.description && (
                  <p className="line-clamp-2 text-sm text-muted-foreground">
                    {organization.description}
                  </p>
                )}

                <div className="flex items-center gap-4 text-xs text-muted-foreground">
                  <span className="flex items-center gap-1">
                    <FolderKanban className="h-3.5 w-3.5" />
                    {organization.projectCount}
                  </span>
                  <span className="flex items-center gap-1">
                    <Users className="h-3.5 w-3.5" />
                    {organization.memberCount}
                  </span>
                  {!organization.isActive && (
                    <Badge variant="outline">
                      {t("Organizations.Inactive", "Inactive")}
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

export default Organizations;
