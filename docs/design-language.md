# Design language

Campus Insights looks and behaves like its sibling app `princess`: the same sign-in page structure, app frame, area colours, tokens and themes, with its own content and denser data screens. Everything here is a standalone design over fictional data. This file is the reference for `src/styles/` and the shell; `docs/implementation-plan.md` section 3.1 gives the reasons.

## Palette

Colours come only from custom properties in `src/styles/themes.css`; nothing else sets a colour. The values are the `princess` palette (decided with the product owner on 2026-12-06). Moving toward the logo's navy, blue and amber is an open decision; a change is one edit to `themes.css`, and `npm run contrast` re-checks every pair.

| Token | Light | Dark | Use |
| --- | --- | --- | --- |
| `--primary` | `#003595` | `#8fb0ff` | Buttons, links, Home area |
| `--teal` | `#00707c` | `#5fd0dc` | Performance area |
| `--pink` | `#b5004a` | `#ff8fbb` | Work area |
| `--gold-text` | `#7a5a24` | `#e8c98a` | Analysis area (`--gold` is decoration only) |
| `--plum` | `#5b2a86` | `#d3b4f2` | Me area |
| `--success`, `--warning`, `--danger` | `#1b6b3a`, `#8a4b00`, `#b00020` | `#6fd495`, `#f0b45c`, `#ff8a9a` | Status text and borders |
| `--text`, `--text-muted`, `--bg` | `#020215`, `#595965`, `#ffffff` | `#f2efed`, `#b5b5c0`, `#020215` | Text and page |

Each area also has a pale tint and a header gradient (`--header-*-start/end`). Two high-contrast variants (light and dark) use pure surfaces, strong borders and no tints.

**Status never relies on colour alone.** A status badge always has a text label and an icon (`.badge--good|watch|bad|info|neutral`). The Help sheet carries the legend for the data labels (Current, Illustrative demo data, Stale, Partial, Not certified, Unavailable).

## Contrast

`src/shared/design/contrast.test.ts` reads `themes.css`, resolves each of the four palettes (light and dark, standard and high contrast) and fails if any listed pair is below 4.5:1 for text, 3:1 for a control or graphic (WCAG 1.4.3 and 1.4.11), or 7:1 for text in the high-contrast themes. Add a pair to `PAIRS` whenever a new foreground and background are used together. Run it with `npm run contrast`.

## Tokens

`src/styles/tokens.css`: Figtree (400, 500, 600, 700 via `@fontsource`), a type scale in `rem`, a 4px spacing unit, 12px buttons and pills, 8px cards, a large top-left hero corner, three elevation steps, one easing curve with three durations, 44px minimum targets (48px and 52px at the larger text sizes; with a mouse, buttons are 36px and chips 32px; touch screens get the full size). Text size is a percentage of the browser's own setting (100%, 125%, 150%), so a device preference still counts.

## The app frame

```
Phone (under 1024px)                      Desktop (1024px and up)
+------------------------------+          +--------+---------------------------+
| [logo] Campus Insights  ? (o)|  top bar | logo   |  ?  (o)        top bar    |
| Scope · Term         [Change]|  context | Home   | Scope  Term  Compare  ... |
| Illustrative · as of ...     |          | Perf.  +---------------------------+
+------------------------------+          | Work   | [coloured page header]    |
| [coloured page header + Back]|          | Analys.|                           |
|                              |          | Me     | content                   |
| content                      |          |        |                           |
+------------------------------+          +--------+---------------------------+
| Home | Perf. | Work | An. | Me|  tab bar
+------------------------------+
```

- **Skip link**, sticky top bar (brand, persona switcher when the user has more than one role, Help, Me), then the **context bar**, then `main`.
- **Tabs** come from the server's `/workspace` navigation (permission-filtered), so a tab the persona does not have does not exist for them. The default set is Home, Performance, Work, Analysis, Me. Each tab owns an area colour (`data-area` on the shell): the page header and active tab take it.
- **`main` takes focus on each route change**, the page title and a screen-reader announcement are set from the page's `h1`, and Back restores the scroll position.
- **`PageHeader`:** the coloured bar with the tab icon, the page's single `h1`, a one-line subtext and a Back button on every screen that is not a tab landing page.
- **Context bar:** scope (region or property), academic year and term, comparison, and the response's own freshness. A row of values and a Change view button from 600px; one chip on a phone. Both open the same sheet.
- **Dialogs and sheets** use `useDialog`: focus moves in and stays in, Escape and the Close button close it, focus returns to what opened it. Tapping outside does not close it.

## Rules every screen follows

- One `h1` per screen, in the `PageHeader`.
- Plain-language copy. An error says what happened, what is safe, what to do next and who to ask, and shows the reference code when the server gave one.
- "Last updated" is the trust state on every figure (as-of time and data status), never colour alone.
- Reduced motion (the OS setting or the Display settings choice) stops every animation and transition.
- Targets are at least 44px; nothing is desktop-only or phone-only except heavy portfolio analysis, which is tuned for tablet and desktop.
