using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Wane.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SingleLogin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SingleLogin",
                table: "users",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_users_SingleLogin",
                table: "users",
                column: "SingleLogin",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_users_SingleLogin",
                table: "users");

            migrationBuilder.DropColumn(
                name: "SingleLogin",
                table: "users");
        }
    }
}
