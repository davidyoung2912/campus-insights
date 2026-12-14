import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { MONITORS, WINSTON_TOOLS, CHART_GROUPS, MYCROFT_DETAILS, WINSTON_DETAILS, CHART_DETAILS, MYCROFT_NEXT, MYCROFT_FUTURE, WINSTON_NEXT, WINSTON_FUTURE, CHARTS_NEXT, CHARTS_FUTURE } from '../features/about/domain/engines'
import { INTELLIGENCE_DETAILS, INTELLIGENCE_FUTURE, INTELLIGENCE_NEXT } from '../features/about/domain/intelligence'
import { ENTRATA_DETAILS, ENTRATA_FUTURE, ENTRATA_NEXT, DOORS, SERVICES } from '../features/about/domain/entrata'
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
  it('keeps the Intelligence page labelled, unique and free of the wording we avoid', () => {
    expect(new Set(INTELLIGENCE_DETAILS.map((b) => b.id)).size).toBe(INTELLIGENCE_DETAILS.length)
    for (const c of [...INTELLIGENCE_NEXT, ...INTELLIGENCE_FUTURE]) { expect(c.lead.length).toBeGreaterThan(10); expect(c.items.length).toBeGreaterThan(0) }
    for (const c of INTELLIGENCE_FUTURE) expect(c.status).toBe('Proposed')
    expect(INTELLIGENCE_NEXT.length).toBeGreaterThanOrEqual(6)
    for (const f of ['src/features/about/domain/intelligence.ts', 'src/features/about/ui/IntelligencePages.tsx']) {
      const words = read(f).replace(/\/\*[\s\S]*?\*\//g, '')
      expect(words, f).not.toMatch(/\bAI\b|language model|\bLLM\b/i)
    }
  })
  it('keeps the Entrata page labelled, sourced and careful about what it claims', () => {
    expect(new Set(ENTRATA_DETAILS.map((b) => b.id)).size).toBe(ENTRATA_DETAILS.length)
    expect(DOORS.length).toBe(5)
    expect(SERVICES.rows.length).toBeGreaterThanOrEqual(15)
    for (const c of [...ENTRATA_NEXT, ...ENTRATA_FUTURE]) { expect(c.lead.length).toBeGreaterThan(10); expect(c.items.length).toBeGreaterThan(0) }
    for (const c of ENTRATA_FUTURE) expect(c.status).toBe('Proposed')
    // Only the receiving end exists; nothing may claim a built connection to a real system.
    expect(ENTRATA_NEXT.filter((c) => c.status === 'Built')).toEqual([])
    const words = read('src/features/about/domain/entrata.ts').replace(/\/\*[\s\S]*?\*\//g, '')
    expect(words).not.toMatch(/\bAI\b|language model|\bLLM\b|Campus Apartments|\d\s?[–-]\s?\d+\s?%/)
    expect(words).toMatch(/Snowflake/)
    for (const w of ['Data Direct', 'Data Share', 'webhook']) expect(words.toLowerCase()).toContain(w.toLowerCase())
  })
})
