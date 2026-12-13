using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roadwise.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTestTimeLimit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TimeLimitMinutes",
                table: "TheoryTests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TimeLimitMinutes",
                table: "TestAttempts",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TimeLimitMinutes",
                table: "TheoryTests");

            migrationBuilder.DropColumn(
                name: "TimeLimitMinutes",
                table: "TestAttempts");
        }
    }
}
