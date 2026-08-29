import React, { useState } from "react";
import { Building2 } from "lucide-react";
import { useTranslation } from "react-i18next";
import { useNavigate } from "react-router-dom";
import Page from "@/components/Page/Page";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Textarea } from "@/components/ui/textarea";
import { useCreateOrganization } from "@/services/TenancyService";
import { organizationPath, OrganizationsUrl } from "@/routing/Urls";
import { useToast } from "@/components/ui/use-toast";

/** Mirrors the server-side rule so the user is told before the round trip. */
const SLUG_PATTERN = /^[a-z0-9]+(-[a-z0-9]+)*$/;

const suggestSlug = (name: string): string =>
  name
    .trim()
    .toLowerCase()
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/-{2,}/g, "-")
    .replace(/^-|-$/g, "");

const OrganizationCreate: React.FC = () => {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { toast } = useToast();
  const createOrganization = useCreateOrganization();

  const [name, setName] = useState("");
  const [slug, setSlug] = useState("");
  // Once the user edits the slug we stop overwriting it from the name.
  const [slugTouched, setSlugTouched] = useState(false);
  const [description, setDescription] = useState("");
  const [error, setError] = useState<string | null>(null);

  const effectiveSlug = slugTouched ? slug : suggestSlug(name);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);

    if (!name.trim()) {
      setError(t("Organizations.NameRequired", "A name is required."));
      return;
    }

    if (effectiveSlug && !SLUG_PATTERN.test(effectiveSlug)) {
      setError(
        t(
          "Organizations.SlugInvalid",
          "The identifier may contain lowercase letters, digits and single hyphens only.",
        ),
      );
      return;
    }

    try {
      const created = await createOrganization.mutateAsync({
        name: name.trim(),
        slug: slugTouched ? slug.trim() : undefined,
        description: description.trim() || undefined,
      });

      toast({
        title: t("Organizations.Created", "Organization created"),
        description: created.name,
      });

      navigate(organizationPath(created.slug));
    } catch {
      setError(
        t(
          "Organizations.CreateFailed",
          "The organization could not be created. The identifier may already be taken.",
        ),
      );
    }
  };

  return (
    <Page
      title={t("Organizations.CreateTitle", "New organization")}
      description={t(
        "Organizations.CreateDescription",
        "An organization groups your projects and the people who can manage them. You become its first owner.",
      )}
      icon={Building2}
      accentKind="management"
    >
      <form onSubmit={submit} className="max-w-xl space-y-5">
        <div className="space-y-2">
          <Label htmlFor="organization-name">{t("Common.Name", "Name")}</Label>
          <Input
            id="organization-name"
            value={name}
            onChange={(event) => setName(event.target.value)}
            placeholder="Acme Corporation"
            autoFocus
          />
        </div>

        <div className="space-y-2">
          <Label htmlFor="organization-slug">
            {t("Organizations.Slug", "URL identifier")}
          </Label>
          <Input
            id="organization-slug"
            value={effectiveSlug}
            onChange={(event) => {
              setSlugTouched(true);
              setSlug(event.target.value);
            }}
            placeholder="acme"
          />
          <p className="text-xs text-muted-foreground">
            {t(
              "Organizations.SlugHint",
              "Appears in every link to this organization and cannot be changed afterwards.",
            )}{" "}
            <code>/o/{effectiveSlug || "your-org"}</code>
          </p>
        </div>

        <div className="space-y-2">
          <Label htmlFor="organization-description">
            {t("Common.Description", "Description")}
          </Label>
          <Textarea
            id="organization-description"
            value={description}
            onChange={(event) => setDescription(event.target.value)}
            rows={3}
          />
        </div>

        {error && <p className="text-sm text-destructive">{error}</p>}

        <div className="flex gap-3">
          <Button type="submit" disabled={createOrganization.isPending}>
            {t("Actions.Create", "Create")}
          </Button>
          <Button
            type="button"
            variant="secondary"
            onClick={() => navigate(OrganizationsUrl)}
          >
            {t("Actions.Cancel", "Cancel")}
          </Button>
        </div>
      </form>
    </Page>
  );
};

export default OrganizationCreate;
