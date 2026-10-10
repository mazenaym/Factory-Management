# B00 — component library specification
Design-only, provisional. Build reusable Figma components with Auto Layout, Arabic copy and state variants; Stitch should imitate the same anatomy. No library/framework implementation is requested. Use [visual direction](visual-direction.md) for tokens and frame widths.

## Foundation
Cairo local font family as existing app:400 body,500 labels,600 emphasis,700 headings,800 sparingly. Body 16 px/1.65; field 15 px/1.5; label 14 px/600; dense table 14 px/1.55; header 13 px/700; note 13 px; section 18 px/700; title 24 px desktop/22 px mobile. No critical financial text under 14 px. Line-height grows for Arabic marks; never tightly crop glyphs. Native date/number/select affordances visually custom enough to avoid Bootstrap defaults, without inventing different data behavior.

Spacing 4/8/12/16/24/32/48 px. Input/button 44 px minimum; mobile worker status controls 48 px; table row 48 px starting,44 px permissible desktop short row, wrap expands height. Input radius 4 px, panels 6 px,1 px structural rule, shadow only overlays. Essential boundary #7A826A, decorative #D8D9CC. No noisy icon per metric/card.

Numerical spans isolated LTR, tabular numerals, decimal and sign alignment; Arabic labels RTL. Dates and reference IDs also isolated. Keep existing western/locale formatting choices and ج.م currency. Width reserve for long amount and unit; no clipped minus sign. Do not convert every numeral to Arabic-Indic merely to match copy. Unit close to value but separate for consistent alignment. Unknown/null labels retain original source meaning; do not render as 0.

## Component anatomy and state inventory
| Component / Figma name | Anatomy and geometry | Variants / interactions | Preservation annotation |
|---|---|---|---|
| Shell/Rail |Right 240/216 px, column labels+active 3 px olive edge; footer catalogs/account |Active parent/child, drawer open/closed, keyboard focused |Role/server routes; Logout stays POST; no new privileges |
| Shell/Header |Breadcrumb optional safe parent, title+subtitle, normal action group; min 72 px |Normal/wrapped/mobile, notification below |No danger mutation in header |
| Button |Label, optional purpose icon,44 px, min label-dependent width, padding 16–20 px |Olive normal submit; neutral secondary; quiet link; outlined danger; focus, busy, disabled |Corrective outlined danger has less emphasis than safe navigation; type/form ownership preserved |
| Field/Text |Label required legend,44 px input, optional helper, error |Empty/filled/focus/invalid/disabled/read-only |Exact name/id/rawvalue/token annotations; disabled not used to suppress ignored filters |
| Field/Numeric |Top label with unit; LTR value; helper precision separate |Formatted blurred; precise focus; invalid; small nonzero sample |data-precise-value versus formatted display;3/4/2 decimals per binding; no floating-point policy invented |
| Field/SelectSearch |Existing search input plus native select as two separate controls; clear labels |Query/no matching option/selected/error/new inline option |data-filter-select/options-updated; no new remote typeahead |
| Field/Date |Native date glyph/control plus persistent date label |Range helper/invalid/required |DateOnly/current business day; preserve min/max only where source |
| Field/StatusGroup |fieldset+worker-specific legend;3 labelled native radios |Unset/Present/Absent/PartialDay/focus |No default absence, present=1, absent=0, partial 0<1; all-present never submit |
| Disclosure |Text title+small chevron,44 px target, body border rule |Closed/open/contains-error/focus |Invalid fields open; all advanced inputs retained even closed |
| Ledger/Header |Caption/title/scope, unit-labelled header row,1 px baseline |Default/print/mobile event header |No false total count/date basis |
| Ledger/Row |RTL identity cells, aligned amount/date, status, row actions; wrapnames |Normal/selected/error/corrected/unknown |Same object IDs and current/history sign/date |
| Editor/PurchaseLine |Item row number/select; KG/price; computed total; remove inrow |One/many/invalid/removed focus |Lines indexes and rawprecision; line preview not server accounting |
| Editor/TransformLine |Batch/available/date or output item; KG; remove; normal/waste class annotation |Input/output/sellable waste/loss validation |Outputs in two groups are one Lines array; no recipe enforced |
| Editor/AttendanceWorker |Worker name, status group, overtime, partial/note disclosure |Unrecorded/Partial/error/read-only history |Separate recorded and payroll-locked groups, exactset atomic |
| Metric/RegisterCell |Label, amount/unit, one-line basis; max~104 px tall desktop |Period/current/unavailable |No decorative sparkline/new comparison |
| Evidence/Origin |SourceID/party/date/KG; estimate note; existing link |Single/multiple/opening/consumed |Estimated ancestry not physical proof; no revaluation |
| Status/Text |Plain text+thin border or tiny dot with label |Pending, paid, late, consumed, corrected, etc source enums |Never color-only; no generic merge |
| Notice |Icon optional, narrow state edge, body text, existing link |Info, warning, error, success; focus summary |Exact Arabic server errors and existing result; no invented retry |
| Empty/Section |Specific sentence plus existing allowed action/reset |No data/no match/no eligible/blocked/unavailable |No create link when unauthorized or no relevant endpoint |
| Modal/Party |max 560–640 px, headerclose, Name/Phone, error, footer |Open, invalid, saving, servererror, success/returnfocus |Independent form+token, JSON{id, name}, invoice intact |
| Nav/Drawer |min(320 px,90 vw), rightedge, overlay, close, list, footer |Open/focus/inert/Escape |Closed panel not tabbable; returntrigger |
| Scope/ReportFilter |Mode/type row; applied filters; secondary ignored group with explanation |Expense, Inventory, Sale, Cheque, all other modes |Same enabled names/query values; no disabled ignored controls or fake applied chips |
| Evidence/ExpenseEvent |Date/description/signedamount, category/treatment, event, complete evidence |Original/negative reversal/unknown/direct/overhead |All 14 columns and existing Details/review/reverse destination |
| Correction/Region |Top structural separation, original facts, consequence, date/reason, dangeroutlined submit |Eligible/blocked/completed |No normal oliveprimary for reversal; completed/blocked no form; fullamountimmutable |
| Print/Report |Title, scope/page, datebasis, repeatingheaders, complete rendered table |Landscape expense, other currentpage |No all-results export, disclosure preparation annotated |

