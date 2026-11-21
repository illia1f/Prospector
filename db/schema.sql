CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

BEGIN TRANSACTION;
CREATE TABLE "Companies" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Companies" PRIMARY KEY AUTOINCREMENT,
    "Name" TEXT COLLATE "NOCASE" NOT NULL,
    "CreatedAt" TEXT NOT NULL
);

CREATE TABLE "Searches" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Searches" PRIMARY KEY AUTOINCREMENT,
    "Source" TEXT NOT NULL,
    "FiltersJson" TEXT NOT NULL,
    "FiltersHash" TEXT NOT NULL,
    "Status" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "LastRunAt" TEXT NULL,
    "RecheckAfter" TEXT NULL
);

CREATE TABLE "Jobs" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Jobs" PRIMARY KEY AUTOINCREMENT,
    "CompanyId" INTEGER NOT NULL,
    "Title" TEXT NOT NULL,
    "Url" TEXT NULL,
    "Location" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Jobs_Companies_CompanyId" FOREIGN KEY ("CompanyId") REFERENCES "Companies" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "People" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_People" PRIMARY KEY AUTOINCREMENT,
    "Name" TEXT NOT NULL,
    "Title" TEXT NULL,
    "CompanyId" INTEGER NULL,
    "Location" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_People_Companies_CompanyId" FOREIGN KEY ("CompanyId") REFERENCES "Companies" ("Id") ON DELETE SET NULL
);

CREATE TABLE "SearchHits" (
    "SearchId" INTEGER NOT NULL,
    "Key" TEXT NOT NULL,
    "FirstSeenAt" TEXT NOT NULL,
    CONSTRAINT "PK_SearchHits" PRIMARY KEY ("SearchId", "Key"),
    CONSTRAINT "FK_SearchHits_Searches_SearchId" FOREIGN KEY ("SearchId") REFERENCES "Searches" ("Id") ON DELETE CASCADE
);

CREATE TABLE "SearchPages" (
    "SearchId" INTEGER NOT NULL,
    "PageNo" INTEGER NOT NULL,
    "CursorIn" TEXT NULL,
    "CursorOut" TEXT NULL,
    "Returned" INTEGER NOT NULL,
    "NewCount" INTEGER NOT NULL,
    "Restarted" INTEGER NOT NULL,
    "FetchedAt" TEXT NOT NULL,
    CONSTRAINT "PK_SearchPages" PRIMARY KEY ("SearchId", "PageNo"),
    CONSTRAINT "FK_SearchPages_Searches_SearchId" FOREIGN KEY ("SearchId") REFERENCES "Searches" ("Id") ON DELETE CASCADE
);

CREATE TABLE "JobApplications" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_JobApplications" PRIMARY KEY AUTOINCREMENT,
    "JobId" INTEGER NOT NULL,
    "Status" TEXT NOT NULL,
    "AppliedAt" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    "Version" INTEGER NOT NULL,
    CONSTRAINT "FK_JobApplications_Jobs_JobId" FOREIGN KEY ("JobId") REFERENCES "Jobs" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Profiles" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Profiles" PRIMARY KEY AUTOINCREMENT,
    "PersonId" INTEGER NOT NULL,
    "Key" TEXT NOT NULL,
    "Url" TEXT NULL,
    "AddedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Profiles_People_PersonId" FOREIGN KEY ("PersonId") REFERENCES "People" ("Id") ON DELETE CASCADE
);

CREATE TABLE "Prospects" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Prospects" PRIMARY KEY AUTOINCREMENT,
    "Key" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    "Title" TEXT NULL,
    "CompanyName" TEXT NULL,
    "Location" TEXT NULL,
    "ProfileUrl" TEXT NULL,
    "ExternalId" TEXT NULL,
    "Source" TEXT NOT NULL,
    "TargetJobId" INTEGER NULL,
    "Status" TEXT NOT NULL,
    "Score" INTEGER NULL,
    "ScoreReasons" TEXT NULL,
    "RejectScope" TEXT NULL,
    "DecisionNote" TEXT NULL,
    "SnoozedUntil" TEXT NULL,
    "DiscoveredAt" TEXT NOT NULL,
    "DecidedAt" TEXT NULL,
    "PersonId" INTEGER NULL,
    "Version" INTEGER NOT NULL,
    CONSTRAINT "FK_Prospects_Jobs_TargetJobId" FOREIGN KEY ("TargetJobId") REFERENCES "Jobs" ("Id") ON DELETE SET NULL,
    CONSTRAINT "FK_Prospects_People_PersonId" FOREIGN KEY ("PersonId") REFERENCES "People" ("Id") ON DELETE SET NULL
);

CREATE TABLE "StatusChanges" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_StatusChanges" PRIMARY KEY AUTOINCREMENT,
    "JobApplicationId" INTEGER NOT NULL,
    "Status" TEXT NOT NULL,
    "ChangedAt" TEXT NOT NULL,
    CONSTRAINT "FK_StatusChanges_JobApplications_JobApplicationId" FOREIGN KEY ("JobApplicationId") REFERENCES "JobApplications" ("Id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX "IX_Companies_Name" ON "Companies" ("Name");

CREATE INDEX "IX_JobApplications_JobId" ON "JobApplications" ("JobId");

CREATE INDEX "IX_JobApplications_Status" ON "JobApplications" ("Status");

CREATE INDEX "IX_Jobs_CompanyId" ON "Jobs" ("CompanyId");

CREATE INDEX "IX_People_CompanyId" ON "People" ("CompanyId");

CREATE INDEX "IX_People_Name" ON "People" ("Name");

CREATE UNIQUE INDEX "IX_Profiles_Key" ON "Profiles" ("Key");

CREATE INDEX "IX_Profiles_PersonId" ON "Profiles" ("PersonId");

CREATE UNIQUE INDEX "IX_Prospects_Key" ON "Prospects" ("Key");

CREATE INDEX "IX_Prospects_PersonId" ON "Prospects" ("PersonId");

CREATE INDEX "IX_Prospects_Status" ON "Prospects" ("Status");

CREATE INDEX "IX_Prospects_TargetJobId" ON "Prospects" ("TargetJobId");

CREATE UNIQUE INDEX "IX_Searches_Source_FiltersHash" ON "Searches" ("Source", "FiltersHash");

CREATE INDEX "IX_StatusChanges_JobApplicationId" ON "StatusChanges" ("JobApplicationId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261121133132_InitialCreate', '11.0.0');

COMMIT;

BEGIN TRANSACTION;
ALTER TABLE "People" ADD "Outreach" TEXT NOT NULL DEFAULT 'NotContacted';

ALTER TABLE "People" ADD "Version" INTEGER NOT NULL DEFAULT 0;

CREATE TABLE "OutreachChanges" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_OutreachChanges" PRIMARY KEY AUTOINCREMENT,
    "PersonId" INTEGER NOT NULL,
    "Status" TEXT NOT NULL,
    "ChangedAt" TEXT NOT NULL,
    CONSTRAINT "FK_OutreachChanges_People_PersonId" FOREIGN KEY ("PersonId") REFERENCES "People" ("Id") ON DELETE CASCADE
);

CREATE INDEX "IX_People_Outreach" ON "People" ("Outreach");

CREATE INDEX "IX_OutreachChanges_PersonId" ON "OutreachChanges" ("PersonId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261121174809_AddOutreach', '11.0.0');

COMMIT;

