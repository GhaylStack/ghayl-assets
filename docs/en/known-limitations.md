# Known limitations

One open service request per asset. History ends at 1,000 movements. A typed holder reference does not verify identity.

## Access boundary

The workspace is shared across the tenant. Grant these permissions only to people who may see all its records. Use a non-root tenant without impersonation.

A normalized record code is unique inside one tenant. The API returns paged lists. Inspect all pages before concluding a code is missing.

## Deployment decision

The browser tests use simulated HTTP responses. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)