## Action hierarchy
Normal primary actions: save purchase/production/attendance or show report. Dashboard action set is a task launcher, not five competing giant primaries. Workbench recommended operation can be olive only when it is an ordinary authorized creation link. Existing alternate paths remain text/outline.

Financial reversal: safe “رجوع للسجل” stays easily discoverable at header; corrective submit lower in separated area with outlined red border, text+consequence. No added modal, checkbox, reason prefill, partial amount or automatic retry. A visual danger region is not an additional server confirmation.

Unsaved-row removal: plain named 44 px contextual control near row; red focus/hover optional but no excessive full red tile. Accessible name includes row/item/worker context. Does not invoke posted-document deletion.

## Layout rules and implementation handoff
Auto Layout uses logical reading sequence: RTL row starts with identity/label at right; field groups flow top to bottom. Avoid Figma absolute placements that force implementation to CSS-reorder an incorrect tab sequence. Overlay constraints and focus outline inset/outset shown. Form components retain ownership: invoice and party modal are different forms; GET filter and POST roster different; one active input representation per binding on mobile.

At 1440/1366 use actual content widths 1152/1102. At 1024 use 776 px single editor, not shrunken side panels. At 768 use 736 px and nav drawer. At 360 use 336 px and every screen's bespoke mobile structure in its handoff. All text samples should include long Arabic name,3-line note, large amount, negative amount and 0.001 KG. No duplicate desktop/mobile inputs in hypothetical implementation.

## Precision specimens
Show a purchase price raw 1.2345 and KGraw 1.001 in edit focus; blurred display follows existing formatter (two-decimal baseline). Add designer annotation “display rounded; raw submit preserved,” outside product artwork. Transformation mismatchraw 0.001 may display 0; do not create a green valid state based on rounded display. Existing validation message remains visible; optional exact-difference wording is a proposed presentation decision to review, not an approved global display change.
Money 2; overtime/fraction 3; new cost/KG4; underlying allocation may 6. Do not reconstruct historicalcosts from visible tables.

## Accessibility and contrast
Targets: normaltext 4.5:1, large 3:1, necessaryboundary/focus 3:1. Current token preliminary ratios:ink/surface 13.39, muted 5.94, onolive 7.35, border 3.98, focus/canvas 5.63. Measure rendered composites, hover/error/selected, including overlay and compressed text, before passing review. 2 px focusring+2 px gap, minimum 44 px pointertargets, modal focus trap/Escape, landmarks/skip, unique labels/caption/scopedheaders and error links. No focus-ring removal.200%zoom/textspacing/longArabic/keyboard/screen-reader review recorded.

## State-file requirements
Each component includes default, hover, focus, disabled, error and busy only where applicable; not every read-only table needs a spinner. Date/type filter navigation is an existing server-rendered GET, not live querying. Page empty/error/no data do not imply a network skeleton. Use notes for current unsupported retention or error routing rather than fabricated successful behavior.
