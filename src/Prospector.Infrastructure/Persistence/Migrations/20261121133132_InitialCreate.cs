using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Prospector.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261121133132_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Companies",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE"),
                CreatedAt = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Companies", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Searches",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Source = table.Column<string>(type: "TEXT", nullable: false),
                FiltersJson = table.Column<string>(type: "TEXT", nullable: false),
                FiltersHash = table.Column<string>(type: "TEXT", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                LastRunAt = table.Column<string>(type: "TEXT", nullable: true),
                RecheckAfter = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Searches", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Jobs",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                CompanyId = table.Column<int>(type: "INTEGER", nullable: false),
                Title = table.Column<string>(type: "TEXT", nullable: false),
                Url = table.Column<string>(type: "TEXT", nullable: true),
                Location = table.Column<string>(type: "TEXT", nullable: true),
                CreatedAt = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Jobs", x => x.Id);
                table.ForeignKey(
                    name: "FK_Jobs_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "People",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Title = table.Column<string>(type: "TEXT", nullable: true),
                CompanyId = table.Column<int>(type: "INTEGER", nullable: true),
                Location = table.Column<string>(type: "TEXT", nullable: true),
                CreatedAt = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_People", x => x.Id);
                table.ForeignKey(
                    name: "FK_People_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "SearchHits",
            columns: table => new
            {
                SearchId = table.Column<int>(type: "INTEGER", nullable: false),
                Key = table.Column<string>(type: "TEXT", nullable: false),
                FirstSeenAt = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SearchHits", x => new { x.SearchId, x.Key });
                table.ForeignKey(
                    name: "FK_SearchHits_Searches_SearchId",
                    column: x => x.SearchId,
                    principalTable: "Searches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "SearchPages",
            columns: table => new
            {
                SearchId = table.Column<int>(type: "INTEGER", nullable: false),
                PageNo = table.Column<int>(type: "INTEGER", nullable: false),
                CursorIn = table.Column<string>(type: "TEXT", nullable: true),
                CursorOut = table.Column<string>(type: "TEXT", nullable: true),
                Returned = table.Column<int>(type: "INTEGER", nullable: false),
                NewCount = table.Column<int>(type: "INTEGER", nullable: false),
                Restarted = table.Column<bool>(type: "INTEGER", nullable: false),
                FetchedAt = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SearchPages", x => new { x.SearchId, x.PageNo });
                table.ForeignKey(
                    name: "FK_SearchPages_Searches_SearchId",
                    column: x => x.SearchId,
                    principalTable: "Searches",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "JobApplications",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                JobId = table.Column<int>(type: "INTEGER", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                AppliedAt = table.Column<string>(type: "TEXT", nullable: true),
                CreatedAt = table.Column<string>(type: "TEXT", nullable: false),
                Version = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_JobApplications", x => x.Id);
                table.ForeignKey(
                    name: "FK_JobApplications_Jobs_JobId",
                    column: x => x.JobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Profiles",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                PersonId = table.Column<int>(type: "INTEGER", nullable: false),
                Key = table.Column<string>(type: "TEXT", nullable: false),
                Url = table.Column<string>(type: "TEXT", nullable: true),
                AddedAt = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Profiles", x => x.Id);
                table.ForeignKey(
                    name: "FK_Profiles_People_PersonId",
                    column: x => x.PersonId,
                    principalTable: "People",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Prospects",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Key = table.Column<string>(type: "TEXT", nullable: false),
                Name = table.Column<string>(type: "TEXT", nullable: false),
                Title = table.Column<string>(type: "TEXT", nullable: true),
                CompanyName = table.Column<string>(type: "TEXT", nullable: true),
                Location = table.Column<string>(type: "TEXT", nullable: true),
                ProfileUrl = table.Column<string>(type: "TEXT", nullable: true),
                ExternalId = table.Column<string>(type: "TEXT", nullable: true),
                Source = table.Column<string>(type: "TEXT", nullable: false),
                TargetJobId = table.Column<int>(type: "INTEGER", nullable: true),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                Score = table.Column<int>(type: "INTEGER", nullable: true),
                ScoreReasons = table.Column<string>(type: "TEXT", nullable: true),
                RejectScope = table.Column<string>(type: "TEXT", nullable: true),
                DecisionNote = table.Column<string>(type: "TEXT", nullable: true),
                SnoozedUntil = table.Column<string>(type: "TEXT", nullable: true),
                DiscoveredAt = table.Column<string>(type: "TEXT", nullable: false),
                DecidedAt = table.Column<string>(type: "TEXT", nullable: true),
                PersonId = table.Column<int>(type: "INTEGER", nullable: true),
                Version = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Prospects", x => x.Id);
                table.ForeignKey(
                    name: "FK_Prospects_Jobs_TargetJobId",
                    column: x => x.TargetJobId,
                    principalTable: "Jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_Prospects_People_PersonId",
                    column: x => x.PersonId,
                    principalTable: "People",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "StatusChanges",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                JobApplicationId = table.Column<int>(type: "INTEGER", nullable: false),
                Status = table.Column<string>(type: "TEXT", nullable: false),
                ChangedAt = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StatusChanges", x => x.Id);
                table.ForeignKey(
                    name: "FK_StatusChanges_JobApplications_JobApplicationId",
                    column: x => x.JobApplicationId,
                    principalTable: "JobApplications",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Companies_Name",
            table: "Companies",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_JobApplications_JobId",
            table: "JobApplications",
            column: "JobId");

        migrationBuilder.CreateIndex(
            name: "IX_JobApplications_Status",
            table: "JobApplications",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Jobs_CompanyId",
            table: "Jobs",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_People_CompanyId",
            table: "People",
            column: "CompanyId");

        migrationBuilder.CreateIndex(
            name: "IX_People_Name",
            table: "People",
            column: "Name");

        migrationBuilder.CreateIndex(
            name: "IX_Profiles_Key",
            table: "Profiles",
            column: "Key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Profiles_PersonId",
            table: "Profiles",
            column: "PersonId");

        migrationBuilder.CreateIndex(
            name: "IX_Prospects_Key",
            table: "Prospects",
            column: "Key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Prospects_PersonId",
            table: "Prospects",
            column: "PersonId");

        migrationBuilder.CreateIndex(
            name: "IX_Prospects_Status",
            table: "Prospects",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Prospects_TargetJobId",
            table: "Prospects",
            column: "TargetJobId");

        migrationBuilder.CreateIndex(
            name: "IX_Searches_Source_FiltersHash",
            table: "Searches",
            columns: new[] { "Source", "FiltersHash" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StatusChanges_JobApplicationId",
            table: "StatusChanges",
            column: "JobApplicationId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Profiles");

        migrationBuilder.DropTable(
            name: "Prospects");

        migrationBuilder.DropTable(
            name: "SearchHits");

        migrationBuilder.DropTable(
            name: "SearchPages");

        migrationBuilder.DropTable(
            name: "StatusChanges");

        migrationBuilder.DropTable(
            name: "People");

        migrationBuilder.DropTable(
            name: "Searches");

        migrationBuilder.DropTable(
            name: "JobApplications");

        migrationBuilder.DropTable(
            name: "Jobs");

        migrationBuilder.DropTable(
            name: "Companies");
    }
}
