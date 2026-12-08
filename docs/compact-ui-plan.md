# Compact UI (vertical space)

| Part | Status |
| --- | --- |
| C1 spacing tokens and shared rules | done (not seen in a browser) |
| C2 page forms in wrapping rows | done (not seen in a browser) |
| C3 Reports screen, tip, KPI cards on phones | done (not seen in a browser) |

Asked for by the user: cards and forms waste vertical space, which will hurt on a phone. 

## What shipped

- Tokens: line height 1.45; the three large spacing steps are smaller, and smaller again below 600px, with a 0.75rem gutter.
- Shared rules: cards, fields, labels, headings, page header, tip, tab bar, link lists. Touch targets keep their size; a mouse gets shorter inputs.
- `.form-flow` for page forms (fields and button wrap in rows) and `.item-row` (name and actions on one line). Use these for new screens; do not add margins to children of a gap container.
- KPI cards sit two to a row on a phone.
- Reports screen: one line per saved view, one control row per report, shorter row buttons (full names kept as accessible labels), also on the Access table.

The page header was compacted and then put back at the user's request: it keeps its generous size (1.75rem padding, 1.25rem on a phone). Do not shrink it again.

## Not done

Charts, data tables, the marketing site, the sign-in page and dialogs were not restructured; they only pick up the smaller tokens. A look on a real phone will show what is left.
