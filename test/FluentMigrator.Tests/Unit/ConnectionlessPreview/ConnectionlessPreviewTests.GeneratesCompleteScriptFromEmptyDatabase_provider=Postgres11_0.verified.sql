-- Processor: PostgreSQL11_0
-- Generator: Postgres11_0Generator

BEGIN;
CREATE TABLE "public"."VersionInfo" ("Version" bigint NOT NULL);
COMMIT;
BEGIN;
CREATE UNIQUE INDEX "UC_Version" ON "public"."VersionInfo" ("Version" ASC);

ALTER TABLE "public"."VersionInfo" ADD "AppliedOn" timestamp;
COMMIT;
BEGIN;

ALTER TABLE "public"."VersionInfo" ADD "Description" varchar(1024);
COMMIT;
BEGIN;
CREATE TABLE "public"."Users" ("Id" integer NOT NULL, "Name" varchar(100) NOT NULL, CONSTRAINT "PK_Users" PRIMARY KEY ("Id"));
INSERT INTO "public"."VersionInfo" ("Version","AppliedOn","Description") VALUES (1,(now() at time zone 'UTC'),'CreateTableMigration');
COMMIT;
