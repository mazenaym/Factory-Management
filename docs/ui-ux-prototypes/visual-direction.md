# B00 — visual direction and handoff index

## Full application implementation update — 2026-10-10

The attached master request approved application-wide implementation and superseded Task 01’s stop before Dashboard and the historical approval gates below. All 64 audited endpoints and 20 report modes now have presentation implementation; the 13 cross-cutting rows have explicit dispositions (X13 remains inactive). Source preservation and compiled browser fixtures passed; authenticated/database transaction outcomes remain unverified. See [delivery report](../ui-ux-implementation/full-redesign.md), [97-row coverage](../ui-ux-implementation/full-redesign-coverage.md) and [41 POST register](../ui-ux-implementation/full-redesign-post-register.md). Historical specifications and functional requirements below remain authoritative; no business invariant is marked runtime-pass.
Status: design specifications and generation prompts only. No rendered prototype has been generated or visually approved. Industrial Olive is a starting exploration, not an approved palette. No application files, routes, behavior or database are changed.

## Deliverables and authority
| Screen | Handoff | Coverage |
|---|---|---|
| Dashboard | [dashboard-S27.md](dashboard-S27.md) | S27, X01 |
| Operations Workbench | [operations-workbench-S36.md](operations-workbench-S36.md) | S36, X05, X01 |
| Purchase Entry | [purchase-entry-S47.md](purchase-entry-S47.md) | S47, X06, X11 |
| Production Transformation | [production-transformation-S42.md](production-transformation-S42.md) | S42, X11 |
| Daily Attendance | [daily-attendance-S14.md](daily-attendance-S14.md) | S14, X11 |
| General Report with dense expenses | [general-report-S50.md](general-report-S50.md) | S50, P01–P14, especially P07, X12 |
| Financial Reversal | [financial-reversal-S26.md](financial-reversal-S26.md) | S26, X09 |
| Components | [component-library-spec.md](component-library-spec.md) | Shared anatomy, states, geometry |
| Review | [prototype-review-checklist.md](prototype-review-checklist.md) | Visual, behavioral and coverage gate |

Mandatory references: [literal source register](../ui-ux-audit/screens-and-actions.md), [preservation matrix](../ui-ux-blueprint/feature-preservation-matrix.md), [page specifications](../ui-ux-blueprint/page-by-page-ux.md), [IA](../ui-ux-blueprint/information-architecture.md), [decisions](../ui-ux-blueprint/ux-issues-and-decisions.md). Source rechecked for these seven Razor screens, shared report table, report controller and reversal model. When source behavior conflicts with a proposed design, annotate the difference; do not implement an invented rule.

## Product character
Design a working factory ledger, not a website selling software. The distinctive motif is the ruled register: fine structural dividers, numbered batch/document references, consistent quantity/money columns and restrained olive edges marking the current task. Use Arabic titles that describe work, not marketing slogans. Generous clear labels alongside compact evidence; panels only where they separate an actual task or data basis. Flat warm paper, ink, squared corners, honest amounts, no excessive rounded cards.

Prototype with a believable small plastics factory: mixed material, sorted raw material, crusher/granulator batches, suppliers, direct costs, attendance and signed corrections. Realistic fixture names/amounts are illustrative and must be labelled in handoff; they are not facts from a running database.

## Candidate direction
| Role | Initial token | Alternative exploration |
|---|---|---|
| Canvas / surface | #F4F2E9 / #FFFEF8 | Slightly cooler neutral paper |
| Body / secondary text | #263128 / #5C6658 | Neutral graphite, still readable |
| Olive action / pressed | #4D5B32 / #3B4825 | Desaturated darker olive |
| Essential control border | #7A826A | Revalidate any alternative |
| Decorative rule | #D8D9CC | Never sole input boundary |
| Focus | #775C16 |2 px ring with 2 px paper gap |
| Error / warning / success / information | #9B3431 / #785312 / #286044 / #3C5F68 | State text/icons; restrained use |
| On olive | #FFFFFF | Contrast checked locally in blueprint |

