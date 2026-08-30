// Copyright (c) Jan Škoruba. All Rights Reserved.
// Licensed under the Apache License, Version 2.0.

using System;
using System.Linq;
using System.Threading.Tasks;
using Duende.IdentityServer.EntityFramework.Entities;
using Duende.IdentityServer.EntityFramework.Options;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Admin.Storage.Tenancy;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Repositories;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Repositories.Interfaces;
using Skoruba.Duende.IdentityServer.Admin.EntityFramework.Shared.DbContexts;
using Xunit;

namespace Skoruba.Duende.IdentityServer.Admin.UnitTests.Tenancy
{
    /// <summary>
    /// Proves that the tenant query filters actually confine data to a project.
    /// </summary>
    /// <remarks>
    /// Row-level tenancy is only as good as its filters, and a filter that silently
    /// stops applying looks exactly like a filter that works until someone reads
    /// another tenant's data. These tests assert the negative case - that data from
    /// another project is invisible - rather than only that the happy path returns rows.
    /// </remarks>
    public class TenantIsolationTests
    {
        private static readonly Guid ProjectA = Guid.Parse("11111111-1111-1111-1111-111111111111");
        private static readonly Guid ProjectB = Guid.Parse("22222222-2222-2222-2222-222222222222");

        /// <summary>
        /// Builds a context over a named in-memory store so several contexts in one
        /// test can share data while carrying different tenant scopes.
        /// </summary>
        private static IdentityServerConfigurationDbContext GetDbContext(string databaseName, TenantContext tenantContext)
        {
            var services = new ServiceCollection();

            services.AddSingleton(new ConfigurationStoreOptions());
            services.AddSingleton(new OperationalStoreOptions());
            services.AddSingleton<ITenantContext>(tenantContext);
            services.AddDbContext<IdentityServerConfigurationDbContext>(builder =>
                builder.UseInMemoryDatabase(databaseName));

            return services.BuildServiceProvider().GetRequiredService<IdentityServerConfigurationDbContext>();
        }

        private static TenantContext ScopedTo(Guid projectId)
        {
            var context = new TenantContext();
            context.SetProject(Guid.NewGuid(), "org", projectId, "project", null);

            return context;
        }

        private static Client NewClient(string clientId) => new()
        {
            ClientId = clientId,
            ClientName = clientId
        };

        [Fact]
        public async Task Inserting_A_Client_In_A_Project_Scope_Stamps_The_Owning_Project()
        {
            var database = Guid.NewGuid().ToString();
            var context = GetDbContext(database, ScopedTo(ProjectA));

            var client = NewClient("stamped-client");
            await context.Clients.AddAsync(client);
            await context.SaveChangesAsync();

            context.GetOwningProjectId(client).Should().Be(ProjectA);
        }

        [Fact]
        public async Task A_Project_Cannot_See_Clients_Belonging_To_Another_Project()
        {
            var database = Guid.NewGuid().ToString();

            var contextA = GetDbContext(database, ScopedTo(ProjectA));
            await contextA.Clients.AddAsync(NewClient("client-in-a"));
            await contextA.SaveChangesAsync();

            var contextB = GetDbContext(database, ScopedTo(ProjectB));
            await contextB.Clients.AddAsync(NewClient("client-in-b"));
            await contextB.SaveChangesAsync();

            var seenByA = await GetDbContext(database, ScopedTo(ProjectA)).Clients.Select(x => x.ClientId).ToListAsync();
            var seenByB = await GetDbContext(database, ScopedTo(ProjectB)).Clients.Select(x => x.ClientId).ToListAsync();

            seenByA.Should().BeEquivalentTo(new[] { "client-in-a" });
            seenByB.Should().BeEquivalentTo(new[] { "client-in-b" });
        }

