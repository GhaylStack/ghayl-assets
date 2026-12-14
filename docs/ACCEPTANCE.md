# Asset acceptance

[Scope at 0feeec5](https://github.com/GhaylStack/ghayl-assets/blob/0feeec5/FEATURE-MATRIX.md) · [Execution log](TEST-EVIDENCE.md) · [Release gates](../RELEASE-CHECKLIST.md)

Eight product criteria were proved locally on the listed revision. The physical reader check remains open. Release, environment and deployment approvals are separate.

| ID | Priority | Criterion | Status | Remaining work | Owner | Tested SHA | Evidence path | Blocker |
|---|---|---|---|---|---|---|---|---|
| AS-01 | P0 | Normalize tags, reject duplicates, allow scoped reuse and lookup | proved | Repeat on final candidate | agent_assets | 3a12752 | [HTTP](TEST-EVIDENCE.md#candidate-checks--3a12752) | None |
| AS-02 | P0 | Deny foreign, impersonated, revoked and inactive assignments, including history | proved | Repeat on final candidate | agent_assets | 3a12752 | [HTTP](TEST-EVIDENCE.md#candidate-checks--3a12752) | None |
| AS-03 | P0 | One successful issue per version, replay without duplicate, check-in clears holder | proved | Repeat on final candidate | agent_assets | 3a12752 | [HTTP](TEST-EVIDENCE.md#candidate-checks--3a12752) | None |
| AS-04 | P0 | Return before intake, require work notes, preserve technician, type and due date when another user closes, divide overdue from due today | proved | Repeat on final candidate | agent_assets | 3a12752 | [Live and restore](TEST-EVIDENCE.md#connected-acceptance-and-recovery) | None |
| AS-05 | P0 | Restore ordered issue 1000 and check-in 1001 without gaps | proved | Repeat on final candidate | agent_assets | 3a12752 | [Live and restore](TEST-EVIDENCE.md#connected-acceptance-and-recovery) | None |
| AS-06 | P1 | Serialize transfer against return, reject invalid holders and workshop transfers, retain attribution and filter site/category | proved | Repeat on final candidate | agent_assets | 3a12752 | [Live and restore](TEST-EVIDENCE.md#connected-acceptance-and-recovery) | None |
| AS-07 | P1 | Opaque QR, authorized lookup, duplicate suppression, missing and wrong-site reconciliation | externally blocked | [Test printed labels with a physical reader](QR-ACCEPTANCE.md) | Device QA | 3a12752, ab67080, 011ff5d | [Live](TEST-EVIDENCE.md#connected-acceptance-and-recovery) and [downloads](TEST-EVIDENCE.md#exported-qr-files--2026-12-14) | No physical reader available in test environment |
| AS-08 | P1 | Repeated job and event produce one preventive occurrence and one scoped reminder without replacing an open repair | proved | Repeat on final candidate | agent_assets | 3a12752 | [HTTP](TEST-EVIDENCE.md#candidate-checks--3a12752) | None |
| AS-09 | P1 | Refuse retirement in custody, preserve retirement reason and reject later service and issue | proved | Repeat on final candidate | agent_assets | 3a12752 | [Live and restore](TEST-EVIDENCE.md#connected-acceptance-and-recovery) | None |

## Connected fixture

Use the disposable setup in [Testing](en/testing.md). Set ASSET_API and ASSET_DASHBOARD for nondefault loopback origins. Set ASSET_CLOSER_EMAIL to a second seeded member with native Assets View and Manage, without AccessAll. The test grants that member access to its new unit. Leaving the variable unset runs a single-account regression only. Supply the two distinct synthetic holder IDs through ASSET_TEST_MEMBERS. Do not retain credentials, session storage or database dumps in this repository.

تغطي القائمة تسعة شروط للمنتج. لا تعني نتيجة المتصفح اعتماد قارئ فعلي أو استعادة خارج المضيف أو موافقة على النشر.
