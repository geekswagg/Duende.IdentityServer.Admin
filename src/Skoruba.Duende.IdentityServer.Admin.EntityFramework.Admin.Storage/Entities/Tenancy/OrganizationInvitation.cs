// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Entities.Tenancy;

/// <summary>
/// A pending offer of membership in an organization, addressed to an e-mail rather
/// than to a user id so that people who have not signed up yet can be invited.
/// </summary>
public class OrganizationInvitation
{
    public Guid Id { get; set; }

    public Guid OrganizationId { get; set; }

    public Organization Organization { get; set; }

    public string Email { get; set; }

    public OrganizationRole Role { get; set; }

    /// <summary>
    /// SHA-256 of the invitation token. The raw token is shown to the inviter and
    /// mailed to the invitee exactly once and is never persisted, so a database
    /// leak cannot be replayed into organization access.
    /// </summary>
    public string TokenHash { get; set; }

    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;

    public DateTime ExpiresAt { get; set; }

    public string InvitedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? AcceptedAt { get; set; }

    public string AcceptedByUserId { get; set; }
}
