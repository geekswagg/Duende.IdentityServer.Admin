using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Skoruba.Duende.IdentityServer.Admin.EntityFramework.SqlServer.Migrations.IdentityServerConfiguration
{
    /// <inheritdoc />
    public partial class TenantOwnership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId",
                table: "IdentityResources",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId",
                table: "Clients",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId",
                table: "ApiScopes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId",
                table: "ApiResources",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_IdentityResources_ProjectId",
                table: "IdentityResources",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_Clients_ProjectId",
                table: "Clients",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ApiScopes_ProjectId",
                table: "ApiScopes",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ApiResources_ProjectId",
                table: "ApiResources",
                column: "ProjectId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_IdentityResources_ProjectId",
                table: "IdentityResources");

            migrationBuilder.DropIndex(
                name: "IX_Clients_ProjectId",
                table: "Clients");

            migrationBuilder.DropIndex(
                name: "IX_ApiScopes_ProjectId",
                table: "ApiScopes");

            migrationBuilder.DropIndex(
                name: "IX_ApiResources_ProjectId",
                table: "ApiResources");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                table: "IdentityResources");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                table: "ApiScopes");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                table: "ApiResources");
        }
    }
}
