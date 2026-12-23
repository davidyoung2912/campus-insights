import { readFileSync, readdirSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { MONITORS, REGISTERED_MONITORS, WINSTON_TOOLS, CHART_GROUPS, MYCROFT_DETAILS, WINSTON_DETAILS, CHART_DETAILS, MYCROFT_NEXT, MYCROFT_FUTURE, WINSTON_NEXT, WINSTON_FUTURE, CHARTS_NEXT, CHARTS_FUTURE } from '../features/about/domain/engines'
import { APP_INTELLIGENCE, INTELLIGENCE_DETAILS, INTELLIGENCE_FIGURES, INTELLIGENCE_FUTURE, INTELLIGENCE_NEXT } from '../features/about/domain/intelligence'
import { ENTRATA_DETAILS, ENTRATA_FUTURE, ENTRATA_NEXT, DOORS, SERVICES } from '../features/about/domain/entrata'
import { KIND_LABEL } from '../shared/widgets/logic/chartViews'

const read = (p: string) => readFileSync(p, 'utf8')

const walk = (dir: string): string[] => readdirSync(dir, { withFileTypes: true }).flatMap((e) => {
  const p = dir + '/' + e.name
  return /\/(bin|obj)$/.test(p) ? [] : e.isDirectory() ? walk(p) : p.endsWith('.cs') ? [p] : []
})
const figure = (label: string): number => Number(INTELLIGENCE_FIGURES.find((f) => f.label === label)!.value.replace(/[^0-9]/g, ''))

describe('the Intelligence page figures match the code', () => {
  it('counts monitors, tools, measures, playbooks and pages', () => {
    const verify = read('db/02-verify.sql')
    expect(REGISTERED_MONITORS).toBe(Number(/N'MycroftMonitors',COUNT_BIG\(\*\),(\d+)/.exec(verify)![1]))
    expect(MONITORS.length).toBe(Number(/N'MycroftFirstVersions',COUNT_BIG\(\*\),(\d+)/.exec(verify)![1]))
    expect(figure('monitors running')).toBe(MONITORS.length)
    expect(figure('fixed tools')).toBe(WINSTON_TOOLS.rows.length)
    const measures = new Set(read('server/CampusInsights.Api/Metrics/MetricRegistry.cs').match(/"[A-Z0-9]{2,4}-\d{3}"/g))
    expect(figure('certified measures')).toBe(measures.size)
    expect(figure('playbooks')).toBe((read('db/seed/14-playbooks.sql').match(/^\s*\(N'/gm) ?? []).length)
    expect(figure('pages with built-in help')).toBe((read('server/CampusInsights.Api/Domain/WinstonPageCatalogue.cs').match(/^\s*P\("/gm) ?? []).length)
  })
  it('keeps a model out of every app but Campus Insights', () => {
    const allowed = [/Program\.cs$/, /Endpoints\/AiEndpoints\.cs$/, /Endpoints\/SimulatorEndpoints\.cs$/, /Services\/Ai\//]
    const users = walk('server/CampusInsights.Api').filter((f) => /Anthropic|IClaudeClient|IAiModel|ClaudeClientFactory/.test(read(f)))
    expect(users.filter((f) => !allowed.some((re) => re.test(f)))).toEqual([])
    expect(figure('place a model is used')).toBe(1)
    const generative = APP_INTELLIGENCE.filter((a) => !/^None/.test(a.generative)).map((a) => a.app)
    expect(generative).toEqual(['Campus Insights'])
  })
  it('names every Campus Crew monitor it counts', () => {
    expect(MONITORS.filter((m) => /Campus Crew/.test(m.name)).length).toBe(7)
  })
})

describe('Mycroft, Winston and Charts About pages match the code', () => {
  it('lists every evaluator once', () => {
    const codes = [...read('server/CampusInsights.Api/Mycroft/Rules/Evaluators.cs').matchAll(/string Code = "([A-Z0-9_]+)"/g)].map((m) => m[1]!)
    expect(new Set(MONITORS.map((m) => m.evaluator))).toEqual(new Set(codes))
  })
  it('counts the tools', () => {
    const tools = [...read('server/CampusInsights.Api/Domain/AiPolicy.cs').matchAll(/public const string \w+ = "([a-z_]+)";/g)].map((m) => m[1]!).filter((n) => n.includes('_') || n === 'metric_lookup')
    // Every approved tool has a row, so a new tool fails here until the page lists it.
    const approved = /Approved = \[([^\]]+)\]/.exec(read('server/CampusInsights.Api/Domain/AiPolicy.cs'))![1]!.split(',').length
    expect(tools.length).toBeGreaterThanOrEqual(approved)
    expect(WINSTON_TOOLS.rows.length).toBe(approved)
  })
  it('groups every chart view once, by its name', () => {
    // A note in brackets, such as "Funnel (as a table)", is not part of the name.
    const named = CHART_GROUPS.rows.flatMap((r) => r[1]!.split(', ')).map((n) => n.replace(/ \(.*\)$/, '').toLowerCase())
    expect(named.sort()).toEqual(Object.values(KIND_LABEL).map((n) => n.toLowerCase()).sort())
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
