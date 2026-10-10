# Design system — Industrial Olive, proposed
Documentation only; tokens are a starting visual direction awaiting approval. Aim for a factory ledger/workbench: warm paper, olive controls, clear Arabic type, quiet dividers, compact evidence. No gradients, decorative charts, glass, oversized metric tiles or extra accent palette.

## Tokens
| Token | Value | Use |
|---|---|---|
| background | #F4F2E9 | App canvas |
| surface | #FFFEF8 | Forms, tables, detail panels |
| text | #263128 | Titles/body/numbers |
| text-muted | #5C6658 | Descriptions; never faint placeholder-only labels |
| primary | #4D5B32 | Primary action/active navigation |
| primary-hover | #3B4825 | Hover/pressed; white label |
| on-primary | #FFFFFF | Primary label |
| divider | #D8D9CC | Decorative separators only |
| control-border | #7A826A | Input boundary and necessary control outlines |
| focus | #775C16 | Outer2px focus ring,2px surface gap |
| success | #286044 | Success text/icon/border |
| warning | #785312 | Warning text/icon/border |
| danger | #9B3431 | Destructive text/button/error |
| information | #3C5F68 | Scope/evidence explanation |
| disabled-surface | #ECEDE3 | Disabled fill, visible label and reason |

State backgrounds use surface with a narrow colored edge and icon/word; no meaning communicated by color alone. Decorative divider fails essential-boundary contrast and must never serve as the only input boundary. Disabled controls are legible and described even where contrast exemptions exist.

## Typography and numeric rhythm
Use existing locally served Cairo400/500/600/700/800; no external font dependency. Body16px/1.65, field15px/1.5, label14px/600, table14px/1.55, table heading13px/700, page heading24px/700 (mobile22), section18px/700, small explanatory13px. Never shrink key financial evidence to10–12px. Large desktop may use spacious16px tables; density is a presentation option, not a persisted user feature.

RTL is document and component default. Monetary/quantity/date/identifier spans use LTR isolation with tabular numerals and explicit adjacent unit; long Arabic names wrap. Negative signs stay with number; credit labels remain textual. Keep current culture, currency symbol and existing formatting helpers; do not invent a currency switch. Unknown/unavailable = “غير متاح” with reason, zero =0. No dash that implies zero. Three-decimal KG/fraction/overtime and four-decimal unit prices retain exact raw datasets and submitted precision; existing two-decimal display remains baseline pending D07. Six-decimal cost allocation/residual is server evidence, never recomputed from displayed amounts.

## Spacing, sizing, grid
Scale4,8,12,16,24,32,48px. Radius4px inputs/buttons,6px panels; shadow only drawer/modal elevation,1px quiet panel border. Minimum input/button height44px; desktop dense row minimum44px,mobile48px; table header40px. Textareas minimum96px. Icons18–20px plus label; icon-only actions get accessible name and44px target. Long headings wrap, no clipping. Primary button horizontal padding20px,secondary16px.

Breakpoints: mobile0–599, tablet600–1023, laptop1024–1439 (1366 test), desktop1440+. Rail240px at desktop,216px laptop; shell gap24/16,content max1600px,center only within usable region. Grid12 columns with24px desktop/16px laptop gutter; forms8+4 editor/review, tablet single column,mobile full width with12px page padding. Width calculation at1366:1366−216−48≈1102px usable. Field grid2 columns when each gets at least260px; never force two at360px.

