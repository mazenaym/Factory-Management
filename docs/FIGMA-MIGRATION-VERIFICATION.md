# Figma MVC migration — implementation and verification

Completed 8 October 2026. Analysis was saved before implementation in `FIGMA-MIGRATION-ANALYSIS.md`.

## Delivered

- Shared Razor shell with the reference navy sidebar, white topbar, seven primary navigation destinations, settings destination, role-aware links, active states, signed-in identity and POST logout.
- Local Cairo 400–800 fonts (OFL license included), reference SVG icons, color tokens, spacing, radii, borders, shadows, compact controls, tables, badges, alerts and dialogs.
- Dashboard horizontal quick actions, KPI cards, stock bars, follow-up alerts, navy account balance strip and activity table, populated exclusively from the existing ViewModel.
- Operations stage board with real batches, current-page counts, remaining unit costs, selected-batch state and preserved search/pagination. Extra material stages remain accessible.
- Purchase/sale headings and grouped forms, document lists/statuses/empty states, report summary, account tabs and consistent extension pages for inventory, catalog maintenance, associations, workers, attendance, payroll, expenses and corrections.
- Responsive sidebar drawer with Escape, focus containment, focus restoration and hidden-drawer inertness; scrollable wide tables and batch columns, stacked mobile forms, reduced-motion and print styles.
- Arabic error page retaining the existing request identifier.

The MVC application uses no React runtime, Vite build or Tailwind dependency. Bootstrap, jQuery, Razor tag helpers and the existing workflow scripts remain in place. `figma.css` is loaded after `site.css`; it adapts the design without changing the direct-child structures used by dynamic line scripts.

## Preservation evidence

`python scripts/verify-ui-contracts.py` passes:

- 190 controller, service, entity, ViewModel, helper and database files match the pre-migration SHA-256 hashes.
- 80 existing Razor view/partial models, form controls, actions, request keys, validation and explicit anti-forgery contracts are preserved. Layout and Error are excluded from the generic comparison; the moved logout form is verified by HTTP.
- `workflow.js`, `opening-inventory.js`, `associations.js` and `login.js` are byte-for-byte unchanged. `site.js` only delegates the redesigned shell's menu toggle to `figma.js`.

No Git repository was present. Original UI files are backed up in `.artifacts/ui-before/`; hashes are in `.artifacts/ui-baseline.json`.

## Executed checks

| Check | Result | Evidence |
|---|---|---|
| `dotnet build --no-restore` | Passed, zero warnings/errors | Razor views compile with the application |
| `node --check wwwroot/js/figma.js` | Passed | JavaScript syntax |
| Existing `--self-test` suite | 1,111 checks passed | `.artifacts/figma-self-test.log` |
| Opening inventory HTTP suite | 31 passed | `.artifacts/figma-opening-http.log` |
| Production cost HTTP suite | 37 passed | `.artifacts/figma-production-http.log` |
| Sales COGS HTTP suite | 26 passed | `.artifacts/figma-sales-http.log` |
| Profitability HTTP suite | 52 passed | `.artifacts/figma-profit-http.log` |
| Expense classification HTTP suite | 38 passed | `.artifacts/figma-expense-http.log` |
| New page/form HTTP suite | 313 checks, 80 page/state renders | `.artifacts/figma-pages-http.log`, `.artifacts/figma-http-pages.json` |

HTTP tests use disposable databases. The page suite exercises successful association, cheque, expense, advance, attendance, payroll and opening submissions; invalid catalog/party/worker/association/payroll/cheque forms; anti-forgery inputs; report sections; detail, edit, delete-preview, correction and historical-review views. Existing HTTP suites cover retry behavior, anti-forgery rejection, role authorization, cancellations and costing. An initial fixture failure was caused by the test attempting to clear expense treatment without also clearing the constrained allocation status; correcting the fixture required no application change.

## Browser verification

Chrome was connected and used against an isolated seeded development database at `http://localhost:5188`.

- Desktop screenshot inspection: dashboard, purchase entry, accounts and operations board. Sidebar logo wrapping was corrected after inspection.
- 390×844 responsive checks: dashboard/drawer, purchase entry, sale entry, production entry, opening inventory, daily attendance, accounts, associations, general reports and profitability. Checked RTL, page bounds and visible controls. Wide tables/kanban retain their own horizontal scrolling.
- Drawer opens/closes and exposes navigation with updated `aria-expanded`; closed mobile navigation is inert.
- Purchase: 100 kg × 12.50 = 1,250.00; paid 250 = remaining 1,000.00. Adding a line preserves totals and indexed names. Supplier modal opens with its existing fields and closes back to the invoice.
- Production: 350 input, 320 good output and 30 discarded waste yields zero difference and 175.00 operating cost at 0.50/kg. Increasing output to 321 displays the Arabic imbalance warning. Waste reason remains required.
- Active account tab/sidebar states and real navigation were observed. No browser console errors were recorded on the inspected pages.
- Screenshots: `figma-dashboard-desktop.png`, `figma-accounts-desktop.png`.

## Scope and remaining limits

The supplied React file contains mock financial amounts, monthly trends, stock-stage percentages, autosave text and inactive controls. These were not imported as business behavior. Dashboard collections retain their original meaning; no invented profit calculation was substituted. Paginated list results are not presented as monthly totals. Stage-board counts explicitly refer to the current page. Data-heavy forms retain additional fields absent from the reference.

All routable page families were compiled and exercised through HTTP, with representative desktop/mobile browser inspection. This is not a pixel-diff certification or an exhaustive browser test of every record, validation permutation, viewport or browser engine. Print rules were updated but printed output was not visually inspected. The legacy unrouted `Home/Privacy` view and plain-text `Account/Denied` response retain their existing behavior.

The preview database contains development fixtures only. It is separate from the configured factory database. Nothing was deployed.
