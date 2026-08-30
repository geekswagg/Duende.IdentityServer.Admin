import React, { useState } from "react";
import { FolderKanban } from "lucide-react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import Page from "@/components/Page/Page";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import { useCreateProject } from "@/services/TenancyService";
import { useTenant } from "@/contexts/TenantContext";
import { organizationPath } from "@/routing/Urls";
import { navigateToTenant } from "@/routing/TenantLocation";
import { useToast } from "@/components/ui/use-toast";

const SLUG_PATTERN = /^[a-z0-9]+(-[a-z0-9]+)*$/;

const ENVIRONMENTS = ["development", "staging", "production"];

const suggestSlug = (name: string): string =>
  name
    .trim()
    .toLowerCase()
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/-{2,}/g, "-")
    .replace(/^-|-$/g, "");

const ProjectCreate: React.FC = () => {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { toast } = useToast();
  const { organizationSlug } = useTenant();
  const createProject = useCreateProject(organizationSlug);

  const [name, setName] = useState("");
  const [slug, setSlug] = useState("");
  const [slugTouched, setSlugTouched] = useState(false);
  const [description, setDescription] = useState("");
  const [environment, setEnvironment] = useState("development");
  const [error, setError] = useState<string | null>(null);

  const effectiveSlug = slugTouched ? slug : suggestSlug(name);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);

    if (!name.trim()) {
      setError(t("Projects.NameRequired", "A name is required."));
      return;
    }

    if (effectiveSlug && !SLUG_PATTERN.test(effectiveSlug)) {
      setError(
        t(
          "Projects.SlugInvalid",
          "The identifier may contain lowercase letters, digits and single hyphens only.",
        ),
      );
      return;
    }

    try {
      const created = await createProject.mutateAsync({
        name: name.trim(),
        slug: slugTouched ? slug.trim() : undefined,
        description: description.trim() || undefined,
        environment,
      });

      toast({
        title: t("Projects.Created", "Project created"),
        description: created.name,
      });

      // Enter the new project, which remounts the app under its basename.
      navigateToTenant(`o/${organizationSlug}/p/${created.slug}/`);
    } catch {
      setError(
        t(
          "Projects.CreateFailed",
          "The project could not be created. The identifier may already be used in this organization.",
        ),
      );
    }
  };

  return (
    <Page
      title={t("Projects.CreateTitle", "New project")}
      description={t(
        "Projects.CreateDescription",
        "Applications and resources created inside a project are visible only within it.",
      )}
      icon={FolderKanban}
      accentKind="management"
    >
      <form onSubmit={submit} className="max-w-xl space-y-5">
        <div className="space-y-2">
          <Label htmlFor="project-name">{t("Common.Name", "Name")}</Label>
          <Input
            id="project-name"
            value={name}
            onChange={(event) => setName(event.target.value)}
            placeholder="Storefront"
            autoFocus
          />
        </div>

        <div className="space-y-2">
          <Label htmlFor="project-slug">
            {t("Projects.Slug", "URL identifier")}
          </Label>
          <Input
            id="project-slug"
            value={effectiveSlug}
            onChange={(event) => {
              setSlugTouched(true);
              setSlug(event.target.value);
            }}
            placeholder="storefront"
          />
          <p className="text-xs text-muted-foreground">
            <code>
              /o/{organizationSlug}/p/{effectiveSlug || "your-project"}
            </code>
          </p>
        </div>

        <div className="space-y-2">
          <Label htmlFor="project-environment">
            {t("Projects.Environment", "Environment")}
          </Label>
          <Select value={environment} onValueChange={setEnvironment}>
            <SelectTrigger id="project-environment">
              <SelectValue />
            </SelectTrigger>
            <SelectContent>
              {ENVIRONMENTS.map((value) => (
                <SelectItem key={value} value={value}>
                  {value}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
        </div>

        <div className="space-y-2">
          <Label htmlFor="project-description">
            {t("Common.Description", "Description")}
          </Label>
          <Textarea
            id="project-description"
            value={description}
            onChange={(event) => setDescription(event.target.value)}
            rows={3}
          />
        </div>

        {error && <p className="text-sm text-destructive">{error}</p>}

        <div className="flex gap-3">
          <Button type="submit" disabled={createProject.isPending}>
            {t("Actions.Create", "Create")}
          </Button>
          <Button
            type="button"
            variant="secondary"
            onClick={() => navigate(organizationPath(organizationSlug!))}
          >
            {t("Actions.Cancel", "Cancel")}
          </Button>
        </div>
      </form>
    </Page>
  );
};

export default ProjectCreate;
