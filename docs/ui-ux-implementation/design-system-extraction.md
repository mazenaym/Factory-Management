# Visual design-system extraction

2026-10-10, Africa/Cairo. Extracted candidates, not approved production tokens. Source root: `docs/design-reference/stitch-export/`; contract references: `docs/ui-ux-blueprint/design-system.md`, `responsive-specification.md`, and `docs/ui-ux-prototypes/visual-direction.md`.

## Two competing token sources

All 13 HTML files repeat a Tailwind configuration with the same semantic color values (key order and quoting vary). `industrial_ledger/DESIGN.md` describes warm paper, but the actual rendered HTML uses a pale green surface family. Neither is silently selected as final.

| Role | `industrial_ledger/DESIGN.md` | Actual HTML configurations | Decision needed |
|---|---|---|---|
| Canvas/surface | `#F4F2E9` / `#FFFEF8` | background/surface `#F0FDEF`; lowest `#FFFFFF`; low `#EAF7E9` | Warm paper versus green tonal surfaces |
| Text/muted | `#263128` / `#5C6658` | on-surface `#131E16`; variant `#45483E`; secondary `#576153` | Typography contrast and intended ink |
| Primary | `#4D5B32`, hover `#3B4825`, active `#2E3A1C` | primary `#36431D`; primary-container `#4D5B32`; on-primary `#FFFFFF` | Main action shade and hover mapping |
| Control/divider | `#7A826A` / `#D8D9CC` | outline `#76786D`; outline-variant `#C6C8BA` | Essential versus decorative boundaries |
| Focus | `#775C16`, 2px/1px gap | Primary/tertiary rings; some only border change or outline-none | One visible keyboard focus rule; blueprint requests 2px gap |
| Danger | `#9B3431` | error `#BA1A1A`; error-container `#FFDAD6` | Corrective/error hierarchy and composites |
| Warning | `#785312` | tertiary `#513B00`; container `#6C520B`; fixed `#FFDF9B` | Status meaning and one warning vocabulary |

Other repeated HTML surface tokens: container `#E5F1E4`, high `#DFECDE`, highest/variant `#D9E6D8`, dim `#D1DDD0`. Primary fixed/dim `#D8E9B4`/`#BDCD9A`; secondary-container `#DBE6D4`. Semantic success/information values in the blueprint (`#286044`/`#3C5F68`) are not a consistently demonstrated exported state library. `darkMode: "class"` is configuration, not a delivered dark variant.

## Typography, geometry and density

Cairo is used throughout with exported remote Google Fonts weights 400–700 or 400–800; Material Symbols Outlined supplies icons. HTML type configuration: headline-lg 32/40px bold, headline-md and mobile headline-lg 24/32px bold, headline-sm 20/28px 600; title-md 18/24px 600; title-sm/body-lg 16/24px; body-md/label-md/tabular-md 14/20px; body-sm/tabular-sm 12/18 or 16px; label-sm 12/16px bold. Several actual classes use 10–12px evidence. Tabular figures and left-aligned numeric spans appear; form submission cannot be based on formatted display text. Some mobile production quantities are comma-containing text inputs.

Spacing tokens repeat 4/8/12/16/24px; margins 24px desktop and 12px mobile; gutters 16px and 8px mobile. HTML radii map DEFAULT/lg/xl/full to 2/4/8/12px. DESIGN.md declares 4px controls, 6px panels, 2–4px badges and forbids pills; its frontmatter also lists full=9999px, contradicting that prose. `rounded-full`, shadows and tonal cards remain in many exports. Do not interpret the class name `rounded-full` as necessarily circular: the Tailwind override makes it 12px here, still inconsistent with the specification.

DESIGN.md proposes buttons 32/38px, inputs 32/36px, table headers 32px and rows 34–40px. HTML commonly uses h-8/h-9 (32/36px), with selected mobile actions 44/48px. The blueprint requires 44px controls/desktop rows and 48px mobile rows, larger readable financial evidence and local Cairo (`wwwroot/css/cairo.css`). Approve readability/density against real long Arabic names and financial records before adopting the compact export values.

## Layout and navigation

