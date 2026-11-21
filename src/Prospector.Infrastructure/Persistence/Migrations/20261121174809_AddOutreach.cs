using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Prospector.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261121174809_AddOutreach : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Outreach",
            table: "People",
            type: "TEXT",
            nullable: false,
            defaultValue: "NotContacted"); // Edited by hand: people added before outreach existed start not contacted.

        migrationBuilder.AddColumn<int>(
            name: "Version",
            table: "People",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "OutreachChanges",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                PersonId = table.Column<int>(type: "INTEGER", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                ChangedAt = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OutreachChanges", x => x.Id);
                table.ForeignKey(
                    name: "FK_OutreachChanges_People_PersonId",
                    column: x => x.PersonId,
                    principalTable: "People",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_People_Outreach",
            table: "People",
            column: "Outreach");

        migrationBuilder.CreateIndex(
            name: "IX_OutreachChanges_PersonId",
            table: "OutreachChanges",
            column: "PersonId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "OutreachChanges");

        migrationBuilder.DropIndex(
            name: "IX_People_Outreach",
            table: "People");

        migrationBuilder.DropColumn(
            name: "Outreach",
            table: "People");

        migrationBuilder.DropColumn(
            name: "Version",
            table: "People");
    }
}