## Components
| Component | Specification | Contract / states |
|---|---|---|
| Buttons | One olive primary; outlined secondary; text tertiary; danger only actual destructive action | Native type/submit/form unchanged; visible focus/hover/pressed/disabled/busy labels |
| Inputs | Persistent top label, required marker with legend, optional helper, inline Arabic error | Preserve name/id/value/min/max/step/maxlength/data-*; aria-describedby joins helper/error |
| Selects | Native select default, searchable existing data-filter-select only | Keep option value/caches/options-updated; no new async catalog API |
| Dates | Existing native date controls with visible Arabic label and textual date range | Do not replace with new calendar library; DateOnly parsing/business date unchanged |
| Field groups | fieldset/legend for radio groups, contact/amount/treatment/row groups | Hidden inputs/tokens owned by same form, checkbox hidden false retained |
| Tables | Caption or labelled heading, scoped headers, numbers aligned consistently, wrapped name, row action column | All columns available; totals labelled whole-result/page; no invented counts |
| Tabs | GET local navigation with aria-current; selected state text/edge | tab/type/section names and authorized destinations unchanged |
| Rail | Right fixed rail, group label, active parent and child; compact footer catalogs/account | Role gating matches server; drawer keyboard/inert/focus preserved |
| Cards | Use for batch, association and mobile rows; header/object/status, key figures, evidence disclosure | Not empty decorative containers; same object identity/actions/data |
| Status | Text+icon; Draft/Finalized/Paid/Cancelled/Pending/Returned/etc follow stored enum | Do not merge corrected, archived, consumed or unknown states |
| Modals |640px max party dialog,560px installment; header/close,form,error,footer; mobile full width | Bootstrap ownership, focus trap/Escape/return; no nested invoice form |
| Drawer | Navigation only by default, width min(320px,90vw), RTL right edge, dim overlay | Existing overlay/close/inert/Tab/Escape behavior; filter drawer optional B with same GET fields |
| Notifications | Success/error region below title; error summary near form; dismiss only when existing | Preserve TempData/ModelState strings; role=status for success,alert for blocking error |
| Loading | Text “جارٍ الحفظ…” after valid serialized submit; page navigation progress optional local indicator | No false async data state; restore on failure/pageshow; keys never regenerated on retry |
| Empty | Distinguish no records, no filtered match, consumed/locked, unavailable evidence | Existing create/reset/back links only if authorized; no invented data/action |
| Confirmation | Object+consequence+reason and same browser/server confirmation where used | No “undo” affordance without supported restore/reversal |
| History | Before/after,original/reversal,user,UTC,labelled limits; evidence links | Immutable originals, exact sign/date and source lineage |

## Interaction and accessibility acceptance
Logical DOM order matches RTL reading and keyboard sequence. Skip link reaches main. Every input has unique explicit label; row renumber updates name/id/label/validation references. Invalid form: open containing disclosures, focus summary then link to exact field; retain Arabic server errors and entered data where current response does. No automatically dismissing critical errors. Keyboard row add/remove, disclosure, modal and allocation controls have names; after removal move focus to adjacent row or add button.

Target contrast: normal text4.5:1, large text3:1, essential nontext/focus boundary3:1 against adjacent colors. Token calculations below are local sRGB checks, not rendered-browser certification. All hover,selected,error,disabled and overlay states need runtime checks at200%zoom, text spacing and320/360px widths. Respect prefers-reduced-motion; transitions≤150ms and no essential animation. Do not use CSS visual ordering to falsify keyboard order.

## Printing
Print existing rendered page only. Header shows report title, effective filters,date basis,page and print scope; no all-row export claim. Remove rail/buttons/filter editor,retain filter summary,data,all supplied totals,evidence statuses. A4 landscape for wide ledgers, portrait for short forms/details; repeat thead,avoid splitting identity/amount pairs,expand data disclosures for print and restore previous screen state after print. Browser verification required; do not call window.print before preparation. No hidden Employee costs can become visible in print.

## Implementation discipline
Use shared tokens after inventorying active site/figma/login consumers. Preserve Bootstrap widgets and exact script hooks; no framework replacement required. Prototype static representative fixtures first. CSS consolidation, semantics and interaction changes land separately with payload and keyboard regression.

## Calculated token contrast

| Pair | Foreground | Background | Ratio |
| --- | --- | --- | --- |
| text/surface | #263128 | #FFFEF8 | 13.39 |
| muted/surface | #5C6658 | #FFFEF8 | 5.94 |
| white/primary | #FFFFFF | #4D5B32 | 7.35 |
| border/surface | #7A826A | #FFFEF8 | 3.98 |
| focus/canvas | #775C16 | #F4F2E9 | 5.63 |
| danger/surface | #9B3431 | #FFFEF8 | 7.1 |
| warning/surface | #785312 | #FFFEF8 | 6.83 |
| success/surface | #286044 | #FFFEF8 | 7.3 |
| info/surface | #3C5F68 | #FFFEF8 | 6.86 |
