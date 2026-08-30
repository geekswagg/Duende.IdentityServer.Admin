import React, { useState } from "react";
import { Copy, Mail, Trash2, Users } from "lucide-react";
import { useTranslation } from "react-i18next";
import Page from "@/components/Page/Page";
import Loading from "@/components/Loading/Loading";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Badge } from "@/components/ui/badge";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { useToast } from "@/components/ui/use-toast";
import {
  useCreateInvitation,
  useOrganizationMembers,
  useRemoveMember,
  useUpdateMemberRole,
} from "@/services/TenancyService";
import { useTenant } from "@/contexts/TenantContext";
import { OrganizationRole, roleLabel } from "@/models/Tenancy/TenancyModels";
import { getBaseHref } from "@/lib/utils";
import { AcceptInvitationUrl } from "@/routing/Urls";

const PAGE_SIZE = 50;

/**
 * The link the invitee actually opens. Built from the token because the token by
 * itself is not something a person can act on.
 */
const invitationLink = (token: string): string =>
  `${window.location.origin}${getBaseHref()}${AcceptInvitationUrl.replace(/^\//, "")}?token=${encodeURIComponent(token)}`;

const ROLES = [
  OrganizationRole.Member,
  OrganizationRole.Admin,
  OrganizationRole.Owner,
];

