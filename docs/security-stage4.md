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

## Original ERP-044 acceptance a–l (verbatim architect criteria)

| Original criterion | Status | Evidence / limitation |
|---|---|---|
| a. build 0/0 | PASSED | Last completed solution build: 0 warnings / 0 errors; independently reconfirmed by parent at HEAD 51ed2b5. |
| b. تست‌های همه سبز | PASSED | Last completed run: 95 tests and Node idle green; independently reconfirmed by parent. |
| c. migration روی SQL Server dev (192.168.11.82/Erp2، connection string از user-secrets) اجرا و schema security ساخته شود | BLOCKED | Remote credentials unavailable; remote untouched. Local ErpSecurityDev never substitutes this requirement. |
| d. curl login ناموفق ×5 → قفل | BLOCKED | Literal curl followup prepared but no execution result recovered. Existing endpoint tests are not substituted for this live criterion. |
| e. refresh rotation و reuse → 401 + audit | BLOCKED | Live HTTP followup prepared; no completed followup evidence available. |
| f. endpoint با Policy بدون grant → 403، با grant روی module → 200 | PARTIAL | Restricted-user live 403 already recorded. Module-grant 200 followup has no completed evidence. |
| g. /login در مرورگر → شل با نام کاربر؛ بدون cookie → redirect | PASSED | Prior stage3 actual browser verification: login/name, protected shell and anonymous redirect; stage4 real shell name also asserted. See docs/security-stage3-bff.md and scratch bff-probe/evidence. |
| h. launcher فقط پنجره‌های مجاز | PASSED | Real stage4 restricted-context launcher/palette exclusion and denied deep link, stage4-evidence/results.json. |
| i. تغییر RolePermission → در همان نشست بدون logout اثر کند (PermissionVersion) | PASSED | Real stage4 sessions window closes and launcher entry disappears on revoke; restore permits reopening in same login. |
| j. MustChangePassword اجبار | PASSED | Prior stage3 real browser forced SSR change-password redirect, password change and re-login; stage3 API gate tests. Not a SignalR criterion. |
| k. بی‌کاری (مقدار تست ۱ دقیقه از settings) → خروج | PASSED | Prior stage3 actual browser expiration after 68 seconds despite permission polling; Node idle test also green. |
| l. grep هیچ رمز/کلید در repo | PARTIAL | Prior staged-diff scans reviewed credential identifiers/runtime generation with no long literal assignments found. A new complete repository scan was not executed in this interrupted followup. |

## Phase closure and backlog (ERP-053)

The product owner authorized closure of the security phase and merge to main under ERP-053. This is a scope/phase decision, not a claim that unverified checks passed. Historical acceptance evidence below remains historical; the ERP-052 remote migration attempt was blocked by execution approval and is not asserted as deployed here. No new security implementation is part of this packaging task.

Deferred security verification backlog:
- Full SignalR payload audit against the exact access/refresh tokens issued to the actual BFF session; the previous known-token scan is insufficient for this claim.
- Complete criterion l: repository-wide secret/key scan (and history audit where applicable); prior staged-diff checks are not a complete scan.

Sales/customer-order implementation must wait for the architect's work package and approved design.

## Supplemental UI/security coverage (not original a–l)

Node move, actual action-catalog selection, real audit date filtering/pagination, both themes in normal/maximized ERP041, inherited-visible tree screenshot and exact actual-BFF-token transport comparison remain pending followup execution. Existing completed browser evidence remains valid but does not prove these additional checks.

### Interrupted followup recovery

The tracked handle `proc_36ee71418340` was not recoverable (`not_found`). No followup result JSON or Web/API log exists; `stage4-followup/` is empty. The live process listing showed no ERP hosts or probe children. Therefore no followup success is claimed. The external probe contains a log-free startup hook and private Unix socket design for reading actual BFF session tokens in test process memory only; it is not production source or a production debug endpoint.

A requested exact-account cleanup command did **not run**: the execution tool returned `BLOCKED: no approval channel is available ... gateway turn ... has ended`, explicitly prohibiting retry/rephrasing. Current exact SQL probe-account state therefore remains unverified after the interruption. The last completed stage4 run independently verified disabled/hash-cleared/token-revoked state, but that historical result is not asserted as a fresh readback. Resume execution in an interactive turn before claiming current cleanup, further probes, scan, build/test or a followup commit.

## Known gaps / honest qualifications

Rendering RED→GREEN tests were used for the seven components, registry, BFF adapter and catalog endpoints. The tree-state semantics have an explicit unit test. The initial component tests did not individually drive every mutation function; no claim of 100% strict TDD coverage is made. Read-only fixture routes were corrected to return proper DTO types after recognizing that catch-and-render could mask fixture errors. A password-input test initially passed before fixture strengthening; it is not RED→GREEN evidence for that behavior.

Fine-grained roles may require multiple read grants: role-grants UI consumes roles and nodes catalogs, and users role assignment consumes roles. Those endpoints retain their approved existing independent policies; no broadening was introduced. Node kind selection is constrained by parent depth as required by the API, rather than a free independent Kind field. Visual inheritance was verified in DOM but the saved tree screenshot is scrolled to the bottom and does not display inherited sessions rows.

Scratch helper first build reported a transitive `Microsoft.Bcl.Cryptography 10.0.2` advisory outside repository central package management. The repository build itself uses centrally pinned 10.0.16 and has zero warnings. This scratch-only warning was not silently counted as a clean production build.

No merge or push performed. Stage 4 is **partially accepted**, not declared fully complete, pending the listed gaps and architect review.
