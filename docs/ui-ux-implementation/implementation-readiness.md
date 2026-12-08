# Implementation readiness

## Full application implementation update — 2026-10-10

The attached master request approved application-wide implementation and superseded Task 01’s stop before Dashboard and the historical approval gates below. All 64 audited endpoints and 20 report modes now have presentation implementation; the 13 cross-cutting rows have explicit dispositions (X13 remains inactive). Source preservation and compiled browser fixtures passed; authenticated/database transaction outcomes remain unverified. See [delivery report](../ui-ux-implementation/full-redesign.md), [97-row coverage](../ui-ux-implementation/full-redesign-coverage.md) and [41 POST register](../ui-ux-implementation/full-redesign-post-register.md). Historical specifications and functional requirements below remain authoritative; no business invariant is marked runtime-pass.

## Task 01 update — 2026-10-10

The user explicitly approved the visual references and shared-foundation/S35 implementation in Task01. The shell and S35 pilot are now implemented on `codex/redesign-foundation-s35`; build, decimal preservation and isolated Razor/browser checks passed. See [Task01 evidence and exact scope](task-01-foundation.md). The previous audit below remains historical; it no longer means that Task01 approval is missing. No other page redesign is authorized by this update. Transaction-page parity blockers and full authenticated/populated runtime gates remain open. Stop for review before Dashboard implementation.

2026-10-10, Africa/Cairo. Result: ready for handoff review and design amendments; not ready for direct export integration or transaction-page implementation. No implementation approval has been given in this task.

## Audit result

13screen HTML/PNG pairs represent7distinct audited pages: S27, S36, S47, S42, S14, S50 and S26. Six desktop compositions and seven mobile-style compositions were found; two of the mobile-style exports have1600px-wide images. One additional directory supplies only `industrial_ledger/DESIGN.md`. There are no byte-identical HTML/PNG duplicates; paired workflows are intentional variants with parity differences. Files are standalone HTML with repeated Tailwind CDN configuration, inline CSS/JavaScript, remote fonts/icons and one remote manufacturing image in `_6`.

The inventory and design mapping are evidence-backed planning artifacts. Actual browser rendering, accessibility, network independence, submitted payloads, real data, print and server outcomes remain unverified. PNG review and source analysis are not runtime tests. No application startup, financial/stock transaction, database operation, route/controller/service change or Razor replacement occurred.

## Readiness blockers and dependencies

| Gate | Current finding | Required decision/evidence before affected implementation |
|---|---|---|
| Explicit scope approval | User requested audit only | Approve a bounded first slice and its file scope; no implementation follows automatically |
| B00 visual decisions | Palette, sizes, focus, radii, rail/brand, responsive thresholds and reversal hierarchy conflict | Reviewed amended tokens/components and representative desktop/mobile frames; document selected values |
| Functional parity | Missing mobile selectors/costs, incorrect attendance constraints, report modes/filter submission, IDs/routes and demo save states | Corrected design annotations/frames preserving every audited control/state; gap resolution in `missing-features-and-conflicts.md` |
| Shared component coverage | DESIGN.md only; no rendered complete state gallery | Static accessible examples for buttons, controls/errors, tables/disclosures, notifications, drawer and existing modal patterns |
| Framework/asset fit | Export Tailwind CDN/global styles do not match Bootstrap/Razor/local Cairo/current scripts | Approved CSS adapter approach using existing assets; preserve Bootstrap and script/DOM contracts; no framework migration |
| Viewport coverage | Mixed image sizes, no verified320/360/768/1024/1366/1440frame set | Real browser checks at planned widths and200%zoom; full data/actions, keyboard/onscreen keyboard and unobscured focus |
| Role/route parity | Export shells are unconditional fixtures and contain nonexistent destinations | Retain actual role-gated navigation, numeric IDs, POST logout/token, Employee redirect/cost restrictions and existing links |
| Transaction readiness | RequestKey/version/antiforgery/indexed arrays missing or simulated | Before later transaction slices, real FormData/retry/error/concurrency/history evidence for existing contract; no tests against production data |
| Report/print parity | Only Expense mode body; mobile modes/filters/evidence diverge; no print stylesheet | Separate P-mode review; full supplied columns, actual signed events, unchanged filters and current-page print scope |
| Whole-system coverage |57S pages and19P mode bodies unillustrated; cross-cutting states incomplete | Later page-by-page designs or explicitly approved reuse, all97rows/41POST gates before whole redesign release |

