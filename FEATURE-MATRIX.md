# Ghayl Assets · مصفوفة ميزات غيل للأصول

**Release decision · In development.** A custodian must be able to answer who has LT-007, where it belongs and whether it can be issued. A technician needs the due date, the fault and the work performed without erasing custody history.

**قرار النطاق** يشترط الإطلاق التحقق من هوية المستلم ومنع تسليم الأصل مرتين وإتاحة الإرجاع حتى عند امتلاء السجل. مرجع المستلم النصي الحالي لا يثبت هويته. جميع بنود P0 وP1 أدناه شروط إطلاق.

## First-party observations · accessed 2026-12-13

| Product | Workflow and interaction | Setup, operation and integration |
| --- | --- | --- |
| [Snipe-IT inventory](https://snipe-it.readme.io/docs/overview) | Operators check tagged items out and back in. An outstanding checkout prevents another assignment. | Administrators can generate tags automatically. People, locations and other assets can be checkout targets. |
| [ERPNext asset maintenance](https://docs.frappe.io/erpnext/asset-maintenance) | Technicians open scheduled logs to record actions and any required certificate. | Enable maintenance on the asset, define a team and assign tasks with intervals. Saving the plan generates logs. |
| [Odoo 19 maintenance model](https://github.com/odoo/odoo/blob/19.0/addons/maintenance/models/maintenance.py) | The request model distinguishes corrective and preventive work and supports recurring preventive requests. | Requests reference equipment and teams. Recurrence logic depends on type. This is a source review only. |

**Ghayl decision.** Keep holder and service state separate. Make primary custody a verified person, with location as a separate field. Use one service history for planned and actual dates. Implement independently using Ghayl contracts. No vendor software, integrations or benchmark results are implied. See the [earlier study](docs/research/competitors.md) for licensing notes and scenarios.

## Release matrix

Baseline `6ca7bf9` · [Rules](src/Modules/Assets/Modules.Assets/Features/v1/Rules.cs) · [Tests](src/Tests/Assets.Tests/RulesTests.cs). Existing means source observed. Partial identifies missing work. Pending means acceptance has yet to be demonstrated on a release candidate.

| Feature | Problem | Priority / decision | Baseline and implementation | Acceptance | Test status |
| --- | --- | --- | --- | --- | --- |
| Register and lookup | Duplicate tags or misplaced devices | P0 adopt | Partial. Extend normalized codes and locations with organization-scoped uniqueness, search and stable IDs. | Reject “ lt-007 ” after LT-007 in one organization. A second organization can reuse the code without seeing the first record. | Pending HTTP + PostgreSQL |
| Access and attribution | Tenant-wide permissions expose restricted stock | P0 adopt | Partial. Add organization and unit checks to View and Manage on read, write, counts and history. Resolve holder against active membership. | Reject unauthorized direct requests, inactive holders and impersonated writes. No history or totals leak. | Pending negative HTTP |
| Issue and return | Two operators issue one device | P0 adopt | Partial. Keep version checks, enforce one holder and persist an operation ID with the movement in one transaction. | Race two issues at the same version. One wins. Replay produces no second event. Return clears the holder. | Pending race + replay |
| Service and due list | Equipment enters workshop while still issued | P0 adopt | Partial. Preserve preventive and corrective request types, show technician and outstanding work across pages by Muscat date. Require work notes. | Schedule while held, refuse intake until returned, block issue until completion. On June 10 only June 9 is overdue. Replay completion once with no duplicate. | Pending live workflow |
| Durable history | The 1,000 movement guard can block returns or service completion | P0 adopt | Partial. Move immutable movements to paged storage, preserve actor, holder, due date, action and server time. Backfill and reconcile before switching reads. | Issue as movement 1,000 and return as 1,001. Restore and verify both entries in order with no gaps. | Pending migration + recovery |
| Transfer and classification | Manual return then issue creates a race | P1 adopt | Planned. Add controlled categories, locations and an atomic transfer with old and new holder IDs, location and actor. | Race transfer with check-in. Only one succeeds. Reject same-holder, foreign-unit and workshop transfers. Filter by category and new site. | Pending API + browser |
| Stocktake and QR labels | Missing items are hard to reconcile | P1 adopt | Planned. Use opaque label IDs, authorized lookup and expected-versus-observed stock by site. | Two scans count once. A missing item and a wrong-site item appear separately. Anonymous lookup reveals nothing. | Pending device + HTTP |
| Recurring service and reminders | Follow-up work is missed | P1 adopt | Planned. Schedule one occurrence per plan and date. Send scoped reminders via notification contracts. | Replay a due job twice. Create one ticket and one reminder per recipient. Do not override an open repair. | Pending job retry |
| Retirement | Withdrawn devices re-enter circulation | P1 adopt | Planned. Require return and service closure, then retain the reason and history. | Reject retirement while held. After retirement reject issue and future schedules and retain prior events. | Pending lifecycle |
| Costs and utilization | Incomplete data distorts financial reports | P2 defer | Validate units, source ownership and timestamps before adding adapters. | Reconcile a sample against approved source totals and flag missing intervals. | Deferred |

**Verification path.** Run [candidate checks](docs/TEST-EVIDENCE.md) and add a connected Arabic RTL and English LTR browser journey from registration through service, transfer and retirement. Verify keyboard focus, mixed-script tags, mobile and both themes. Capture exact SHA, nonzero test counts, restart, migration rerun, backup restoration and measured lookup latency at documented fleet size. Mocked routes alone leave these gates open.

## Initial validation · 2026-12-13

Baseline commit 6ca7bf9658a40c0a7f3e8fa5794dcf1c614a8404

GitHub blocked runner allocation due to account payment or spending limits. No tests ran. Review billing before retrying.

- [Product CI](https://github.com/GhaylStack/ghayl-assets/actions/runs/49101472996) · attempt 1 · failure
- [Prepare foundation](https://github.com/GhaylStack/ghayl-assets/actions/runs/49101472941) · attempt 1 · failure

تعذّر بدء المهام بسبب الفوترة. لم تُنفَّذ اختبارات التطبيق في هذه التشغيلات. راجع [معايير القبول](FEATURE-MATRIX.md) قبل اعتماد الإصدار.

[Independent Windows checks by commit](WINDOWS-VERIFICATION.md) · [Implementation review](https://github.com/GhaylStack/ghayl-assets/pull/2)
