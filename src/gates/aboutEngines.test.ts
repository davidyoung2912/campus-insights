import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { MONITORS, WINSTON_TOOLS, CHART_GROUPS, MYCROFT_DETAILS, WINSTON_DETAILS, CHART_DETAILS, MYCROFT_NEXT, MYCROFT_FUTURE, WINSTON_NEXT, WINSTON_FUTURE, CHARTS_NEXT, CHARTS_FUTURE } from '../features/about/domain/engines'
import { KIND_LABEL } from '../shared/widgets/logic/chartViews'

const read = (p: string) => readFileSync(p, 'utf8')

describe('Mycroft, Winston and Charts About pages match the code', () => {
  it('lists every evaluator once', () => {
    const codes = [...read('server/CampusInsights.Api/Mycroft/Rules/Evaluators.cs').matchAll(/string Code = "([A-Z0-9_]+)"/g)].map((m) => m[1]!)
    expect(new Set(MONITORS.map((m) => m.evaluator))).toEqual(new Set(codes))
  })
  it('counts the tools', () => {
    const tools = [...read('server/CampusInsights.Api/Domain/AiPolicy.cs').matchAll(/public const string \w+ = "([a-z_]+)";/g)].map((m) => m[1]!).filter((n) => n.includes('_') || n === 'metric_lookup')
    expect(WINSTON_TOOLS.rows.length).toBe(9)
    expect(tools.length).toBeGreaterThanOrEqual(9)
  })
  it('groups every chart view', () => {
    const named = CHART_GROUPS.rows.flatMap((r) => r[1]!.split(', ')).length
    expect(named).toBe(Object.keys(KIND_LABEL).length - 1 + 1)
  })
  it('has unique ids and labelled roadmaps', () => {
    for (const blocks of [MYCROFT_DETAILS, WINSTON_DETAILS, CHART_DETAILS]) expect(new Set(blocks.map((b) => b.id)).size).toBe(blocks.length)
    for (const caps of [MYCROFT_NEXT, MYCROFT_FUTURE, WINSTON_NEXT, WINSTON_FUTURE, CHARTS_NEXT, CHARTS_FUTURE]) {
      expect(caps.length).toBeGreaterThanOrEqual(6)
      for (const c of caps) { expect(c.lead.length).toBeGreaterThan(10); expect(c.items.length).toBeGreaterThan(0) }
    }
    for (const c of [...MYCROFT_FUTURE, ...WINSTON_FUTURE, ...CHARTS_FUTURE]) expect(c.status).toBe('Proposed')
  })
})