const Members: React.FC = () => {
  const { t } = useTranslation();
  const { toast } = useToast();
  const { organizationSlug, organization, canManageOrganization } = useTenant();

  const members = useOrganizationMembers(organizationSlug, 0, PAGE_SIZE);
  const updateRole = useUpdateMemberRole(organizationSlug);
  const removeMember = useRemoveMember(organizationSlug);
  const createInvitation = useCreateInvitation(organizationSlug);

  const [inviteEmail, setInviteEmail] = useState("");
  const [inviteRole, setInviteRole] = useState<OrganizationRole>(
    OrganizationRole.Member,
  );
  // The raw token comes back once and is never retrievable again, so it is held
  // in view until the admin has copied or sent it.
  const [issuedToken, setIssuedToken] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const invite = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    setIssuedToken(null);

    try {
      const created = await createInvitation.mutateAsync({
        email: inviteEmail.trim(),
        role: inviteRole,
      });

      setIssuedToken(created.token);
      setInviteEmail("");

      toast({
        title: t("Members.Invited", "Invitation created"),
        description: created.invitation.email,
      });
    } catch {
      setError(
        t(
          "Members.InviteFailed",
          "The invitation could not be created. That person may already be a member.",
        ),
      );
    }
  };

  const changeRole = async (userId: string, role: OrganizationRole) => {
    try {
      await updateRole.mutateAsync({ userId, role });
    } catch {
      toast({
        title: t("Members.RoleChangeFailed", "The role could not be changed"),
        description: t(
          "Members.LastOwnerHint",
          "An organization must always keep at least one owner.",
        ),
        variant: "destructive",
      });
    }
  };

  const remove = async (userId: string) => {
    try {
      await removeMember.mutateAsync(userId);
    } catch {
      toast({
        title: t("Members.RemoveFailed", "The member could not be removed"),
        description: t(
          "Members.LastOwnerHint",
          "An organization must always keep at least one owner.",
        ),
        variant: "destructive",
      });
    }
  };

  const items = members.data?.items ?? [];

  return (
    <Page
      title={t("Members.PageTitle", "Members")}
      description={
        organization
          ? t("Members.PageDescription", {
              organization: organization.name,
              defaultValue: "People who can access {{organization}}.",
            })
          : undefined
      }
      icon={Users}
      accentKind="identity"
    >
      {canManageOrganization && (
        <form
          onSubmit={invite}
          className="mb-6 flex flex-col gap-3 rounded-lg border p-4 md:flex-row md:items-end"
        >
          <div className="flex-1 space-y-2">
            <Label htmlFor="invite-email">
              {t("Members.InviteEmail", "Invite by e-mail")}
            </Label>
            <Input
              id="invite-email"
              type="email"
              required
              value={inviteEmail}
              onChange={(event) => setInviteEmail(event.target.value)}
              placeholder="person@example.com"
            />
          </div>

          <div className="w-full space-y-2 md:w-48">
            <Label htmlFor="invite-role">{t("Members.Role", "Role")}</Label>
            <Select
              value={String(inviteRole)}
              onValueChange={(value) => setInviteRole(Number(value))}
            >
              <SelectTrigger id="invite-role">
                <SelectValue />
              </SelectTrigger>
              <SelectContent>
                {ROLES.map((role) => (
                  <SelectItem key={role} value={String(role)}>
                    {roleLabel(role)}
                  </SelectItem>
                ))}
              </SelectContent>
            </Select>
          </div>

          <Button type="submit" disabled={createInvitation.isPending}>
            <Mail className="mr-2 h-4 w-4" />
            {t("Members.SendInvite", "Invite")}
          </Button>
        </form>
      )}

      {error && <p className="mb-4 text-sm text-destructive">{error}</p>}

      {issuedToken && (
        <div className="mb-6 rounded-lg border border-amber-500/40 bg-amber-500/5 p-4">
          <p className="text-sm font-medium">
            {t("Members.TokenOnceTitle", "Copy this invitation link now")}
          </p>
          <p className="mt-1 text-xs text-muted-foreground">
            {t(
              "Members.TokenOnceHint",
              "The token is stored only as a hash and cannot be shown again. Send this link to the invitee; it can only be redeemed by the address it was sent to.",
            )}
          </p>
          <div className="mt-3 flex items-center gap-2">
            <code className="flex-1 overflow-x-auto rounded bg-muted px-3 py-2 text-xs">
              {invitationLink(issuedToken)}
            </code>
            <Button
              type="button"
              variant="secondary"
              onClick={() => {
                navigator.clipboard?.writeText(invitationLink(issuedToken));
                toast({ title: t("Members.LinkCopied", "Invitation link copied") });
              }}
            >
              <Copy className="h-4 w-4" />
            </Button>
          </div>
        </div>
      )}

      {members.isLoading ? (
        <Loading fullscreen />
      ) : (
        <Table>
          <TableHeader>
            <TableRow>
              <TableHead>{t("Members.User", "User")}</TableHead>
              <TableHead>{t("Common.Email", "E-mail")}</TableHead>
              <TableHead>{t("Members.Role", "Role")}</TableHead>
              {canManageOrganization && (
                <TableHead className="w-16 text-right">
                  {t("Common.Actions", "Actions")}
                </TableHead>
              )}
            </TableRow>
          </TableHeader>
          <TableBody>
            {items.map((member) => (
              <TableRow key={member.userId}>
                <TableCell className="font-medium">
                  {member.userName ?? member.userId}
                </TableCell>
                <TableCell className="text-muted-foreground">
                  {member.email}
                </TableCell>
                <TableCell>
                  {canManageOrganization ? (
                    <Select
                      value={String(member.role)}
                      onValueChange={(value) =>
                        changeRole(member.userId, Number(value))
                      }
                    >
                      <SelectTrigger className="w-36">
                        <SelectValue />
                      </SelectTrigger>
                      <SelectContent>
                        {ROLES.map((role) => (
                          <SelectItem key={role} value={String(role)}>
                            {roleLabel(role)}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                  ) : (
                    <Badge variant="secondary">{roleLabel(member.role)}</Badge>
                  )}
                </TableCell>
                {canManageOrganization && (
                  <TableCell className="text-right">
                    <Button
                      variant="ghost"
                      size="sm"
                      onClick={() => remove(member.userId)}
                      aria-label={t("Members.Remove", "Remove member")}
                    >
                      <Trash2 className="h-4 w-4 text-destructive" />
                    </Button>
                  </TableCell>
                )}
              </TableRow>
            ))}
          </TableBody>
        </Table>
      )}
    </Page>
  );
};

export default Members;
