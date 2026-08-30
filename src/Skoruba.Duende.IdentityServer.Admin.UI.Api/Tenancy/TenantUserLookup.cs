// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Dtos.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.BusinessLogic.Services.Interfaces;

namespace Skoruba.Duende.IdentityServer.Admin.UI.Api.Tenancy
{
    /// <summary>
    /// Reads member display details out of ASP.NET Core Identity.
    /// </summary>
    public class TenantUserLookup<TUser, TKey> : ITenantUserLookup
        where TUser : IdentityUser<TKey>
        where TKey : IEquatable<TKey>
    {
        private readonly UserManager<TUser> _userManager;

        public TenantUserLookup(UserManager<TUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<Dictionary<string, TenantUserInfo>> GetUsersAsync(IReadOnlyCollection<string> userIds)
        {
            if (userIds == null || userIds.Count == 0)
            {
                return new Dictionary<string, TenantUserInfo>();
            }

            // Memberships store the id as a string because the identity key type is a
            // generic parameter here; convert once and query the whole page in one go
            // rather than calling FindByIdAsync per member.
            var keys = new List<TKey>(userIds.Count);

            foreach (var userId in userIds)
            {
                if (TryConvertKey(userId, out var key))
                {
                    keys.Add(key);
                }
            }

            if (keys.Count == 0)
            {
                return new Dictionary<string, TenantUserInfo>();
            }

            var users = await _userManager.Users
                .Where(x => keys.Contains(x.Id))
                .Select(x => new TenantUserInfo
                {
                    UserId = x.Id.ToString(),
                    UserName = x.UserName,
                    Email = x.Email
                })
                .ToListAsync();

            return users.ToDictionary(x => x.UserId, x => x);
        }

        public async Task<string> FindUserIdByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return null;
            }

            var user = await _userManager.FindByEmailAsync(email);

            return user?.Id.ToString();
        }

        private static bool TryConvertKey(string value, out TKey key)
        {
            key = default;

            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            // Guid is a common identity key type and is not IConvertible, so it needs
            // its own branch before falling back to the numeric and string conversions.
            if (typeof(TKey) == typeof(Guid))
            {
                if (!Guid.TryParse(value, out var guid))
                {
                    return false;
                }

                key = (TKey)(object)guid;
                return true;
            }

            try
            {
                key = (TKey)Convert.ChangeType(value, typeof(TKey));
                return true;
            }
            catch (Exception exception) when (exception is InvalidCastException or FormatException or OverflowException)
            {
                // A membership row holding an id that does not parse as the identity key
                // type is stale data, not a reason to fail the whole member listing.
                return false;
            }
        }
    }
}
