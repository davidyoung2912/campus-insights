import { OVERVIEW_FIGURES } from '../features/about/domain/architecture'
import { readdirSync, readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { OCCUPANCY_RULE, RULE_GROUPS, SCORECARD_SAMPLE } from '../features/about/domain/preview'
import { PROOF, REVIEW_CARDS } from '../features/about/domain/latest'
import { TOOL_CATALOGUES } from '../features/about/domain/tools/catalogue.gen'
import { TOOL_COUNTS } from '../features/about/domain/tools/counts.gen'
import { DAYS_PER_STAGE, INTERESTS, STAGES } from '../features/about/domain/interactive'
import { KIND_LABEL } from '../shared/widgets/logic/chartViews'

/**
 * The About site quotes counts and names parts of the product. This reads the code they describe, so adding a tool, review, rule or chart view fails here until the
 * words catch up.
 */
const read = (path: string) => readFileSync(path, 'utf8')
const reviews = [...read('server/CampusInsights.Api/Domain/ReviewCatalog.cs').matchAll(/new\("([a-z]+)", "[^"]+", "[^"]+", PermissionCodes\./g)].map((m) => m[1]!)
const rules = [...read('server/CampusInsights.Api/Domain/ExceptionRules.cs').matchAll(/public const string \w+ = "[A-Z0-9_]+_(?:BELOW|ABOVE|AT_LEAST|ABOVE_\d+)";/g)]
const proposals = read('server/CampusInsights.Api/Domain/WinstonProposals.cs')
// The prepared steps are the kinds from ANNOTATE to RECORD_MEETING; the ones before them only open a page.
const steps = [...proposals.slice(proposals.indexOf('"ANNOTATE"') - 60, proposals.indexOf('"RECORD_MEETING"') + 20).matchAll(/public const string \w+ = "[A-Z_]+";/g)]
const proof = (label: string) => Number(PROOF.find((p) => p.label === label)?.value)

describe('About site claims match the code', () => {
  it('describes every review', () => {
    expect(REVIEW_CARDS.map((r) => r.code).sort()).toEqual([...reviews].sort())
    expect(proof('working reviews')).toBe(reviews.length)
  })

  it('counts every tool', () => {
    expect(proof('tools beside the page')).toBe(TOOL_COUNTS.insights)
  })

  it('lists every warning rule the code can run', () => {
    const kinds = [...read('server/CampusInsights.Api/Domain/ExceptionRules.cs').matchAll(/public const string \w+ = "([A-Z0-9_]+_(?:BELOW|ABOVE|AT_LEAST|ABOVE_\d+))";/g)].map((m) => m[1]!)
    expect(RULE_GROUPS.flatMap((g) => g.rules.map((r) => r.kind)).sort()).toEqual(kinds.sort())
  })

  it('links each sample measure to the measure it names', () => {
    const metrics = readdirSync('server/CampusInsights.Api/Metrics').filter((f) => f.endsWith('.cs')).map((f) => read(`server/CampusInsights.Api/Metrics/${f}`)).join('\n')
    const named: Record<string, string> = { occ: 'PhysicalOccupancy', lease: 'LeasedOccupancy', noi: 'Noi', turn: 'TurnCycleTime', renew: 'RenewalConversionRate' }
    for (const c of SCORECARD_SAMPLE) expect(metrics, c.title).toContain(`const string ${named[c.key]} = "${c.metric.code}"`)
  })

  it('starts the draggable rule where the demonstration database does', () => {
    const seeded = /N'OCCUPANCY_BELOW'[^\n]*N'HIGH',(\d+)\)/.exec(read('db/seed/01-synthetic-seed.sql'))?.[1]
    expect(Number(seeded)).toBe(OCCUPANCY_RULE.start)
  })

  it('plays the turn board by the server’s rule', () => {
    const rule = read('server/CampusInsights.Api/Metrics/TurnRisk.cs')
    const stages = [.../Stages = \[([^\]]+)\]/.exec(rule)![1]!.matchAll(/"([A-Z_]+)"/g)].map((m) => m[1]!.replace('_', ' ').toLowerCase())
    expect(STAGES.map((s) => s.toLowerCase())).toEqual(stages)
    expect(rule).toContain(`const int DaysPerStage = ${DAYS_PER_STAGE};`)
  })

  it('offers only tools that exist to each interest', () => {
    const known = new Set(TOOL_CATALOGUES.insights.flatMap((s) => s.tools.map(([, title]) => title)))
    for (const i of INTERESTS) for (const t of i.tools) expect(known.has(t), t).toBe(true)
  })

  it('counts the rule kinds, prepared steps and chart views', () => {
    expect(proof('kinds of warning rule')).toBe(rules.length)
    expect(proof('steps Winston can prepare')).toBe(steps.length)
    expect(proof('chart views')).toBe(Object.keys(KIND_LABEL).length)
    expect(OVERVIEW_FIGURES.find((f) => f.label === 'chart views')!.value).toBe(String(Object.keys(KIND_LABEL).length))
  })
})
