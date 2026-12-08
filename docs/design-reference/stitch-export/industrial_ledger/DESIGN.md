---
name: Industrial Ledger
colors:
  surface: '#f0fdef'
  surface-dim: '#d1ddd0'
  surface-bright: '#f0fdef'
  surface-container-lowest: '#ffffff'
  surface-container-low: '#eaf7e9'
  surface-container: '#e5f1e4'
  surface-container-high: '#dfecde'
  surface-container-highest: '#d9e6d8'
  on-surface: '#131e16'
  on-surface-variant: '#45483e'
  inverse-surface: '#28332a'
  inverse-on-surface: '#e7f4e6'
  outline: '#76786d'
  outline-variant: '#c6c8ba'
  surface-tint: '#55633a'
  primary: '#36431d'
  on-primary: '#ffffff'
  primary-container: '#4d5b32'
  on-primary-container: '#c2d29f'
  inverse-primary: '#bdcd9a'
  secondary: '#576153'
  on-secondary: '#ffffff'
  secondary-container: '#dbe6d4'
  on-secondary-container: '#5d6759'
  tertiary: '#513b00'
  on-tertiary: '#ffffff'
  tertiary-container: '#6c520b'
  on-tertiary-container: '#ebc777'
  error: '#ba1a1a'
  on-error: '#ffffff'
  error-container: '#ffdad6'
  on-error-container: '#93000a'
  primary-fixed: '#d8e9b4'
  primary-fixed-dim: '#bdcd9a'
  on-primary-fixed: '#141f00'
  on-primary-fixed-variant: '#3e4b24'
  secondary-fixed: '#dbe6d4'
  secondary-fixed-dim: '#bfcab9'
  on-secondary-fixed: '#151e13'
  on-secondary-fixed-variant: '#40493d'
  tertiary-fixed: '#ffdf9b'
  tertiary-fixed-dim: '#e6c272'
  on-tertiary-fixed: '#251a00'
  on-tertiary-fixed-variant: '#5b4300'
  background: '#f0fdef'
  on-background: '#131e16'
  surface-variant: '#d9e6d8'
typography:
  headline-lg:
    fontFamily: Cairo
    fontSize: 2rem
    fontWeight: '700'
    lineHeight: 2.5rem
  headline-lg-mobile:
    fontFamily: Cairo
    fontSize: 1.5rem
    fontWeight: '700'
    lineHeight: 2rem
  headline-md:
    fontFamily: Cairo
    fontSize: 1.5rem
    fontWeight: '700'
    lineHeight: 2rem
  headline-sm:
    fontFamily: Cairo
    fontSize: 1.25rem
    fontWeight: '600'
    lineHeight: 1.75rem
  title-md:
    fontFamily: Cairo
    fontSize: 1.125rem
    fontWeight: '600'
    lineHeight: 1.5rem
  title-sm:
    fontFamily: Cairo
    fontSize: 1rem
    fontWeight: '600'
    lineHeight: 1.5rem
  body-lg:
    fontFamily: Cairo
    fontSize: 1rem
    fontWeight: '400'
    lineHeight: 1.5rem
  body-md:
    fontFamily: Cairo
    fontSize: 0.875rem
    fontWeight: '400'
    lineHeight: 1.25rem
  body-sm:
    fontFamily: Cairo
    fontSize: 0.75rem
    fontWeight: '400'
    lineHeight: 1.125rem
  label-md:
    fontFamily: Cairo
    fontSize: 0.875rem
    fontWeight: '600'
    lineHeight: 1.25rem
  label-sm:
    fontFamily: Cairo
    fontSize: 0.75rem
    fontWeight: '700'
    lineHeight: 1rem
    letterSpacing: 0.02em
  tabular-md:
    fontFamily: Cairo
    fontSize: 0.875rem
    fontWeight: '600'
    lineHeight: 1.25rem
  tabular-sm:
    fontFamily: Cairo
    fontSize: 0.75rem
    fontWeight: '500'
    lineHeight: 1rem
rounded:
  sm: 0.125rem
  DEFAULT: 0.25rem
  md: 0.375rem
  lg: 0.5rem
  xl: 0.75rem
  full: 9999px
spacing:
  gutter: 1rem
  gutter-mobile: 0.5rem
  margin: 1.5rem
  margin-mobile: 0.75rem
  space-xs: 0.25rem
  space-sm: 0.5rem
  space-md: 0.75rem
  space-lg: 1rem
  space-xl: 1.5rem
