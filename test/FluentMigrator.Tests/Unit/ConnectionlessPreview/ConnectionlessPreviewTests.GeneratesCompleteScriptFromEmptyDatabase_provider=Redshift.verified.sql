-- Processor: Redshift
-- Generator: RedshiftGenerator

BEGIN;
CREATE TABLE "public"."VersionInfo" ("Version" bigint NOT NULL);
COMMIT;
BEGIN;


ALTER TABLE "public"."VersionInfo" ADD "AppliedOn" timestamp;
COMMIT;
BEGIN;

ALTER TABLE "public"."VersionInfo" ADD "Description" varchar(1024);
COMMIT;
BEGIN;
CREATE TABLE "public"."Users" ("Id" integer NOT NULL, "Name" varchar(100) NOT NULL, CONSTRAINT "PK_Users" PRIMARY KEY ("Id"));
INSERT INTO "public"."VersionInfo" ("Version","AppliedOn","Description") VALUES (1,(SYSDATE at time zone 'UTC'),'CreateTableMigration');
COMMIT;
