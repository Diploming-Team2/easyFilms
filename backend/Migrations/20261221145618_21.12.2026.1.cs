using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class _211220261 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Description",
                table: "MediaItems",
                newName: "ShortDescription");

            migrationBuilder.RenameColumn(
                name: "Bio",
                table: "Actors",
                newName: "FullBio");

            migrationBuilder.AddColumn<string>(
                name: "AgeRating",
                table: "MediaItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "Countries",
                table: "MediaItems",
                type: "text[]",
                nullable: false);

            migrationBuilder.AddColumn<string>(
                name: "FullDescription",
                table: "MediaItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginalTitle",
                table: "MediaItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Screenplay",
                table: "MediaItems",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "Tags",
                table: "MediaItems",
                type: "text[]",
                nullable: false);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Actors",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<double>(
                name: "Rating",
                table: "Actors",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<int[]>(
                name: "Roles",
                table: "Actors",
                type: "integer[]",
                nullable: false,
                defaultValue: new int[0]);

            migrationBuilder.AddColumn<string>(
                name: "ShortBio",
                table: "Actors",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Reviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    MediaItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Text = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reviews_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Reviews_MediaItems_MediaItemId",
                        column: x => x.MediaItemId,
                        principalTable: "MediaItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserActorSubscriptions",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    SubscribedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserActorSubscriptions", x => new { x.UserId, x.ActorId });
                    table.ForeignKey(
                        name: "FK_UserActorSubscriptions_Actors_ActorId",
                        column: x => x.ActorId,
                        principalTable: "Actors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserActorSubscriptions_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_MediaItemId",
                table: "Reviews",
                column: "MediaItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_UserId",
                table: "Reviews",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserActorSubscriptions_ActorId",
                table: "UserActorSubscriptions",
                column: "ActorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Reviews");

            migrationBuilder.DropTable(
                name: "UserActorSubscriptions");

            migrationBuilder.DropColumn(
                name: "AgeRating",
                table: "MediaItems");

            migrationBuilder.DropColumn(
                name: "Countries",
                table: "MediaItems");

            migrationBuilder.DropColumn(
                name: "FullDescription",
                table: "MediaItems");

            migrationBuilder.DropColumn(
                name: "OriginalTitle",
                table: "MediaItems");

            migrationBuilder.DropColumn(
                name: "Screenplay",
                table: "MediaItems");

            migrationBuilder.DropColumn(
                name: "Tags",
                table: "MediaItems");

            migrationBuilder.DropColumn(
                name: "Rating",
                table: "Actors");

            migrationBuilder.DropColumn(
                name: "Roles",
                table: "Actors");

            migrationBuilder.DropColumn(
                name: "ShortBio",
                table: "Actors");

            migrationBuilder.RenameColumn(
                name: "ShortDescription",
                table: "MediaItems",
                newName: "Description");

            migrationBuilder.RenameColumn(
                name: "FullBio",
                table: "Actors",
                newName: "Bio");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Actors",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300);
        }
    }
}
