import { readdirSync, readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { OCCUPANCY_RULE, RULE_GROUPS, SCORECARD_SAMPLE } from '../features/about/domain/preview'
import { PROOF, REVIEW_CARDS, EVERYDAY_TOOLS, TOOL_SHELVES } from '../features/about/domain/latest'
import { toolCatalogueText } from '../testing/toolSources'
import { DAYS_PER_STAGE, INTERESTS, STAGES } from '../features/about/domain/interactive'
import { PAGE_TOOLS } from '../shared/tools/toolModel'
import { KIND_LABEL } from '../shared/widgets/logic/chartViews'

/**
 * The About site quotes counts and names parts of the product. This reads the code they describe, so adding a tool, review, rule or chart view fails here until the
 * words catch up.
 */
const read = (path: string) => readFileSync(path, 'utf8')
const reviews = [...read('server/CampusInsights.Api/Domain/ReviewCatalog.cs').matchAll(/new\("([a-z]+)", "[^"]+", "[^"]+", PermissionCodes\./g)].map((m) => m[1]!)
const toolCatalogue = toolCatalogueText()
const rules = [...read('server/CampusInsights.Api/Domain/ExceptionRules.cs').matchAll(/public const string \w+ = "[A-Z0-9_]+_(?:BELOW|ABOVE|AT_LEAST|ABOVE_\d+)";/g)]
const proposals = read('server/CampusInsights.Api/Domain/WinstonProposals.cs')
// The prepared steps are the kinds from ANNOTATE to RECORD_MEETING; the ones before them only open a page.
const steps = [...proposals.slice(proposals.indexOf('"ANNOTATE"') - 60, proposals.indexOf('"RECORD_MEETING"') + 20).matchAll(/public const string \w+ = "[A-Z_]+";/g)]
const proof = (label: string) => Number(PROOF.find((p) => p.label === label)?.value)
const shelved = TOOL_SHELVES.flatMap((s) => s.tools)

describe('About site claims match the code', () => {
  it('describes every review', () => {
    expect(REVIEW_CARDS.map((r) => r.code).sort()).toEqual([...reviews].sort())
    expect(proof('working reviews')).toBe(reviews.length)
  })

  it('names tools that exist and counts every one', () => {
    for (const name of shelved) expect(toolCatalogue, name).toContain(`"${name}"`)
    expect(EVERYDAY_TOOLS).toEqual(expect.arrayContaining(PAGE_TOOLS.map((t) => t.title)))
    const counted = shelved.length + TOOL_SHELVES.reduce((n, s) => n + (s.more ?? 0), 0)
    expect(counted).toBe([...toolCatalogue.matchAll(/\bT\("/g)].length)
    expect(proof('tools beside the page')).toBe(EVERYDAY_TOOLS.length + counted)
    expect(new Set(shelved).size).toBe(shelved.length)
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
    const known = new Set([...PAGE_TOOLS.map((t) => t.title), ...shelved])
    for (const i of INTERESTS) for (const t of i.tools) expect(known.has(t), t).toBe(true)
  })

  it('counts the rule kinds, prepared steps and chart views', () => {
    expect(proof('kinds of warning rule')).toBe(rules.length)
    expect(proof('steps Winston can prepare')).toBe(steps.length)
    expect(proof('chart views')).toBe(Object.keys(KIND_LABEL).length)
    expect(read('src/features/about/ui/ArchDiagrams.tsx')).toContain(`sub="${Object.keys(KIND_LABEL).length} views, our own SVG"`)
  })
})
