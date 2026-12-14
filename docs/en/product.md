# Ghayl Assets

## Set up a unit

In a non-root tenant create a unit type and active unit under Organizations. Assign an active account to the unit with a valid membership period. Give the custodian the native permissions `Permissions.Assets.Records.View` and `Permissions.Assets.Records.Manage` and matching unit grants. View alone permits reading. Organization administrators with AccessAll still need the native permissions. An impersonated session cannot write.

## From receipt to retirement

1. Open `/assets`, select the unit and register LT-007 with a name, category and site. Codes allow 1–64 ASCII letters, digits, hyphens or underscores. Codes are trimmed and uppercased. Another unit can reuse the same code.
2. Under Manage asset enter an active unit member’s user UUID. Transfer directly to a different member while the asset is in service. A move or reclassification must use an exact location or category already present on another record in the unit. Registration introduces new values.
3. Schedule preventive or corrective work with a date and notes. A scheduled item retains its custodian. Return it before intake. Intake records the technician account. Finish with work notes. The actor and server timestamp remain in Activity. A second service request cannot overlap the first.
4. For a recurring plan choose the first date and an interval of 1–3650 days. The planner must be a member with both grants. Hangfire checks up to 50 plans per tenant every 15 minutes. The scheduler checks the planner’s active profile and grants. It defers unavailable planners until the next day. The inbox checks the profile and View scope again before delivery and skips disabled or missing accounts. An open repair takes precedence. Completing preventive work sets the next date from completion in Muscat. Cancel recurrence to stop future scheduling.
5. Download a QR label. It encodes only the asset UUID. Paste or scan with a keyboard reader into Find within the correct unit. Start a stocktake and keep its round ID. Clear the code filter to compare all sites. Record the observed location once per asset. Review unscanned items separately from location mismatches. Report a missing item explicitly and document recovery before reissue. A round compares against current active records.
6. Return the item, close service and resolve missing status before retiring it with a reason. Retirement is permanent. Activity remains available in pages of 20, newest first.

## API and conflicts

Use the normal bearer session and tenant header. `GET /api/v1/assets/units` lists active readable units. Supply the selected UUID as `unitId` on GET and POST to `/api/v1/assets/records`. GET accepts `page`, `search` (code or label UUID), `location`, `category`, `filter=due|missing`, `round` or `historyId`. The due filter includes today and overdue dates across the unit. Today is not late.

POST a JSON object with `code`, `version`, `action` and the relevant fields. Start at version 0. Include an optional unique `operationId` UUID per mutation. Use `register` with text, location and category, `issue` or `transfer` with the member UUID in text, `checkin`, `move`, `classify`, `corrective`, `preventive`, `intake`, `finish`, `plan`, `cancelPlan`, `missing`, `found` or `retire`. Use ISO dates for due and a number for intervalDays. A `scan` uses the round query parameter and location. It locks the asset row, checks its latest version and retirement status, then inserts the observation in the same transaction without changing the asset version. A transfer or retirement that commits first makes an older scan stale.

After 409 reload and review the latest history before deciding to resubmit. Check fields, active membership and allowed transitions on 422. For 403 verify tenant, active unit and grants. Deactivation hides the unit, so return outstanding assets first. See [deployment](deployment.md) and [testing](testing.md).

## Record parts and labor

While the asset is in the workshop, open Manage asset. Enter the part or labor code and a unique line reference from an approved invoice or work order. Use positive quantities up to 100,000. Parts are whole pieces. Labor uses hours with up to two decimal places. Enter a unit price above zero and at most 1,000,000. OMR accepts three decimals. USD and EUR accept two. Each line rounds once to the currency precision, with ties away from zero. A line cannot round to zero.

Record each line separately. Activity preserves the actor, server time, technician, original service type, due date and submitted line. Only operators with View and Manage in this unit may post or read line details. Read-only users can see that a cost entry occurred. A source reference belongs to one line across the unit. Repeating it returns 409, even on another asset. Check history before retrying.

For integration, POST to the same unit-scoped records endpoint with the asset’s current version. Omit operationId for charge entries. The server derives it from the unit and normalized source reference. The item and line identifiers follow the same character rules as asset codes. The operator or importing system supplies and reconciles the document. The application does not verify a supplier, post to a ledger, decrement a stock balance or perform currency conversion.

~~~json
{
  "code": "LT-007",
  "version": 3,
  "action": "charge",
  "charge": {
    "itemCode": "BAT-1",
    "sourceLine": "INV-42-1",
    "unit": "piece",
    "quantity": 2,
    "unitPrice": 1.125,
    "currency": "OMR"
  }
}
~~~

Use hour for labor and piece for parts. The sample line adds OMR 2.250 to recorded costs.

## Read the custody and service report

Open the report on the asset card or GET the records endpoint with unitId and reportId set to the unit and asset UUIDs. Registered lifetime ends at retirement or the server snapshot. Custody runs from issue to return, including transfers. Utilization divides time held by total registered lifetime, including workshop time in the denominator. It measures custody, not machine operation. Downtime covers intake through completion only. Open intervals count through the snapshot. Dates display in Muscat time.

Totals use the full journal. The report shows up to 100 recent intervals and separate totals by currency for managers. No recorded costs does not establish that maintenance was free. A missing sequence, invalid event order or missing timestamp yields complete=false and no totals. Reconcile journal gaps from the original records before reporting.

## Mean corrective repair duration

Open the service report of an asset you may view. Cost details require management access. Mean hours run from corrective repair intake to completion across the service history. Preventive work and open repairs are excluded. Missing valid pairs or inconsistent history leave the metric unavailable. An unavailable duration does not mean zero hours.

## Reconcile a stocktake across pages

1. Select the unit and start **New stocktake**, or enter the existing round UUID and choose **Find**. Check the active round ID before scanning. Clear the search field after scanning an individual tag and choose **Find** again.
2. Under **Stocktake result**, choose **Not scanned** to plan a second pass. A scan at the wrong site removes the asset from that list. Switch to **Wrong location** to compare the observation with the current registered location. **Location confirmed** shows exact matches. An unscanned record alone is insufficient grounds to mark an asset missing.
3. Set the main filter to **All records** and clear category and location to review the entire active unit. The location field filters the registered location. Changing rounds resets the stocktake filter. Moving an asset later may change its result because the comparison uses the current register.

For the same view, send `GET /api/v1/assets/records?unitId=<unit>&round=<uuid>&stocktake=mismatch`. Values are `unscanned`, `mismatch` and `matched`. Omit `stocktake` for all results. The server applies the filter before paging and requires a nonzero round UUID. A mistyped but valid new UUID shows all active assets as unscanned. Verify the ID against the original round.