Common direction is `<html dir="rtl" lang="ar">`, right navigation, grouped ledger sections, flat review summaries and restrained olive actions. Desktop `_1/_3/_5/_7` use 216px rail; `_9/_11` use `w-64` (256px). Blueprint specifies 216px laptop/240px desktop. `_2/_4/_6/_8/b00_dashboard` use a mobile shell with checkbox drawer and fixed bottom navigation; `_10/_12` use a different compact “Reports/shift” header. `_2` and dashboard PNGs are 1600px wide while retaining stacked mobile composition. There is no complete dashboard desktop rail composition or verified viewport frame set.

Bottom navigation, brand names, avatars, active sections and footer utilities differ. Blueprint promotes stock; current sidebar combines stock into the operations context and has role-gated existing destinations. An independent Stock rail entry or new bottom navigation must be an explicitly approved B-X01 presentation change with existing route/access rules. Search, bell, sync, shift and uptime strips do not establish corresponding application capabilities.

## Components and interaction patterns

| Component | Exported pattern | Preservation/approval requirement |
|---|---|---|
| Buttons | Olive primary, bordered neutral secondary, row delete icons, danger reversal outlined on desktop but filled red on mobile | One action hierarchy; native button type and existing event ownership. Unsaved-row removal is contextual. Reversal remains a corrective action with safe return |
| Inputs | Labelled date/select/numeric groups; search-before-supplier select; advanced notes/cost disclosure | Restore every binding/constraint and error target; selectors must remain editable. Export is not a validation library |
| Validation | Desktop attendance missing-status highlight and alert demo; reversal required/date limits; mostly happy paths | Real ModelState summary/messages, field references, disclosure opening and retained values are missing. No demo alert may claim a write succeeded |
| Tables | Dense ledger rows and separate evidence bands; `_9` min-width 1000px; mobile cards and disclosures | Same supplied columns/actions, signs/date basis, complete evidence, wrapped Arabic names; totals retain page/full-result distinction |
| Cards | Batch identity/current availability, invoice item cards, roster fieldsets, stock/due/activity panels | Data-first cards with all conditional actions. Do not add warehouse, maintenance, operator or quality data from fixtures |
| Status | Olive/amber/red text and badges for current/partial/locked/reversed | Existing enum/eligibility labels authoritative; no invented “synced”, “approved credit” or finality status |
| Dialogs | Purchase supplier overlays with hidden toggles/backdrop dismissal; desktop reversal adds final confirmation | Keep Bootstrap modal ownership for existing supplier dialog, keyboard trap/Escape/return focus. New reversal dialog is an approval conflict with prototype direction; mobile has no equivalent confirmation |
| Notifications | Mobile reversal timer and success toast; desktop save alert/redirect | Replace only during separately approved implementation with actual existing responses. Never simulate persistence |
| Print | `_9/_10` call `window.print()` | No export `@media print` design found; require current DOM scope, full evidence, repeated headers and restored screen state |

## Responsive evidence and unresolved thresholds

Only `_1/_3/_5/_7/_9/_11` contain responsive Tailwind utility prefixes. The remaining seven use dedicated mobile compositions without responsive prefixes. No custom `theme.screens` was found. `sm/md/lg/xl` names occur; nominal Tailwind conventions are 640/768/1024/1280px, but the unversioned CDN runtime is not bundled evidence of generated media queries. These conventions must not replace the blueprint's measured-width acceptance rules.

Current shell transition appears at 760px in `wwwroot/css/figma.css`; blueprint responsive spec proposes 1024px, while prototype frame guidance leaves a rail at 1024 and drawer at 768. Resolve this existing specification conflict before B-X01. Test 320/360/600/768/1024/1366/1440/1920, 200% zoom, keyboard and on-screen keyboard. PNG dimensions are image dimensions, not certified viewport widths. Hidden scrollbars, overscroll suppression, fixed footers and fixed header offsets need real-browser verification; none is certified here.

## Approval register

Record decisions for palette, text density/minimum targets, radii/elevation, brand/header/rail width, drawer threshold, bottom navigation, icon sourcing, focus, corrective button/confirmation hierarchy, numeric display precision and print. In particular preserve the prototype rule that ignored report filters remain enabled and submitted, and do not add a reversal checkbox or confirmation dialog by default. Approval of a visual choice never permits dropping a control or changing business behavior.

Future implementation should adapt approved tokens into existing CSS and shared partials; use existing local Cairo and `_Icon`, preserve Bootstrap behavior, and avoid importing standalone Tailwind CDN pages as Razor replacements. Framework migration, external asset adoption and CSS consolidation are separate scope decisions.