Render two small palette swatches on the same S47 layout before choosing; do not redesign the layout to flatter one palette. Require actual rendered contrast and visual review. Starting token ratios are in the blueprint; they do not certify every composite state.

## Hierarchy corrections overriding earlier proposals
1. A corrective action never becomes olive primary merely because it is the only mutation. On S26 the page emphasizes original evidence and safe return. “عكس الأثر المالي بالكامل” is a restrained outlined danger button inside a separated correction area, not in the global title/header. Completed/blocked variants have no mutation button. No automatic confirmation dialog or new checkbox is added.
2. Ordinary unposted invoice/editor row removal is “إزالة السطر”, a small contextual button in the relevant row, not a red page action. Removal means deleting an unsaved row only. Preserve its existing event/type.
3. Mobile layouts differ: dashboard uses compact action ledger and split task sections; workbench selects a lot then stage-grouped batch rows; purchase uses an item editor; transformation uses two related quantity ledgers; attendance uses per-worker status fieldsets; expense report uses event bands and evidence; reversal uses original/correction evidence sequence.
4. Numeric presentation is not numerical truth. Formatted display baseline remains two decimals; underlying KG3, unit price 4 and cost 6 retain precision. Show an annotated exact-input-focused state and explain tiny discrepancy without pretending the calculation changed.
5. General report inactive filters remain enabled and named in an explained secondary group. They are not silently removed, disabled, cleared or enforced by the prototype.

## Global shell and frame geometry
Arabic RTL throughout. Right rail: اليوم، الوارد، التشغيل، المخزون، الصادر، الحسابات، العمال والأجور، التقارير; الإعدادات footer plus existing account/logout utilities. Active child context apparent. All seven screens are Finance (Admin/Owner); Employee receives existing inventory-only route/redirect restrictions, not access to these finance prototypes. No global search/new notification engine/user management.

| Frame | Layout to design, not scale |
|---|---|
|1440 |240 px rail;24 px outer margins;1152 px usable content;24 px main gaps |
|1366 |216 px rail;24 px margins;1102 px content;16–24 px gaps; reflow actual columns |
|1024 |216 px rail;16 px margins;776 px content; single main editing column; no narrow side review |
|768 |Rail replaced by right drawer;16 px margins;736 px content; header wraps; local links remain labelled |
|360 |Right nav drawer;12 px margins;336 px content;44 px targets and intentional screen-specific composition |

Create each width independently with Auto Layout constraints. Natural page scrolling; long-screen artboards show all below-fold content or have linked continuation frames. No sticky footer obscures keyboard/error/content. Optional sticky summaries need a focus clearance annotation and static fallback. Do not crop content to make a screenshot tidy.

## Figma / Stitch output agreement
Each screen file contains a complete standalone Stitch prompt. Paste one prompt per screen; preserve component styles across generations. Stitch output is an exploration: manually check Arabic copy, all features, conditional states, precision and accessibility against its checklist.

In Figma create pages 00-Direction,01-Components,02-S27,03-S36,04-S47,05-S42,06-S14,07-S50,08-S26,09-Review. Frame names: B00/S47/1440/Default, B00/S47/360/Validation, etc. Create the five widths per screen plus named state frames. Attach route/binding/eligibility notes as annotations, not implementation jargon inside product labels. Reuse component variants; all constraints/token/type choices documented.

## Recommended first screen
Design S47 Purchase Entry first, at 1440 and 360, then 1366/1024/768. It exposes the visual language through a real daily task: Arabic supplier selection, precise numeric rows, totals/payment hierarchy, advanced disclosure and inline dialog. A dashboard-first exploration can conceal form/control weaknesses. Once S47 language passes review, continue S42 → S14 → S36 → S50 → S26 → S27. This is a recommendation, not visual approval.

## Approval boundary
Only these documents/prompts are delivered. Review rendered designs and their coverage before calling B00 visually approved. Production integration and any C functional correction require explicit authorization; no source cleanup, bug fix or backend behavior is implied.
