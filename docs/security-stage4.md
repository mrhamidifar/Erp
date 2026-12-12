# ERP-048 — Security administration UI, stage 4

## Implementation

Seven real MudBlazor windows live in `Erp.UI.Shared/Security`: users, roles, role grants, permission nodes, own sessions, login audit and settings. The RCL references Contracts only. `ISecurityApi` is implemented by the Web host using the existing server-side BFF and named Api pipeline. New catalog endpoints expose actual database kinds/actions under the existing nodes-view policy. All seven descriptors have explicit three-level page keys. Mutation controls check the five-level action grant; API authorization remains authoritative.

The permission tree has five levels, nullable/tri-state parent display, disabled gray inherited children and an inheritance label. Persisted grants are explicit IDs, not expanded descendants. Checking an ancestor replaces explicit descendants; clearing an ancestor clears its subtree; inherited children cannot negate an ancestor. Node kind is derived from fixed hierarchy depth (not independently selectable); action nodes use the actual action catalog. Rename/move/deactivation use existing API contracts. Username is immutable after creation per the existing API. Audit dates temporarily use Gregorian MudDatePicker, TODO ERP-022.

Stage 3 memory-store restart semantics remain unchanged: restarting Web invalidates server sessions and everyone signs in again.

## Executed verification

- Full solution build: **0 warnings, 0 errors**.
- Full test run: Domain 14, Application 6, Infrastructure 10, API 9, Web 18, UI 38: **95 passed, 0 failed, 0 skipped**.
- Node idle test passed: settings-based one-minute expiration, activity-only renewal, confirmation navigation.
- Real Chromium, two isolated contexts, HTTPS Web + real local SQL Server `ErpSecurityDev`: all seven pages rendered API data without browser errors; user create/edit/reset/toggle/delete; role create/edit/delete; five-level grants load/save and inherited DOM text; node create/rename/deactivate; current-session marker, single revoke and logout-all; audit CSV; settings save.
- Restricted user: users absent from launcher/palette and deep link denied. Revoking the sessions page grant in the same login closed the real open window and removed its launcher entry; restoring the grant allowed reopening without login.
- Cookie Secure/HttpOnly/Strict and empty browser local/session storage checked. **443 actual SignalR frames** scanned for known HTTP probe access/refresh token values; none found. This is limited evidence: BFF-issued token values were not obtained and were not part of that exact-value scan.
- ERP041 normal/light geometry: close x=473 < maximize x=505 < minimize x=537. Dark/maximized geometry was not rerun.
- Separate SQL helper execution read back the exact `stage4_admin`, `stage4_reader`, and earlier `bff_probe` accounts: disabled, password hashes cleared, all refresh tokens revoked. Created CRUD user was deleted. An inactive `stage4_renamed` node remains as the intentional deactivation evidence; reader test role/grant remains without active users. No remote database was touched.

Machine-readable results and screenshot SHA-256 handles: `security-stage4-evidence.json`. Raw browser results/screenshots are in `/home/mr/.hermes/profiles/erp-developer/cache/scratch/bff-probe/stage4-evidence/`. Scripts use runtime ephemeral credentials, never persisted values. Hosts were terminated after probes.

## Acceptance a–l (explicit scope; original letter definitions were not available in the active request)

| Item | Status | Evidence / limitation |
|---|---|---|
| a — build | PASSED | 0 warnings / 0 errors |
| b — automated tests | PASSED | 95 tests and Node idle |
| c — remote SQL | BLOCKED | `192.168.11.82/Erp2` credentials unavailable; local SQL is not a substitute |
| d — anonymous denial | PASSED | Real HTTP Python: 401 users endpoint |
| e — forbidden denial | PASSED | Real HTTP Python: restricted user 403 |
| f — API operations | PARTIAL | Real browser/API operations above; full requested HTTP mutation matrix not separately recorded |
| g — seven windows | PARTIAL | All seven real pages and principal mutations passed; node move/catalog selection, audit date/paging not exercised in browser |
| h — unauthorized discovery/deep links | PASSED | Launcher, palette and denied deep-link assertions |
| i — live permissions | PASSED | Same-login revoke closes/removes; restore reopens |
| j — token isolation | PARTIAL | Secure opaque cookie/storage and actual SignalR scan; BFF-issued token exact values not observed |
| k — visual/RTL/idle | PARTIAL | Login/tree/sessions vision reviewed; tree capture scrolled to bottom, normal/light titlebar order checked; other themes/states not rerun |
| l — cleanup/TDD/review | PARTIAL | Independent exact-target SQL cleanup passed; strict TDD not exhaustive for mutation methods; independent architect stage4 review pending |

## Known gaps / honest qualifications

Rendering RED→GREEN tests were used for the seven components, registry, BFF adapter and catalog endpoints. The tree-state semantics have an explicit unit test. The initial component tests did not individually drive every mutation function; no claim of 100% strict TDD coverage is made. Read-only fixture routes were corrected to return proper DTO types after recognizing that catch-and-render could mask fixture errors. A password-input test initially passed before fixture strengthening; it is not RED→GREEN evidence for that behavior.

Fine-grained roles may require multiple read grants: role-grants UI consumes roles and nodes catalogs, and users role assignment consumes roles. Those endpoints retain their approved existing independent policies; no broadening was introduced. Node kind selection is constrained by parent depth as required by the API, rather than a free independent Kind field. Visual inheritance was verified in DOM but the saved tree screenshot is scrolled to the bottom and does not display inherited sessions rows.

Scratch helper first build reported a transitive `Microsoft.Bcl.Cryptography 10.0.2` advisory outside repository central package management. The repository build itself uses centrally pinned 10.0.16 and has zero warnings. This scratch-only warning was not silently counted as a clean production build.

No merge or push performed. Stage 4 is **partially accepted**, not declared fully complete, pending the listed gaps and architect review.
