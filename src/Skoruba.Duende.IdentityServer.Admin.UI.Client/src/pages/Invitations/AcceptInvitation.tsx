import React, { useState } from "react";
import { CheckCircle2, Mail, UserCircle2, XCircle } from "lucide-react";
import { useTranslation } from "react-i18next";
import { useNavigate, useSearchParams } from "react-router-dom";
import Page from "@/components/Page/Page";
import { Button } from "@/components/ui/button";
import { useAuth } from "@/contexts/AuthContext";
import { useAcceptInvitation } from "@/services/TenancyService";
import { Organization } from "@/models/Tenancy/TenancyModels";
import { organizationPath, OrganizationsUrl } from "@/routing/Urls";

/**
 * Redeems an organization invitation link.
 *
 * Deliberately not automatic on page load. The invitation is bound to the
 * e-mail it was addressed to, so the user has to be able to see which account
 * they are about to redeem it with and sign in as someone else if it is the
 * wrong one. It also keeps link scanners and prefetchers from silently
 * consuming a single-use token.
 */
const AcceptInvitation: React.FC = () => {
  const { t } = useTranslation();
  const navigate = useNavigate();
  const { user } = useAuth();
  const [searchParams] = useSearchParams();

  const acceptInvitation = useAcceptInvitation();

  const token = searchParams.get("token") ?? "";

  const [organization, setOrganization] = useState<Organization | null>(null);
  const [error, setError] = useState<string | null>(null);

  const accept = async () => {
    setError(null);

    try {
      setOrganization(await acceptInvitation.mutateAsync(token));
    } catch {
      // The server answers every failure - unknown, expired, revoked, already
      // used, wrong account - with one message, so that a probe cannot tell
      // them apart. Repeat that single message here.
      setError(
        t(
          "Invitations.Failed",
          "This invitation is no longer valid. Ask an organization owner to send a new one.",
        ),
      );
    }
  };

  if (organization) {
    return (
      <Page
        title={t("Invitations.AcceptedTitle", "Invitation accepted")}
        icon={CheckCircle2}
        accentKind="identity"
      >
        <div className="max-w-xl space-y-5">
          <p className="text-sm text-muted-foreground">
            {t("Invitations.AcceptedDescription", {
              organization: organization.name,
              defaultValue: "You are now a member of {{organization}}.",
            })}
          </p>

          <Button onClick={() => navigate(organizationPath(organization.slug))}>
            {t("Invitations.GoToOrganization", "Go to organization")}
          </Button>
        </div>
      </Page>
    );
  }

  if (!token) {
    return (
      <Page
        title={t("Invitations.PageTitle", "Accept invitation")}
        icon={XCircle}
        accentKind="identity"
      >
        <div className="max-w-xl space-y-5">
          <p className="text-sm text-destructive">
            {t(
              "Invitations.MissingToken",
              "This link is missing its invitation token. Open the link exactly as it was sent to you.",
            )}
          </p>

          <Button variant="secondary" onClick={() => navigate(OrganizationsUrl)}>
            {t("Invitations.BackToOrganizations", "Back to organizations")}
          </Button>
        </div>
      </Page>
    );
  }

  return (
    <Page
      title={t("Invitations.PageTitle", "Accept invitation")}
      description={t(
        "Invitations.PageDescription",
        "You have been invited to join an organization.",
      )}
      icon={Mail}
      accentKind="identity"
    >
      <div className="max-w-xl space-y-5">
        <div className="flex items-center gap-3 rounded-lg border p-4">
          <UserCircle2 className="h-5 w-5 shrink-0 text-muted-foreground" />
          <div className="min-w-0">
            <p className="text-sm font-medium">
              {t("Invitations.AcceptingAs", "Accepting as")} {user?.userName}
            </p>
            <p className="text-xs text-muted-foreground">
              {t(
                "Invitations.AccountHint",
                "An invitation can only be redeemed by the account whose e-mail it was sent to. Sign in as that person if this is not the right account.",
              )}
            </p>
          </div>
        </div>

        {error && <p className="text-sm text-destructive">{error}</p>}

        <div className="flex gap-3">
          <Button onClick={accept} disabled={acceptInvitation.isPending}>
            {t("Invitations.Accept", "Accept invitation")}
          </Button>
          <Button variant="secondary" onClick={() => navigate(OrganizationsUrl)}>
            {t("Actions.Cancel", "Cancel")}
          </Button>
        </div>
      </div>
    </Page>
  );
};

export default AcceptInvitation;