Whole-system export incompleteness does not block a carefully bounded read-only pilot after its local design decisions are approved. Financial/stock slices remain blocked until their specific gaps are resolved.

## Recommended first implementation task — B-X01 bounded shell pilot with B-S35

Use the existing read-only “More / settings” directory (`/More`, S35, `Views/More/Index.cshtml`) to exercise approved tokens, Arabic typography, page heading, cards, active navigation and drawer. There is no direct S35 Stitch screen; this is an explicitly proposed reuse of approved shared motifs, requiring review of a static S35 fixture before implementation. S35 links to existing Items, ProductionStages, ExpenseCategories, Reports and Inventory; the slice does not change their page implementations or transaction forms.

Prerequisites: approve palette/type/minimum target/radii/focus and shell decisions; approve the pilot fixture at1366/360 plus tablet; inventory active CSS consumers and existing drawer hooks. The existing B-S35 backlog also lists B-X11 as a dependency; for this no-form/no-number pilot its relevant preservation baseline must be checked, or a narrower dependency waiver explicitly recorded in the approved scope. This recommendation does not mark B-X11 complete or authorize its editor work. References: B00, B-X01, B-X11 and B-S35 in `docs/ui-ux-blueprint/implementation-backlog.md`; S35 literal controls in `docs/ui-ux-audit/screens-and-actions.md`. Full B-X01 touches every page, so this pilot is narrower than a complete global-shell rollout.

Proposed future editable scope, only after approval:

- `Views/More/Index.cshtml`: presentation adaptation around all five existing destinations.
- `Views/Shared/_Layout.cshtml` and `Views/Shared/_Sidebar.cshtml`: minimum shell presentation edits only if required by the approved pilot; retain route/role/date/logout/notification/section-nav/skip-link semantics.
- `wwwroot/css/site.css`, `wwwroot/css/figma.css`, `Views/Shared/_Layout.cshtml.css`: approved tokens and narrowly scoped pilot styles; avoid global selector changes until shared regression is reviewed.
- `wwwroot/js/figma.js`: only if required for an approved presentation adaptation; retain existing drawer/keyboard/focus behavior. Script edits are not a default dependency.

Read-only verification dependencies: `Controllers/MoreController.cs`, `Views/Shared/_Notifications.cshtml`, `Views/Shared/_Icon.cshtml`, `wwwroot/css/cairo.css`, `wwwroot/js/site.js`, existing Bootstrap assets. Controllers/services/routes/models/database/migrations/authorization and all financial/stock pages remain outside editable scope. If shared markup is unnecessary, leave it alone and scope styling to S35 first.

Acceptance for the future pilot:

1. All five S35 links and every existing shared authorized destination remain reachable; no fabricated Stock/search/monitoring/notification endpoint.
2. Arabic RTL and long labels remain readable at320/360/768/1024/1366/1440; approved rail/drawer thresholds and200%zoom work.
3. Skip link, unique main/nav IDs, active context, Tab/Escape, backdrop close, inert/focus return, local fonts and named44px controls pass keyboard review.
4. Admin/Owner S35 access and existing Employee-only inventory navigation/redirect stay unchanged; no CSS-hidden sensitive data.
5. Rendered smoke checks of Dashboard, Inventory, Purchase, Production, Attendance and Report show no shared CSS/layout regression; no mutation submission needed. Logout form method/token contract can be inspected without posting it.
6. No forms, arrays, number formatting, financial totals, stock availability, server response or business state transitions change. Shared regression risk is addressed by narrow scope and review, not by assuming read-only means no risk.

Deliver a small reviewable diff and viewport/keyboard evidence before approving broader shared-shell rollout. Rollback is the scoped presentation diff; no migration or data repair should be necessary.

## Approval boundary

This task ends with the five documentation files. Next action is user review of blockers and the proposed pilot. Wait for explicit implementation approval; the export audit does not authorize B-X01, B-S35 or any transaction redesign.
