# Known limitations

One open request per asset. Custody requires the UUID of an active unit member. QR input uses a keyboard reader or pasted ID. Stocktakes compare against current locations. Physical scanners and Windows startup still need acceptance.

## Access boundary

Choose an active organization unit in a non-root tenant. Grant View and Manage at both role and unit level to operators. View alone allows reading. Impersonated writes are denied.

A normalized record code is unique within its tenant and unit. The API returns paged lists. Inspect all pages before concluding a code is missing.

## Deployment decision

The permission suite mocks HTTP. The separate live.mjs journey requires an isolated running API and demo tenant. Verify real persistence, access denial, backups and recovery in your environment before handling operational records.

[Testing](testing.md) · [Roadmap](roadmap.md)
