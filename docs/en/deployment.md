# Deployment

Rehearse a database upgrade on disposable tenant copies before considering a rollout.

## Migration review

`AssetsDbContext` · `InitialAssets` · `src/Host/GhaylAssets.Migrations.PostgreSQL/Assets`

The preparation workflow generates the migration via scripts/migration-plan.json. Review the resulting SQL and model snapshot before deployment.

Back up the tenant catalog and every affected tenant database. Test a restore with matching application binaries. Keep secrets in the deployment secret store. Run the one-shot migrator with DDL privileges and the API with a separate restricted identity.

```sh
dotnet run --project src/Host/GhaylAssets.DbMigrator -c Release
```

## Verification and rollback

Run the migrator again and verify no pending migrations. Review role grants before testing.

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

Issue LT-007, schedule a repair and confirm intake is denied until its holder returns it.

If verification fails, stop writes. Preserve current data, reconcile changes after the backup and restore the matching application and database versions. Compare tenant record counts and access checks before reopening.
