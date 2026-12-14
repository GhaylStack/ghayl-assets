BEGIN;
SET LOCAL search_path = pg_catalog;
DO $grants$
DECLARE
    s text;
BEGIN
    IF current_database() <> 'ghaylassets-db' OR current_user <> 'assets_migrator' THEN
        RAISE EXCEPTION 'Unexpected grant identity or database';
    END IF;
    FOREACH s IN ARRAY ARRAY['assets','audit','billing','catalog','chat','files','framework',
      'hangfire','identity','notifications','organizations','tenant','tickets','webhooks','workflows']
    LOOP
        EXECUTE format('GRANT USAGE ON SCHEMA %I TO assets_app',s);
        EXECUTE format('GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA %I TO assets_app',s);
        EXECUTE format('GRANT USAGE ON ALL SEQUENCES IN SCHEMA %I TO assets_app',s);
    END LOOP;
END
$grants$;
GRANT SELECT ON public."__EFMigrationsHistory" TO assets_app;
REVOKE DELETE ON assets."Records" FROM assets_app;
REVOKE UPDATE, DELETE ON assets."Movements" FROM assets_app;
REVOKE UPDATE, DELETE ON assets."Observations" FROM assets_app;
-- Block direct edits to the domain journals. Existing foreign-key cascades are unchanged.
REVOKE UPDATE, DELETE ON organizations."History", workflows."Decisions",
  billing."WalletTransactions", tickets."SlaHistory" FROM assets_app;
-- The retention job deletes expired records but never changes an existing audit record.
REVOKE UPDATE ON audit."AuditRecords" FROM assets_app;
REVOKE INSERT, UPDATE, DELETE ON hangfire.schema FROM assets_app;
\ir verify.sql
COMMIT;
