-- Use only in a disposable database with the empty assets schema.
\set ON_ERROR_STOP on
DO $$ BEGIN
    IF EXISTS (SELECT 1 FROM assets."Records") THEN RAISE EXCEPTION 'Use an empty fixture'; END IF;
END $$;
INSERT INTO assets."Records" ("Id","TenantId","UnitId","Location","Category","Code","Version","Payload","Retired","HasException")
SELECT gen_random_uuid(),'fixture','10000000-0000-4000-8000-000000000001','Site','IT','LT-' || n,
       CASE WHEN n=1 THEN 1001 ELSE 1 END,
       '{"name":"Synthetic","location":"Site","status":"ready","history":[]}'::jsonb,false,false
FROM generate_series(1,10000) n;
INSERT INTO assets."Movements" ("Id","TenantId","UnitId","AssetId","Sequence","OperationId","Payload")
SELECT gen_random_uuid(),r."TenantId",r."UnitId",r."Id",n,gen_random_uuid(),
       jsonb_build_object('action', CASE n WHEN 1000 THEN 'issue' WHEN 1001 THEN 'checkin' WHEN 1 THEN 'register' ELSE 'move' END)
FROM assets."Records" r CROSS JOIN LATERAL generate_series(1,r."Version") n;
ANALYZE assets."Records";
EXPLAIN (ANALYZE, BUFFERS) SELECT * FROM assets."Records" WHERE "TenantId"='fixture'
AND "UnitId"='10000000-0000-4000-8000-000000000001' AND "Code"='LT-7999';
