using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace studenskoZivljenje.Migrations
{
    /// <inheritdoc />
    public partial class InitCreation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserMenuItemsRatings_MenuItems_MenuItemRatingId",
                table: "UserMenuItemsRatings");

            migrationBuilder.DropIndex(
                name: "IX_UserMenuItemsRatings_MenuItemRatingId",
                table: "UserMenuItemsRatings");

            migrationBuilder.DropColumn(
                name: "MenuItemRatingId",
                table: "UserMenuItemsRatings");

            migrationBuilder.CreateIndex(
                name: "IX_UserMenuItemsRatings_MenuItemId",
                table: "UserMenuItemsRatings",
                column: "MenuItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_UserMenuItemsRatings_MenuItems_MenuItemId",
                table: "UserMenuItemsRatings",
                column: "MenuItemId",
                principalTable: "MenuItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserMenuItemsRatings_MenuItems_MenuItemId",
                table: "UserMenuItemsRatings");

            migrationBuilder.DropIndex(
                name: "IX_UserMenuItemsRatings_MenuItemId",
                table: "UserMenuItemsRatings");

            migrationBuilder.AddColumn<int>(
                name: "MenuItemRatingId",
                table: "UserMenuItemsRatings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_UserMenuItemsRatings_MenuItemRatingId",
                table: "UserMenuItemsRatings",
                column: "MenuItemRatingId");

            migrationBuilder.AddForeignKey(
                name: "FK_UserMenuItemsRatings_MenuItems_MenuItemRatingId",
                table: "UserMenuItemsRatings",
                column: "MenuItemRatingId",
                principalTable: "MenuItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