        [Fact]
        public async Task A_Repository_Lookup_By_Id_Does_Not_Cross_Projects()
        {
            var database = Guid.NewGuid().ToString();

            var contextB = GetDbContext(database, ScopedTo(ProjectB));
            var clientInB = NewClient("client-in-b");
            await contextB.Clients.AddAsync(clientInB);
            await contextB.SaveChangesAsync();

            // The id is an integer and therefore trivially guessable from another
            // tenant, which is exactly the case the filter has to defeat.
            IClientRepository repositoryInA = new ClientRepository<IdentityServerConfigurationDbContext>(
                GetDbContext(database, ScopedTo(ProjectA)));

            var result = await repositoryInA.GetClientAsync(clientInB.Id);

            result.Should().BeNull();
        }

        [Fact]
        public async Task A_Client_Secret_Cannot_Be_Read_By_Id_From_Another_Project()
        {
            var database = Guid.NewGuid().ToString();

            var contextB = GetDbContext(database, ScopedTo(ProjectB));
            var clientInB = NewClient("client-with-secret");
            await contextB.Clients.AddAsync(clientInB);
            await contextB.SaveChangesAsync();

            var secret = new ClientSecret { Client = clientInB, Value = "super-secret", Type = "SharedSecret" };
            await contextB.ClientSecrets.AddAsync(secret);
            await contextB.SaveChangesAsync();

            IClientRepository repositoryInA = new ClientRepository<IdentityServerConfigurationDbContext>(
                GetDbContext(database, ScopedTo(ProjectA)));

            // Reads the child table directly by primary key, bypassing the client.
            var result = await repositoryInA.GetClientSecretAsync(secret.Id);

            result.Should().BeNull();
        }

        [Fact]
        public async Task An_Unscoped_Context_Sees_Every_Project()
        {
            var database = Guid.NewGuid().ToString();

            var contextA = GetDbContext(database, ScopedTo(ProjectA));
            await contextA.Clients.AddAsync(NewClient("client-in-a"));
            await contextA.SaveChangesAsync();

            var contextB = GetDbContext(database, ScopedTo(ProjectB));
            await contextB.Clients.AddAsync(NewClient("client-in-b"));
            await contextB.SaveChangesAsync();

            // This is the mode the IdentityServer runtime and the migration tooling
            // run in; if it were filtered, token issuance would break.
            var unscoped = GetDbContext(database, new TenantContext());

            var all = await unscoped.Clients.Select(x => x.ClientId).ToListAsync();

            all.Should().BeEquivalentTo(new[] { "client-in-a", "client-in-b" });
        }

        [Fact]
        public async Task An_Update_Cannot_Move_A_Client_Into_Another_Project()
        {
            var database = Guid.NewGuid().ToString();

            var contextA = GetDbContext(database, ScopedTo(ProjectA));
            var client = NewClient("pinned-client");
            await contextA.Clients.AddAsync(client);
            await contextA.SaveChangesAsync();

            // Simulate a caller that tampers with the owning project on the way out.
            var editing = GetDbContext(database, ScopedTo(ProjectA));
            var tracked = await editing.Clients.SingleAsync(x => x.ClientId == "pinned-client");
            editing.SetOwningProjectId(tracked, ProjectB);
            tracked.ClientName = "renamed";
            await editing.SaveChangesAsync();

            var reread = GetDbContext(database, ScopedTo(ProjectA));
            var stillInA = await reread.Clients.SingleOrDefaultAsync(x => x.ClientId == "pinned-client");

            stillInA.Should().NotBeNull();
            stillInA.ClientName.Should().Be("renamed");
        }

        [Fact]
        public async Task Api_Resources_Scopes_And_Identity_Resources_Are_Filtered_Too()
        {
            var database = Guid.NewGuid().ToString();

            var contextB = GetDbContext(database, ScopedTo(ProjectB));
            await contextB.ApiResources.AddAsync(new ApiResource { Name = "api-in-b" });
            await contextB.ApiScopes.AddAsync(new ApiScope { Name = "scope-in-b" });
            await contextB.IdentityResources.AddAsync(new IdentityResource { Name = "identity-in-b" });
            await contextB.SaveChangesAsync();

            var contextA = GetDbContext(database, ScopedTo(ProjectA));

            (await contextA.ApiResources.CountAsync()).Should().Be(0);
            (await contextA.ApiScopes.CountAsync()).Should().Be(0);
            (await contextA.IdentityResources.CountAsync()).Should().Be(0);
        }
    }
}
