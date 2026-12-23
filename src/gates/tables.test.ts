import { readFileSync, readdirSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'

/** A plain table must sit in `TableWrap`, which stacks it on a phone. The ones that draw their own cards on a narrow screen are the exception. */
// TableWrap only names the table in its comment.
const OWN_CARDS = new Set(['src/shared/widgets/ui/ManagedTable.tsx', 'src/shared/ui/TableWrap.tsx'])

/**
 * Tables still drawn by hand: file, how many, and why (the batch that moves them to `ManagedTable`, or why they stay). The count may only go down.
 * A new table is a `ManagedTable` (`docs/table-experience-plan.md`, tiers); a bare one needs an entry here with a reason, which is a decision to make in review.
 */
const HAND_BUILT: readonly (readonly [string, number, string])[] = [
  ["src/features/constituent/ui/LeasingMarketing.tsx", 1, "tier 0: the marketing manager's short read-only tables of server figures; Campus Leasing has no saved views or export"],
  ["src/features/constituent/ui/LeasingManager.tsx", 1, "tier 0: the leasing manager's short read-only tables, worked out and worded by the server; Campus Leasing has no saved views or export"],
  ["src/features/forecast/ui/BaselineSection.tsx", 1, "tier 0: a short month-by-month forecast grid (under 13 rows)"],
  ["src/features/forecast/ui/ScenarioSection.tsx", 1, "tier 0: the four-line scenario result"],
  ["src/features/finance/ui/CollectionsForecastCard.tsx", 1, "tier 0: a short month-by-month forecast grid (under 13 rows)"],
  ["src/features/collections/ui/CollectionsScreen.tsx", 1, "tier 0: the roll-rate heat grid, a fixed five-by-five matrix"],
  ["src/features/season/ui/SeasonScreen.tsx", 2, "tier 0: the debrief, for signings or for work, one row per property in the season (16 at most), all server figures"],
  ["src/features/datascope/ui/Pivot.tsx", 1, "a pivot: a row tree with subtotals and columns that come from the data, sorted by the server, which ManagedTable cannot draw; it sits in TableWrap"],
  ["src/features/access/ui/AccessScreen.tsx", 1, "tier 0: the four access domains, a fixed reference"],
  ["src/features/governance/ui/GovernanceScreen.tsx", 1, "tier 0: the few freshness classes, each with its own hours field"],
  ["src/features/assistant/ui/EvidenceTables.tsx", 1, "tier 0: the labelled evidence rows beside one Winston answer (four fixed columns, a handful of rows)"],
  ["src/shared/widgets/ui/InsightDetail.tsx", 1, "tier 0: the rows behind one chart observation"],
  ["src/shared/widgets/ui/ChartWidget.tsx", 2, "tier 0: the \"view as table\" of a chart, same data as the chart"],
]
const allowed = new Map(HAND_BUILT.map(([f, n]) => [f, n]))
const files = (dir: string): string[] => readdirSync(dir, { withFileTypes: true }).flatMap((e) => (e.isDirectory() ? files(join(dir, e.name)) : e.name.endsWith('.tsx') ? [join(dir, e.name)] : []))
const bareCount = (text: string) => text.match(/<table className="table[ "]/g)?.length ?? 0

describe('tables on a phone', () => {
  it('wraps every plain table', () => {
    const bare = files('src').filter((f) => !OWN_CARDS.has(f)).filter((f) => {
      const text = readFileSync(f, 'utf8')
      return bareCount(text) > (text.match(/<TableWrap[ >]/g)?.length ?? 0)
    })
    expect(bare).toEqual([])
  })
})

describe('one table engine', () => {
  it('lets no new hand-built table appear', () => {
    const over = files('src').filter((f) => !OWN_CARDS.has(f)).flatMap((f) => {
      const n = bareCount(readFileSync(f, 'utf8'))
      return n > (allowed.get(f) ?? 0) ? [`${f}: ${n} hand-built, ${allowed.get(f) ?? 0} allowed`] : []
    })
    expect(over).toEqual([])
  })
  it('keeps the list honest: every entry has its tables and a reason', () => {
    const stale = HAND_BUILT.filter(([f, n, why]) => !why || bareCount(readFileSync(f, 'utf8')) !== n).map(([f]) => f)
    expect(stale).toEqual([])
  })
})
