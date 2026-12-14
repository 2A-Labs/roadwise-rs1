using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Roadwise.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTestAttemptQuestionResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PassPercentage",
                table: "TestAttempts",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TestAttemptQuestionResults",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TestAttemptId = table.Column<int>(type: "int", nullable: false),
                    QuestionId = table.Column<int>(type: "int", nullable: false),
                    QuestionCategoryId = table.Column<int>(type: "int", nullable: false),
                    CategoryName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Points = table.Column<int>(type: "int", nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TestAttemptQuestionResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TestAttemptQuestionResults_Questions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "Questions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TestAttemptQuestionResults_TestAttempts_TestAttemptId",
                        column: x => x.TestAttemptId,
                        principalTable: "TestAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TestAttemptQuestionResults_QuestionId",
                table: "TestAttemptQuestionResults",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_TestAttemptQuestionResults_TestAttemptId_QuestionId",
                table: "TestAttemptQuestionResults",
                columns: new[] { "TestAttemptId", "QuestionId" },
                unique: true,
                filter: "[IsDeleted] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TestAttemptQuestionResults");

            migrationBuilder.DropColumn(
                name: "PassPercentage",
                table: "TestAttempts");
        }
    }
}
