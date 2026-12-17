# Design system

The Jaadi Pickles interface should feel like a premium Indian D2C food brand: warm, editorial,
calm and confident. It should not look like a generic template or a dashboard.

- **Source**:
  - `frontend/food-commerce-web/src/styles/` for tokens, breakpoints and global styles.
  - `src/app/shared/ui/` for components.
- **Living reference**: `/design-system` in the running app (`noindex`), which shows every token and
  component state. Use it for visual reviews.

## Principles

1. **Warm and quiet.** The page is cream, not white. Brand green is used for primary actions and
   type. Turmeric is an accent, used sparingly.
2. **Editorial type.** The headline serif (Fraunces) carries the brand. The sans (Manrope) is for
   everything functional. Type stays restrained, without oversized hero text.
3. **Elevation through lines, not shadows.** Hierarchy comes from 1 px warm borders and generous
   space. Shadows are shallow and warm-tinted, and only used for floating layers.
4. **Motion confirms, never decorates.** Transitions run 120–320 ms on colour, opacity and small
   translations only. All motion is disabled when `prefers-reduced-motion` is set.
5. **Accessible by default.**
   - Every text colour and UI boundary meets WCAG 2.2 AA.
   - Every control has a visible focus state.
   - Errors are announced and linked to their fields.

## Tokens

All tokens are CSS custom properties prefixed `--jp-`. Contrast ratios are measured against the
page background `#FDFAF4`.

### Colour

| Role | Token | Value | Contrast | Use |
|---|---|---|---|---|
| Page | `--jp-color-bg` | cream 50 `#FDFAF4` | | Page background |
| Subtle | `--jp-color-bg-subtle` | cream 100 `#F8F1E4` | | Bands, mobile brand bar, prefixes |
| Surface | `--jp-color-surface` | white | | Inputs, cards |
| Text | `--jp-color-text` | ink 900 `#1D1A16` | 16.6:1 | Body and headings |
| Secondary text | `--jp-color-text-secondary` | ink 700 `#3E3830` | 11.1:1 | Lead paragraphs |
| Muted text | `--jp-color-text-muted` | ink 500 `#625A4F` | 6.5:1 | Hints, captions |
| Border | `--jp-color-border` | ink 200 `#D9D0C1` | decorative | Dividers, card outlines |
| Control border | `--jp-color-border-strong` | ink 400 `#8A8072` | 3.7:1 | Input boundaries |
| Primary | `--jp-color-primary` | green 800 `#1B3A2A` | 12.0:1 | Primary buttons, links, focus |
| Accent | `--jp-color-accent` | turmeric 500 `#C9912B` | 2.7:1 | Decoration only (meters, art, eyebrow on dark) |
| Danger | `--jp-color-danger` | chilli 600 `#A3362A` | 6.5:1 | Errors |
| Success | `--jp-color-success` | green 600 `#2F6B4B` | 6.1:1 | Confirmations |

Turmeric must never carry text or be the only indicator of state on a light background.

### Typography

| Token | Size (360 px → 1440 px) | Font | Use |
|---|---|---|---|
| `--jp-text-display` | 36 → 52 px | Fraunces | Hero headline (one per page at most) |
| `--jp-text-h1` | 30 → 40 px | Fraunces | Page titles |
| `--jp-text-h2` | 24 → 30 px | Fraunces | Section titles |
| `--jp-text-h3` | 20 → 22 px | Fraunces | Card titles |
| `--jp-text-body` | 16 px | Manrope | Body text and all inputs (prevents iOS zoom) |
| `--jp-text-sm` | 14 px | Manrope | Labels, secondary text |
| `--jp-text-xs` | 12 px | Manrope | Eyebrows, meta, validation hints |

- Body line height is 1.6, headings 1.15–1.3.
- Eyebrows are uppercase with 0.14 em tracking.
- Fonts are self-hosted variable fonts (`@fontsource-variable`), so there are no third-party font
  requests.

### Spacing, shape, layout

- **Spacing**: 4 px base scale (`--jp-space-1` 4 px through `--jp-space-24` 96 px).
- **Radii**:
  - `xs` 4 px, `sm` 8 px for inputs.
  - `md` 12 px for cards.
  - `lg` 20 px for large panels.
  - `pill` for buttons and badges.
- **Controls**: 48 px tall (40 px small). Touch targets are at least 44 × 44 px.
- **Container**: max 1280 px, with fluid gutters of 16–40 px.

### Breakpoints (mobile-first)

| Name | Min width | Typical change |
|---|---|---|
| `sm` | 480 px | Larger phones |
| `md` | 768 px | Tablets: two-column forms and grids |
| `lg` | 1024 px | Split-screen auth layout, desktop navigation |
| `xl` | 1280 px | Container reaches max width |
| `xxl` | 1536 px | Wide screens: more whitespace, not more density |

Use `@include bp.up(md)` / `bp.down(md)` from `styles/_breakpoints.scss`.

## Components

