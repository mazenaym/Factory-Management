# Task 01 — safe foundation and S35 pilot

Implemented on 2026-10-10 (Africa/Cairo), branch `codex/redesign-foundation-s35`, baseline `dcfc453` (`main`). Status: implementation complete for this bounded task; ready for review. Dashboard/business-page redesign is not started.

## Safety checkpoint

Git root was verified as `E:/Projects/inventory`. Git and .NET were available. Working tree before edits had only untracked `docs/design-reference/` and `docs/ui-ux-implementation/`, the task's related exports and audit deliverables; no unrelated source changes. Those directories were preserved. Branch was created from the existing commit without reset/stash/overwrite. Baseline `dotnet build PlasticFactoryManagement.slnx --no-restore` passed with0warnings/0errors.

No application server, production login, database connection, seed, migration, create-user operation or `--self-test` was invoked. Browser checks used a separate temporary ASP.NET Core fixture host, rendering the compiled Razor views with synthetic claims and empty models. It does not register EF/Identity stores or database services, invoke the business controllers, or execute the application's Program.cs. Its GET-only preview route and static-file middleware reject unrelated paths. It cannot certify the application's real authentication/authorization outcomes.

## Exact changed files

Application presentation:

- `Views/Shared/_Layout.cshtml`: load private adapter stylesheet, opt-in shell class, semantic supported breadcrumb; keep all navigation sections, date, notifications, script ordering, skip/main IDs and original Logout POST/tag helpers.
- `Views/Shared/_Sidebar.cshtml`: ledger branding/group label and named navigation; existing destination tuples, Finance/Employee branches, role/name and drawer hooks retained.
- `Views/More/Index.cshtml`: S35 directory hierarchy, local SVG icons, ledger cards and all five original links/text; no form or mutation.
- `wwwroot/css/ledger.css` (new): private `--ledger-*` tokens; shell-only rules and `.ledger-pilot` component foundations. Existing `site.css`, `figma.css`, local Cairo and Bootstrap remain intact.
- `wwwroot/js/figma.js`: align drawer with1023px media query, make background inert while open, retain close/backdrop/Escape/Tab/focus behavior, reset inert/open state at breakpoint transitions; section navigation logic untouched.

Verification:

- `scripts/verify-foundation-contracts.py` (new): current Git-baseline preservation checker.
- `scripts/verify-ledger-shell.cjs` (new): read-only Playwright fixture checks.

Tracking/documentation: this file; updated `implementation-readiness.md`; S35 status annotation in `docs/ui-ux-blueprint/feature-preservation-matrix.md`. Preview artifacts under `docs/ui-ux-implementation/previews/task-01/`: three PNGs, `browser-checks.json`, and fixture host source/project snapshots (`.txt`, not application compilation inputs).

## Visual normalization decisions

The user's Task01 approval authorizes the shared shell and S35 implementation. Where the reference contradicts itself, the approved dashboard HTML/PNG and Industrial Ledger frontmatter take precedence for the visual palette: pale-green canvas `#F0FDEF`, white sheet `#FFFFFF`, secondary surface `#EAF7E9`, ink `#131E16`, olive primary `#36431D` and secondary olive `#4D5B32`. The warm-paper prose alternative is retained as a documented alternative, not mixed into this slice. Header/search/shift telemetry and bottom navigation are not copied from the fixture because they do not match existing shared controls.

Local Cairo remains the typography source; financial numbers/serialization are untouched. Header64px minimum; rail216px at laptop/240px at1440+; drawer below1024px, synchronized in CSS/JS. Desktop margins24px, tablet16px, mobile12px; five directory cards become3/2/1columns. Controls44px minimum in chrome/opt-in foundations; buttons4px, panels6px, thin ledger borders, flat surfaces, no blur/shadows; focus uses the reference's brass `#775C16` 2px outline/2px gap. These choices preserve the dashboard's ledger character while meeting the blueprint's target sizing and keyboard requirements.

Unresolved business-page conflicts remain in `missing-features-and-conflicts.md`: corrective action/confirmation patterns, incomplete mobile bindings, report mode/filter differences and transaction states. Their components are not adopted here. Legacy business components deliberately retain their earlier appearance during the transition; only canvas, shared chrome and available page width change. New input/status foundations are opt-in and not a claim that B-X11 or financial forms are implemented.

