# Deployment

Rehearse a database upgrade on disposable tenant copies before considering a rollout.

## Migration review

`AssetsDbContext` · `InitialAssets` · `src/Host/GhaylAssets.Migrations.PostgreSQL/Assets`

The preparation workflow generates the migration via scripts/migration-plan.json. Review the resulting SQL and model snapshot before deployment.

Back up the tenant catalog and every affected tenant database. Test a restore with matching application binaries. Keep secrets in the deployment secret store. Run the one-shot migrator with DDL privileges and the API with a separate restricted identity.

```sh
dotnet run --project src/Host/GhaylAssets.DbMigrator -c Release -- apply
```

## Verification and rollback

Run the migrator again and verify no pending migrations. Review role grants before testing.

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

Issue LT-007, schedule a repair and confirm intake is denied until its holder returns it.

If verification fails, stop writes. Preserve current data, reconcile changes after the backup and restore the matching application and database versions. Compare tenant record counts and access checks before reopening.

## Initial installation and restore rehearsal

The base branch had no applied Assets migration. InitialAssets creates Records, Movements and Observations. There is no automated importer for private experiments with embedded history. Stop if those tables already exist without matching EF metadata. Map every legacy record to a verified unit, reconcile ordered movement counts, versions and active holders on a copy and obtain review before switching reads.

Use protected PostgreSQL service profiles for the source and a new empty destination. Repeat per database. Keep dumps outside the repository.

```sh
pg_dump -Fc -d service=assets_source -f assets.dump
pg_restore --exit-on-error -d service=assets_restore assets.dump
```

Point the migrator at the restored catalog and isolated tenant copies. Verify tenant connection strings before restarting any worker. Run apply twice and check /health/live and /health/ready. Compare versions with movement counts and verify every sequence from 1 through Version. Deactivate access to the old environment before reopening writes.
