using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Dojo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFreezesAndMeasurements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FreezeNote",
                table: "Students",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "FreezeReason",
                table: "Students",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "HeightCm",
                table: "Students",
                type: "numeric(5,1)",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "MeasuredOn",
                table: "Students",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WeightKg",
                table: "Students",
                type: "numeric(5,2)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "StudentFreezes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    BackOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Days = table.Column<int>(type: "integer", nullable: true),
                    Reason = table.Column<short>(type: "smallint", nullable: false),
                    Note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    FrozenByEmail = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    FrozenByName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    BackByEmail = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    BackByName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ModifiedOn = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedByEmail = table.Column<string>(type: "text", nullable: false),
                    CreatedByName = table.Column<string>(type: "text", nullable: false),
                    ModifiedByEmail = table.Column<string>(type: "text", nullable: true),
                    ModifiedByName = table.Column<string>(type: "text", nullable: true),
                    StatusId = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentFreezes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudentFreezes_StudentId",
                table: "StudentFreezes",
                column: "StudentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudentFreezes");

            migrationBuilder.DropColumn(
                name: "FreezeNote",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "FreezeReason",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "HeightCm",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "MeasuredOn",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "WeightKg",
                table: "Students");
        }
    }
}
