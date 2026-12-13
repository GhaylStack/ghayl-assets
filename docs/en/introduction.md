# Introduction

A custodian can check who holds a device, arrange service and see when it returns to circulation.

## A first decision

Issue LT-007, schedule a repair and confirm intake is denied until its holder returns it.

Follow the [user guide](product.md) with synthetic data. Read the [current limits](known-limitations.md) before entering sensitive records.

## Who can use it

Choose an active organization unit in a non-root tenant. Grant View and Manage at both role and unit level to operators. View alone allows reading. Impersonated writes are denied.

`Permissions.Assets.Records.View` · `Permissions.Assets.Records.Manage`

This private development repository owns its application source. Its pinned foundation is [GhaylStack 1.1.0](https://github.com/GhaylStack/ghaylstack/tree/8de49efb83121816f5842628946ce6a6096fc94b). [GitHub](https://github.com/GhaylStack/ghayl-assets) · [Quick start](quickstart.md)