---

## Brand & Style
The design system establishes an Arabic-first (Right-to-Left), heavy-duty operational ledger interface engineered for factory operations, manufacturing yield tracking, and high-density industrial financial control. 

The aesthetic reflects modern physical stationery and industrial bookkeeping registers: archival warm paper surfaces, stark carbon-ink typography, and structural olive hardware accents. The interface avoids ephemeral decorative fluff, gradients, or soft translucent blurs, relying instead on flat compact panels, crisp hairline borders, explicit division rules, and dense information architecture. The emotional signature is disciplined, authoritative, archival, and utilitarian—built for plant managers, shift supervisors, and financial controllers operating under demanding floor and back-office conditions.

## Colors
The color palette draws directly from tangible administrative ledgers and industrial machinery:

- **Canvas & Surfaces:**
  - Base Background: Warm Paper (`#F4F2E9`) establishes a non-fatiguing matte canvas.
  - Surface Panels: Clean Register Sheet (`#FFFEF8`) provides crisp local contrast for data grids, summaries, and inputs.
- **Ink & Typography:**
  - Primary Text / Deep Ink: (`#263128`) delivers uncompromising legibility for numerical ledgers, Arabic text runs, and table headers.
  - Secondary Text / Muted Ink: (`#5C6658`) for timestamps, units of measure, batch subheadings, and metadata.
- **Accents & States:**
  - Primary Accent (Industrial Olive): (`#4D5B32`) applied to primary action triggers, active tabs, and highlighted ledger balances.
  - Primary Hover: (`#3B4825`) deepened tone for active engagement.
  - Structural Borders: (`#7A826A`) defined 1px framing for compact panels, active cell dividers, and inputs.
  - Decorative Rules & Dividers: (`#D8D9CC`) subtle hairlines separating tabular rows and ledger lines.
  - Focus Ring: Raw Brass (`#775C16`), providing a strict 2px offset border without blur.
  - Critical / Danger: Oxide Red (`#9B3431`) for downtime flags, scrap threshold breaches, and debit discrepancies.
  - Warning: Industrial Amber (`#785312`) for maintenance due, shift changeover alerts, and low stock warnings.

## Typography
Cairo serves as the unified typographic engine across all hierarchy levels. Its architectural geometric counters, open apertures, and deliberate baseline alignment ensure maximum legibility for intricate Arabic script alongside dense numerical records.

- **Numerical & Tabular Formatting:** All numerical display columns, serial codes, batch weights, and currency representations enforce OpenType tabular figures (`font-variant-numeric: tabular-nums`). Decimal markers and currency codes (e.g., ر.س or ج.م) must sit strictly aligned to maintain vertical column scannability.
- **RTL Baseline Discipline:** Arabic typography naturally exhibits tall ascenders and deep descenders; line heights are tightened purposefully for compact ledger density while maintaining generous horizontal stroke clearance.
- **Hierarchy Tiers:** Titles and section markers rely on Cairo 600–700 weights. Data cells utilize Cairo 400 and 500. Field descriptors and status pills leverage Cairo 700 at micro scales (11px–12px).

## Layout & Spacing
The layout model is governed by a high-density, right-to-left 12-column grid system tuned for dense manufacturing workstations, multi-panel line monitoring, and handheld inventory terminals.

- **Grid & Gutters:** Desktop displays utilize a 12-column fluid grid framed with `1.5rem` outer canvas padding and `1rem` column gutters. Mobile views condense into a single fluid or 4-column layout with `0.75rem` margins and `0.5rem` gutters.
- **RTL Directionality:** All structural axes flow strictly from right to left (`dir="rtl"`). Navigation trees anchor right, primary summaries align right, status tags collapse to the left edge of panels, and numeric totals in tables anchor to the far left to preserve universal ledger scanning conventions.
- **Vertical Ledger Rhythm:** Spacing is disciplined around multiples of 4px. Component internal clearances prioritize vertical compactness (`space-xs` = 4px, `space-sm` = 8px) to maximize the visible row count without causing vertical scrolling fatigue on 1080p shop-floor monitors.

## Elevation & Depth
This design system rejects dropshadows, blurs, and pseudo-3D skeuomorphism in favor of **structural line elevation and archival tonal stacking**:

- **No Box Shadows:** Elevation is strictly flat (`box-shadow: none`). Spatial depth is expressed through solid hairline borders (`#7A826A`) and tone-on-tone surface transitions (warm paper `#F4F2E9` backdrop overlaid with ledger sheets `#FFFEF8`).
- **Dividers & Structural Rules:** Internal panel compartments, table lines, and sub-summaries use crisp 1px borders in `#D8D9CC`. Outer panel frames and interactive form fields upgrade to 1px `#7A826A`.
- **Focus & Selection Precision:** Active elements, selected table rows, and keyboard-focused fields display an unblurred 2px solid ring in `#775C16` with a 1px solid `#FFFEF8` offset gap.
- **Modal Overlays:** Modal overlays and confirmation sheets render with a flat 40% `#263128` opacity wash without backdrop blur.

## Shapes
The shape language is strictly clipped, sharp, and geometric, referencing physical punched cards, ledger stubs, and machine casing plates:

- **Inputs & Micro-Components:** Input fields, dropdown triggers, step steppers, and interactive buttons feature an exact `4px` corner radius.
- **Structural Panels & Enclosures:** Data tables, dashboard cards, modal boxes, and summary register frames utilize a `6px` corner radius.
- **Badges & Segment Switches:** Badges and metric status indicators use a micro `2px` or `4px` corner radius; pill shapes (`rounded-full`) are strictly forbidden to maintain a disciplined industrial appearance.

## Components

### Buttons
- **Primary:** Solid `#4D5B32` fill, text `#FFFEF8`, 4px radius, 1px border `#4D5B32`. Hover: `#3B4825`. Active: `#2E3A1C`. Height: 32px (compact) or 38px (regular).
- **Secondary / Outlined:** Surface `#FFFEF8`, text `#263128`, 1px border `#7A826A`. Hover: `#F4F2E9`.
- **Destructive:** Solid `#9B3431`, text `#FFFEF8`, 4px radius. Hover: `#7F2725`.

### Form Inputs & Selects
- Height: 32px (compact data entry) or 36px.
- Background `#FFFEF8`, border 1px `#7A826A`, border-radius 4px, text `#263128`. Placeholder text `#5C6658`.
- Focus state: Outline 2px solid `#775C16`, outline-offset 1px.
- Labeling: Arabic labels position above inputs or inline right-aligned in compact tabular forms. Monospaced tabular digits for numeric and date inputs.

### Tables & Ledgers (Core Component)
- **Container:** Border 1px `#7A826A`, border-radius 6px, background `#FFFEF8`, overflow hidden.
- **Header:** Background `#F4F2E9`, border-bottom 1px `#7A826A`, height 32px, text Cairo 700 12px `#5C6658`, uppercase/dense RTL alignment.
- **Rows:** Alternating zebra striping optional (pure `#FFFEF8` on `#F4F2E9` at 40%), row height 34px (ultra-compact) to 40px (standard), bottom border 1px `#D8D9CC`.
- **Cell Alignment:** Arabic text aligns right; currency, quantities, serials, and dates align left with tabular numbers (`tabular-nums`). Hover row background `#F4F2E9`.

### Chips & Status Tags
- Height: 20px–22px, border-radius 2px, padding 0 6px, font Cairo 700 11px.
- **Operational / Normal:** Border 1px `#4D5B32`, background transparent, text `#4D5B32`.
- **Warning / Inspection:** Border 1px `#785312`, background transparent, text `#785312`.
- **Critical / Stoppage:** Border 1px `#9B3431`, background transparent, text `#9B3431`.

### Checkboxes & Radios
- Checkbox: 16x16px square, 2px radius, border 1.5px `#7A826A`, background `#FFFEF8`. Checked: solid `#4D5B32` fill with white check tick.
- Radio: 16x16px circle, border 1.5px `#7A826A`. Checked: 6px inner dot `#4D5B32`.

### Cards & Industrial Panels
- Background `#FFFEF8`, border 1px `#7A826A`, border-radius 6px, no shadow.
- Header section separated by 1px horizontal rule `#D8D9CC`. Padding: `space-md` (12px) for high density.

### Additional Industrial Components
- **Shift & Run Status Strip:** Top-pinned industrial status ribbon with active shift ID, machine uptime percentage, and operator sign-in.
- **Balance Ledger Footer:** Fixed bottom summary strip across table views with bold total calculations aligned precisely to data columns.