## Executed validation

| Check | Result and limits |
|---|---|
| Baseline and final application build | `dotnet build PlasticFactoryManagement.slnx --no-restore`; passed,0warnings/0errors |
| Decimal workflow | `node --experimental-vm-modules scripts/verify-decimal-workflow.cjs`; passed totals/payment/precision/formatter loading checks; no database |
| Current-baseline preservation | `python scripts/verify-foundation-contracts.py dcfc453`;355protected files match Git clean-filtered blobs; edited Razor controls/destinations/auth predicates preserved;27export hashes preserved; private tokens and CSS/JS threshold agree |
| Browser role/viewport checks | Headless installed Edge, Playwright;12cases Owner/Admin/Employee ×1366/360/768/1024; RTL/language/no page overflow, existing nav, logout POST/action/generated token, mobile/desktop visibility, open/close/backdrop/Escape/Tab/focus return passed |
| Drawer transitions and keyboard | Open mobile→desktop→mobile resets; background/sidebar inert; skip link reaches main; passed |
| Shared business-view smoke |12cases: unchanged compiled Dashboard, Inventory, Purchase, Production, Attendance and Expense Report views at1366/360 with empty fixtures. Rendered successfully; business button/input/table computed color/background/radius/font unchanged when adapter is disabled; no JS errors |
| Login presentation contract | Compiled anonymous Login rendered; Email/Password POST controls, generated antiforgery and absence of sidebar verified; actual login/logout not submitted |
| Historical checker | `python scripts/verify-ui-contracts.py` failed before edits at `Controllers/FactoryController.cs`: its older `.artifacts/ui-baseline.json` is stale relative to current Git baseline. Not reported as passing and not repaired in this task |
| Patch whitespace | `git diff --check`; passed |

`scripts/test.ps1` invokes `--self-test`; this integrated database-writing suite was not run. No separate conventional test project exists in the solution. Do not interpret an empty `dotnet test` run as test coverage.

## Preview evidence and reproduction

- [Desktop1366](previews/task-01/more-owner-1366.png)
- [Mobile360](previews/task-01/more-owner-360.png)
- [Mobile drawer](previews/task-01/more-owner-360-drawer.png)
- [Executed browser checks](previews/task-01/browser-checks.json)

The previews render the real compiled Razor templates with synthetic data, not a logged-in database session. Employee fixtures render Inventory, not the Finance-only More body. All More hrefs were checked; real destination controllers were not invoked. Authentication policy integration, production data, populated/long/error fixtures,200%zoom, screen reader, login/logout responses, real business payloads and print remain unverified. No whole-system runtime-pass is claimed.

To reproduce after building: copy `fixture-host.cs.txt` and `fixture-host.csproj.txt` to a temporary directory as `Program.cs` and `Preview.csproj`, update absolute root/DLL paths if needed, then run `dotnet run --project <temp>/Preview.csproj -- --urls http://127.0.0.1:5087`. This is a standalone fixture host; do not substitute the application's seed/test runner. Set `NODE_PATH` to the installed Playwright package directory, `LEDGER_BROWSER_PATH` to the installed Edge/Chrome executable if bundled Chromium is unavailable, and run `node scripts/verify-ledger-shell.cjs` from the repository root. `LEDGER_PREVIEW_BASE` can override the temporary host URL. Stop the fixture host afterwards.

## Completed coverage and remaining gates

S35 presentation implementation is complete for all five directory destinations, with real Razor fixture evidence. Existing authorization remains intact by source preservation; authenticated application integration remains unverified. X01 shell subset (layout/sidebar/header/drawer) is implemented and fixture-verified; do not mark the entire97-row preservation matrix, all X01 consumers, B00 transaction specimens, or B-X11 completed. All other S/P business redesign tasks remain unstarted.

Primary risk is the shared1024px navigation threshold and canvas/content-width change on legacy pages; empty-fixture smoke tests reduce but do not eliminate populated-data risk. Business forms, controllers/services/models/migrations and formatting scripts are unchanged, and rollback is a presentation diff without schema/data repair.

Next recommended task: review this diff/screenshots, then verify the shell with populated disposable fixtures and real authentication in a separate approved nonproduction environment. Only after review should a bounded Dashboard S27 implementation be authorized. Stop at Task01; no Dashboard edits are included.
