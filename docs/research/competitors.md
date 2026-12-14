# Ghayl Assets | سجل الأصول والصيانة

A custodian needs to find the current holder of a device and know when it can be issued again. A technician needs a dated service task and a history of completed work. Separating custody and service status avoids losing the holder’s identity when an issue is reported.

## Evidence from competitors

The middle column summarizes first-party documentation and source reviewed before implementation. This is a capability review without runtime testing. The last column and remaining sections are product proposals.

| Product and primary source | Documented capability | Decision for Assets |
| --- | --- | --- |
| [Snipe-IT inventory basics](https://snipe-it.readme.io/docs/overview) | Unique tags, check-in and checkout, prevention of double assignment and scan-based audits. | Enforce one open assignment per asset in storage. Support manual tag lookup before adding scanning hardware. |
| [ERPNext asset maintenance](https://docs.frappe.io/erpnext/asset-maintenance) | Maintenance plans track intervals, assignees and task logs. Repairs have a separate workflow. | Keep a dated completion record and distinguish a planned date from the actual service date. Defer financial integration. |
| [Odoo 19 maintenance model](https://github.com/odoo/odoo/blob/19.0/addons/maintenance/models/maintenance.py) | Distinguishes preventive and corrective requests. Completed corrective work feeds failure metrics. | Collect request type and completion history early. Defer reliability calculations until history is adequate. |

[Snipe-IT](https://github.com/grokability/snipe-it) lists AGPL-3.0, [ERPNext](https://github.com/frappe/erpnext) GPL-3.0 and the [Odoo 19 maintenance manifest](https://raw.githubusercontent.com/odoo/odoo/19.0/addons/maintenance/__manifest__.py) LGPL-3. This applies to the cited module only. Use original code, labels and workflows. Check distribution obligations and enterprise module terms before any reuse.

## Proposed feature priorities

| Priority | Deliverable | Reason |
| --- | --- | --- |
| P0 | Tagged register, location, exclusive custody, check-in, dated service tickets by type, work log and due list | Answers who holds a device and whether it is ready to issue. |
| P1 | QR labels, stocktake exceptions, recurring service plans, reminders and retirement with history | Supports larger fleets and repeatable inspections. |
| P2 | Parts and cost integrations, utilization and historical downtime reports | Needs complete timestamps, consistent cost units and approved source systems. |

## First useful workflow and acceptance tests

Register a laptop, issue it, report a fault, return it for service and release it after a recorded completion. Use June 10, 2026 as the test site date.

1. Register LT-007. Attempt a second tag with surrounding spaces and different ASCII case in the same organization. Reject the duplicate. Permit the same tag in an isolated organization without exposing either record to the other.
2. Race two checkouts for LT-007 to different people. Exactly one succeeds. Reload and verify a single active holder and one checkout event.
3. Open a corrective request due June 9. Preserve the holder and show one overdue request. Require a return before workshop intake. Block checkout while service is active. A task due June 10 is due today, not overdue.
4. Reject completion without work notes or with a completion date before intake. Complete as the technician, then retry the same request. Verify a single completion event, zero overdue corrective requests and an available asset. A fresh checkout preserves prior custody and service history.

## Local operation and limits

Provide Arabic and English labels for custody, workshop status and due dates. In RTL lists isolate LT-007 and serial numbers so they match the physical label. Keep names, locations and logs on the operator’s host. Future QR labels should use opaque identifiers and require authorized lookup.

The due list uses entered dates. Predictive maintenance requires validated failure data and is outside scope. No automatic depreciation, accounting journal entries or guarantees about equipment safety.

## Execution review · 2026-12-13

Rechecked the three linked first-party sources directly. Snipe-IT checkout establishes possession, which led to a single holder and versioned transfer. ERPNext separates maintenance from repair and records task periodicity and assignees. Assets schedules the next preventive date from completion and preserves a corrective job already in progress. Odoo 19 limits recurrence to preventive requests. The scanner follows that rule and checks the planner's active scope before creating an occurrence. No vendor code or data was imported. See the coordinator's [scope review](https://github.com/GhaylStack/ghayl-assets/pull/1) and the [verification log](../TEST-EVIDENCE.md).

## Workflow review · 2026-12-14

[Snipe-IT inventory basics](https://snipe-it.readme.io/docs/overview) documents successive tag scans in bulk audits. The follow-up problem for Assets is finding exceptions after scanning. Separate round results distinguish a missing scan from a location mismatch and from a declared loss. Verify with two units, two rounds and one moved asset. This is a documentation review only. No competitor code or assets were used.
