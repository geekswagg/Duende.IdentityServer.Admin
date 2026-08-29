/**
 * Client-side shapes for the tenancy API. These mirror the server DTOs rather
 * than reusing the generated client's types directly, so the pages stay readable
 * and are not re-written every time the API client is regenerated.
 */

/**
 * Ordered so that a numeric comparison reads as "at least this much authority",
 * matching the server-side enum.
 */
export enum OrganizationRole {
  Member = 0,
  Admin = 1,
  Owner = 2,
}

export enum InvitationStatus {
  Pending = 0,
  Accepted = 1,
  Revoked = 2,
  Expired = 3,
}

export interface Organization {
  id: string;
  slug: string;
  name: string;
  description?: string;
  isActive: boolean;
  createdAt: string;
  updatedAt?: string;
  /** Null when a platform operator is viewing an organization they do not belong to. */
  currentUserRole?: OrganizationRole | null;
  projectCount: number;
  memberCount: number;
}

export interface OrganizationsData {
  items: Organization[];
  totalCount: number;
}

export interface Project {
  id: string;
  organizationId: string;
  slug: string;
  name: string;
  description?: string;
  environment?: string;
  isActive: boolean;
  createdAt: string;
  updatedAt?: string;
  applicationCount: number;
}

export interface ProjectsData {
  items: Project[];
  totalCount: number;
}

export interface OrganizationMember {
  organizationId: string;
  userId: string;
  userName?: string;
  email?: string;
  role: OrganizationRole;
  createdAt: string;
}

export interface OrganizationMembersData {
  items: OrganizationMember[];
  totalCount: number;
}

export interface OrganizationInvitation {
  id: string;
  organizationId: string;
  email: string;
  role: OrganizationRole;
  status: InvitationStatus;
  expiresAt: string;
  createdAt: string;
  acceptedAt?: string;
}

/**
 * The raw token is only ever returned here, at creation time. It is not stored in
 * a readable form, so it cannot be shown again later.
 */
export interface OrganizationInvitationCreated {
  invitation: OrganizationInvitation;
  token: string;
}

export interface Branding {
  productName: string;
  shortName: string;
  companyName?: string;
  logoUrl?: string;
  logoDarkUrl?: string;
  faviconUrl?: string;
  primaryColor?: string;
  supportEmail?: string;
  docsUrl?: string;
  termsUrl?: string;
  privacyUrl?: string;
  showPoweredBy: boolean;
}

export const roleLabel = (role: OrganizationRole): string => {
  switch (role) {
    case OrganizationRole.Owner:
      return "Owner";
    case OrganizationRole.Admin:
      return "Admin";
    default:
      return "Member";
  }
};

/** True when the role is at least the required level. */
export const hasRole = (
  role: OrganizationRole | null | undefined,
  required: OrganizationRole,
): boolean => role !== null && role !== undefined && role >= required;
