using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roadwise.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTestAttemptScore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaxScore",
                table: "TestAttempts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Passed",
                table: "TestAttempts",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Score",
                table: "TestAttempts",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxScore",
                table: "TestAttempts");

            migrationBuilder.DropColumn(
                name: "Passed",
                table: "TestAttempts");

            migrationBuilder.DropColumn(
                name: "Score",
                table: "TestAttempts");
        }
    }
}