| Component | Selector | Variants and states |
|---|---|---|
| Button | `button[jpButton]`, `a[jpButton]` | `primary`, `secondary`, `accent`, `ghost`, `danger`; sizes `sm`/`md`/`lg`; `block`; `loading` (spinner, `aria-busy`, label kept for width); disabled |
| Field | `<jp-field>` | label, hint, error (icon + text, `role="alert"`), optional marker, prefix (`+91`), suffix (password toggle), footer slot, label-row action (e.g. "Forgot password?") |
| Input | `input[jpInput]` | Auto id, `aria-describedby` → hint/error, `aria-invalid`; hover, focus, invalid, disabled |
| Password toggle | `button[jpPasswordToggle]` | Show/hide with `aria-pressed` and accessible label |
| Password strength | `<jp-password-strength>` | 4-step meter plus live checklist of the server policy (`aria-live="polite"`) |
| Alert | `<jp-alert>` | `info`, `success`, `warning`, `danger`; optional heading; danger uses `role="alert"`, others `role="status"` |
| Toast | `ToastService` + `<jp-toast-host>` | info/success/danger, auto-dismiss (5 s, errors 7 s), dismiss button, polite live region |
| Dialog | `<jp-dialog>` | Native `<dialog>` modal: focus trap, Escape, backdrop click, restores focus |
| Card | `<jp-card>` | Bordered surface, optional padding |
| Skeleton | `<jp-skeleton>` | Width/height/radius; shimmer disabled under reduced motion |
| Empty state | `<jp-empty-state>` | Icon, heading, description, action slot |
| Error state | `<jp-error-state>` | Heading, description, retry output |
| Spinner | `<jp-spinner>` | Size, accessible label or decorative |
| Logo | `<jp-logo>` | Default and `inverse` (on dark) |
| Icon | `<jp-icon>` | Inline SVG set, size and stroke width, always `aria-hidden` |

## Visual acceptance criteria

A screen is accepted only when **all** of these hold at 390 × 844 (mobile), 768 × 1024 (tablet)
and 1440 × 900 (desktop). Reviews use the Playwright captures in `tests/FoodCommerce.E2ETests`
plus a manual pass.

### Brand and composition

1. The page background is cream (`--jp-color-bg`), never pure white. White is reserved for
   input and card surfaces.
2. Each screen has exactly one primary (green) call to action. Secondary actions use the
   secondary or ghost variants.
3. Headings use Fraunces and body text uses Manrope. Nothing else is introduced.
4. There are no gradients other than the subtle dot textures. There are no drop shadows on
   static content, and borders are 1 px warm grey.
5. Spacing comes only from the token scale. Related items sit 8–16 px apart, sections 32–96 px.
6. On desktop the auth screens show the brand panel at full page height beside a form column at
   most 440 px wide. On mobile a compact brand bar sits above the form, and the first field is
   visible without scrolling.

### Typography

7. Body text is at least 16 px with line height of at least 1.5. No text is smaller than 12 px.
8. Line length stays at or under 75 characters for paragraphs.
9. Text never overflows or overlaps at any listed width, including long emails and names.

### Colour and contrast

10. Text contrast is at least 4.5:1, and at least 3:1 for text 24 px and larger.
11. Input boundaries, focus indicators and meter states are at least 3:1 against their
    background.
12. State is never conveyed by colour alone. Errors have an icon and text, and requirements show
    a ✓ or ✗ plus visually hidden text.

### Interaction

13. Every interactive element has a visible focus ring:
    - Standard ring: a 2 px background-coloured gap plus a 2 px green ring.
    - Invalid fields: a red ring.
    - Dark panel: a light ring.
14. Hover, active, disabled and loading states are visibly distinct. Loading buttons keep their
    width and announce `aria-busy`.
15. Touch targets are at least 44 × 44 px. Inputs are 48 px tall.
16. Transitions last at most 320 ms, and there is no motion when reduced motion is requested.

### Forms

17. Every input has a visible label. Placeholders are never used as labels.
18. Errors appear after the user leaves a field or submits, never while they are typing in an
    untouched field. Each error sits directly under its field, is linked with
    `aria-describedby`, and focus moves to the first invalid field when the form is submitted.
19. Server field errors (for example "email already exists") appear on the matching field.
    General failures appear in an alert at the top of the form.
20. Success is confirmed with a dedicated state that has a clear heading and a next action. A
    toast alone is not enough.

### Loading, empty and error states

21. Every asynchronous view has a loading state: a skeleton shaped like the content, or a
    spinner for actions.
22. Every list has an empty state with an explanation and an action.
23. Every failed load shows an error state with a retry, and never shows a blank screen or raw
    error text.

### Phase 1 review result

The sign-in and sign-up screens, including the validation, in-progress and success states, were
reviewed against criteria 1–23 at mobile (Pixel 7, 412 px) and desktop (1440 px). Screenshots are in
the PR. Tablet captures are not yet part of the automated set (planned for Phase 2, with the
storefront navigation).

Issues found and fixed during the review:

- The desktop brand panel stopped at the viewport height on long forms.
- The input border contrast was 2.6:1, below 3:1.
- The turmeric focus ring was below 3:1.
- Icons were missing in server-rendered HTML.
