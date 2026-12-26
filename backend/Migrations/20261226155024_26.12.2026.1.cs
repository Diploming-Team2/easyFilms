using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class _261220261 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ProfileImageUrl",
                table: "Actors",
                newName: "ExternalId");

            migrationBuilder.AddColumn<string>(
                name: "ExternalId",
                table: "MediaItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsVerified",
                table: "MediaItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "DisplayName",
                table: "AspNetUsers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ActorImageUrl",
                table: "Actors",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MediaItems_ExternalId",
                table: "MediaItems",
                column: "ExternalId",
                unique: true,
                filter: "\"ExternalId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Actors_ExternalId",
                table: "Actors",
                column: "ExternalId",
                unique: true,
                filter: "\"ExternalId\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MediaItems_ExternalId",
                table: "MediaItems");

            migrationBuilder.DropIndex(
                name: "IX_Actors_ExternalId",
                table: "Actors");

            migrationBuilder.DropColumn(
                name: "ExternalId",
                table: "MediaItems");

            migrationBuilder.DropColumn(
                name: "IsVerified",
                table: "MediaItems");

            migrationBuilder.DropColumn(
                name: "DisplayName",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ActorImageUrl",
                table: "Actors");

            migrationBuilder.RenameColumn(
                name: "ExternalId",
                table: "Actors",
                newName: "ProfileImageUrl");
        }
    }
}
