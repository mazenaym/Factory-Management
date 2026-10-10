# Responsive specification
Planning only. Arabic RTL at every width; complete data/actions stay available. These recipes apply to each S entry through its named family and all P modes through their explicit mobile columns in page-by-page-ux.md. Browser snapshots are a future gate, not claimed evidence.

## Viewports and shell
| Size | Rail/header/content | Grid and actions |
|---|---|---|
| Large desktop1440–1920+ |240px right rail,24px margins,content max1600px |12-column,8+4 form/review; title and primary action same row |
| Laptop1024–1439 including1366 |216px rail,24px outer margins,16px gaps; about1102px usable at1366 |Two field columns only at≥260px each; dense44px rows, review3/9 only when fits |
| Tablet600–1023 |Rail becomes existing right drawer; header title/action wrap;16px margins |One main column, optional2 field columns by measured width; local tabs become labelled expandable list |
| Mobile320–599, target360 |12px margins gives336px content;44px controls; right drawer min(320px,90vw) |One column; label above field; cards/record disclosures; primary and secondary wrap to full usable width |

Replace the present760px nav transition consistently at the chosen1024 breakpoint during a separately validated B-X01 task; nav overlay, inert, Escape, Tab and return focus are preserved. This is a presentation threshold change, not authorization. At200%zoom the same measured-width recipes activate. No fixed viewport-height container may hide form/error/action content. Sticky headers/review summaries must not cover focus targets; on360px use normal-flow submit area by default.

## Family recipes
| Family / exact S references | Desktop and1366 | Tablet | Mobile360 |
|---|---|---|---|
| Login S01 |Centred max420px credential panel; local brand |Same max width with margins |Full-width form; password/reveal remain adjacent and44px; error wraps |
| Recovery S02/S10/S28 |Narrow consequence/recovery panel; trash split parent/round lists |Single list group |Labelled complete cards; restore reason/eligibility visible; request ID wraps |
| Dashboard S27 |Five quick actions wrap; current facts and period panels distinct; due/activity rows |2-column metrics, actions wrap |One-column panels; show all five actions; no mini unreadable charts |
| Lists S03/S17/S20/S33/S38/S41/S44/S46/S51/S54/S57/S62 |Semantic table; filters wrap; identity and row action stable |Priority columns plus complete details disclosure |Card per same row; identity/status, key amount/date, all omitted columns in “كل البيانات”; existing actions visible |
| Association S04 |12 cards same page, due summary/schedule and focused card |Single/2card grid if minimum320px |Single card; due rows as labelled cards; round schedule accordion, all payment/edit/delete/history available |
| Master/forms S05–S07/S12/S16/S18/S21/S23/S25/S29/S34/S37/S39/S45/S58/S61/S64 |Field groups2 columns;review beside if space |Stack groups/review,2 fields only if fit |One field column; exact names/tokens retained; no hiding notes/contact/opening debt on mobile |
| Corrections S08/S09/S13/S26 |Original/current side-by-side; reason/date below; blocked/completed panel |Original then proposed and reason |Stack evidence before corrective form; no “delete” shortcut replacing reversal; history fully expandable |
| Party/detail S19/S24/S30/S40/S43/S48/S53/S56/S59/S63 |Summary/evidence then full tables/disclosures; action near relevant state |Summary blocks wrap, evidence below |Labelled original/current metrics; table-to-record; cancellation/reason/adjustment remain distinct disclosures |
| Inventory/trace S31/S32 |Current batch table; trace sections source/movement/children |Record rows with expandable lineage |Batch cards; each ancestry/transaction as full labelled record, exact IDs and estimates; Employee fields stay absent |
| Directory S35 |Compact grouped catalog links |2-column link groups |Single labelled list, every existing destination available |
| Workbench S36 |Stage columns with selected panel; retain alternatives/children |Stack stages, selected batch first; no min275px columns offscreen |Stage sections/labelled counts only existing data; complete batch cards; no forced wizard or false stage order |
| Attendance S14 |Worker table with status/fraction/overtime/notes; recorded and locked separate |Worker rows become groups with same indexes |Worker fieldset/card; status radio full labels, conditional fraction, overtime,notes; one atomic submit; no per-card save |
| Invoice S47/S52 |Line table; manual allocation editor within sale row; totals review |Each line labelled group; totals below |Each item card identity/quantity/unit price; same add/remove and contiguous arrays; allocations nested cards, every batch/date/available field accessible |
| Transform S42/S55 |Inputs and output sections; separate discarded loss/cost; reconciliation beside |Inputs then outputs then loss/cost and reconciliation |One card per input/output; no merged waste; exact mass discrepancy visible near submit; retains every indexed field |
| Report S11/S22/S49/S50/S60 |Mode-specific table; full-result totals distinct; print current page |Priority columns and all-fields disclosure |P01–P20 recipe: identity and key financial/status fields first, all remaining fields labelled inside same record |
| Cheque S15 |Management table plus pending actions/evidence |Due/party/amount/status visible; rest expandable |Cheque card all fields; pending action list and terminal evidence; focused/hash row opened |
| Global X01–X13 |Shared contracts; print and inactive-source exceptions |Same authorization and data |No extra query/no dropped hidden field/no resurrected legacy source |

All64 S IDs appear in these recipes. X06/X07 party dialog and X08 payment dialog: viewport-width panel on mobile, body scrolls, title/close always reachable, footer flows if keyboard reduces viewport. No nested modal. Keyboard opened navigation drawer keeps underlying document inert; closed drawer cannot retain focus.

## Complete-data rule
Maintain one semantic source of values/forms. Prefer responsive CSS and labelled disclosure within a row; if mobile renderer is necessary, it must render the same model once per active representation. Never duplicate submit inputs/IDs or focusable actions in hidden desktop/mobile copies. CSS-hidden sensitive fields remain a data leak: preserve server-side Employee exclusion.

Each P entry specifies priority fields and full columns. Mobile “كل البيانات” exposes every supplied table column, source link, correction/user/UTC/note, reason and null explanation. Long notes/names wrap; IDs may break without changing clipboard value. A small horizontal scroll fallback may remain for comparison matrices, with visible scroll cue and keyboard access, but every record also has a usable all-fields view. No business totals are calculated by summing mobile cards.

## Filters and pagination
Stack same GET controls; optional filter disclosure opens on errors/active scope. Effective scope remains visible outside disclosure. Reset uses existing route/query semantics; do not remove ignored submitted controls until approved. Page size/order/focus injection/next heuristic unchanged; show exact count only where provided. At360px page controls wrap and remain named44px targets. Empty last page is not evidence that service returns a known total.

## Print adaptation
Print uses table representation with all columns, not collapsed mobile cards; existing rendered records only. Temporarily expand evidence, repeat headings, show filter/date/page scope, restore screen state afterwards. Verify A4 portrait/landscape in supported browser; no clipping on fourteen-column expense ledger or lineage/cost reconciliation. Keep role restrictions and historic signs.

## Runtime acceptance samples
At1920,1440,1366,1024,768,600,360 and320px: Arabic long names,100invoice rows, multiple allocations, mixed-stage inputs, long reason/notes, all97 variants, errors and conflict. Verify200%zoom, keyboard, modal and on-screen keyboard, focus not obscured, touch44px, no page-wide overflow except intentional comparison region. Compare desktop/mobile record fields and submitted FormData, authorize Employee versus Finance, and compare printed data/scope. Use disposable data fixtures and never production mutation.
