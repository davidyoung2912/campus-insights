import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { A11Y_OPEN, DECISION_GROUPS, READINESS_ROWS, SECURITY_EDGES, TRUST_INTELLIGENCE } from '../features/about/domain/assurance'
import { ASSISTANT_POINTS, SECURITY_POINTS } from '../features/about/domain/content'
import { BUILD_PHASES, COVERAGE, DOMAINS, GUARDS, HOOD, REQUIREMENT_SOURCES, SESSION_STEPS } from '../features/about/domain/sections'

const read = (p: string) => readFileSync(p, 'utf8')

describe('the Trust, Security and Status pages match the repository', () => {
  const readiness = read('docs/production-readiness-review.md')
  const coverage = read('docs/requirements-coverage.md')

  it('quotes each readiness gate and status from the review', () => {
    for (const r of READINESS_ROWS) expect(readiness, r.gate).toContain('| ' + r.gate + ' | ' + r.status)
  })
  it('groups exactly the requirements recorded as decisions', () => {
    const table = coverage.split('## Out of scope for the synthetic demonstration (decision)')[1]!
    const ids = [...table.matchAll(/^\| ([A-Z0-9]+-\d+) \|/gm)].map((m) => m[1]!)
    const grouped = DECISION_GROUPS.flatMap((g) => g.ids)
    expect(new Set(grouped).size).toBe(grouped.length)
    expect([...grouped].sort()).toEqual([...ids].sort())
    expect(COVERAGE.find((c) => c.label === 'recorded decisions')?.value).toBe(String(ids.length))
  })
  it('counts each requirement set from its document', () => {
    const ids = (doc: string, re: RegExp) => new Set(read('docs/' + doc).match(re)).size
    const master = 'CampusInsights_Master_Functional_Requirements_and_Traceability_Specification.md'
    const living = read('docs/living-requirements-coverage.md')
    const expected: Record<string, number> = {
      'Master functional requirements': ids('requirements-coverage.md', /\b[A-Z][A-Z0-9]{1,3}-\d{3}\b/g),
      'Campus Living blueprint': [...living.matchAll(/^\| \d+ \|/gm)].length,
      'Master non-functional requirements': ids(master, /\bNFR-\d{3}\b/g),
      'Master calculation acceptance tests': ids(master, /\bCAL-\d{3}\b/g),
      'Collaboration and Slack requirements': ids('collaboration-requirements-plan.md', /\b[A-Z]{3}-\d{2}\b/g),
      'Mycroft requirements': ids('CampusInsights_Mycroft_Functional_Requirements_v1.2_Expanded_Persona_Event_Catalogue.md', /\bMYC-[A-Z]+-\d{3}\b|\b(?:MON|MONX)-\d{3}\b/g),
      // The sixteen Insights personas number their twelve features in a list; every other persona's carry identifiers.
      'Persona feature catalogue': ids('CampusOne_Complete_Persona_12_Must_Have_Feature_Wins.md', /\b(?:LE|LV|FA|CR|CN)\d{2}-\d{2}\b/g) + ids('CampusOne_Complete_Persona_12_Must_Have_Feature_Wins.md', /^### P\d{2} /gm) * 12,
      'Extended enterprise applications': ids('CampusOne_Extended_Enterprise_Applications_Functional_Requirements.md', /\b(?:CAP|MKT|PRJ|SAF|SH|TAL)-\d{3}\b/g),
    }
    for (const r of REQUIREMENT_SOURCES) expect(r.items, r.title).toBe(expected[r.title])
    const figure = (label: string) => Number(COVERAGE.find((c) => c.label === label)!.value.replace(/,/g, ''))
    const total = REQUIREMENT_SOURCES.reduce((n, r) => n + r.items, 0)
    const checked = REQUIREMENT_SOURCES.filter((r) => r.check === 'One by one').reduce((n, r) => n + r.items, 0)
    expect(figure('numbered items')).toBe(total)
    expect(figure('checked one by one')).toBe(checked)
    const master3 = ['Built', 'Partly built'].map((k) => Number(new RegExp('^\\| ' + k + ' \\| (\\d+)', 'm').exec(coverage)![1]))
    const living3 = ['Built', 'Partly', 'Not built'].map((k) => Number(new RegExp('\\b' + k + ': (\\d+)\\.').exec(living)![1]))
    expect(figure('built')).toBe(master3[0]! + living3[0]!)
    expect(figure('partly built')).toBe(master3[1]! + living3[1]!)
    expect(figure('not built')).toBe(living3[2]!)
    expect(figure('built') + figure('partly built') + figure('not built') + figure('recorded decisions')).toBe(checked)
  })
  it('lists every open accessibility item in the audit', () => {
    const audit = read('docs/accessibility-audit.md').split('## Not yet done')[1]!.split('## How to close')[0]!
    expect([...audit.matchAll(/^\d+\. /gm)].length).toBe(A11Y_OPEN.length)
  })
  it('shows every access domain the schema allows', () => {
    const domains = /CK_AppRole_Domain CHECK\(AccessDomainCode IN\(([^)]*)\)/.exec(read('db/01-schema.sql'))![1]!.match(/N'[A-Z_]+'/g)!
    expect(DOMAINS.length).toBe(domains.length)
  })
  it('states how many kinds of step Winston prepares', () => {
    const src = read('server/CampusInsights.Api/Domain/WinstonProposals.cs')
    // ANNOTATE to RECORD_MEETING are the prepared steps, as in about.test.ts; the others only open a page or arrange a table.
    const prepared = [...src.slice(src.indexOf('"ANNOTATE"') - 60, src.indexOf('"RECORD_MEETING"') + 20).matchAll(/public const string \w+ = "[A-Z_]+";/g)]
    expect(prepared.length).toBe(20)
    expect(ASSISTANT_POINTS.map((p) => p.text).join(' ')).toContain('Twenty kinds of step')
  })
  it('keeps the descriptions in step with what is built', () => {
    expect(HOOD.map((h) => h.text).join(' ')).toContain('Mycroft')
    expect(BUILD_PHASES.map((b) => b.title)).toEqual(expect.arrayContaining(['Mycroft', 'Campus Living']))
    expect(SESSION_STEPS.length).toBeGreaterThanOrEqual(6)
    expect(SECURITY_POINTS.length).toBeGreaterThanOrEqual(8)
    expect(SECURITY_EDGES.length).toBe(8)
    expect(TRUST_INTELLIGENCE.length).toBe(4)
    expect(GUARDS.length).toBeGreaterThanOrEqual(12)
  })
  it('stands behind its counts', () => {
    expect((read('docs/kpi-fixtures.md').match(/^## /gm) ?? []).length).toBeGreaterThanOrEqual(50)
    expect(read('server/CampusInsights.Api/Services/Correlation.cs')).toContain('nosniff')
    expect(read('server/CampusInsights.Api/Program.cs')).toContain('SetFallbackPolicy')
    expect(read('server/CampusInsights.Api/Program.cs')).toContain('AddRateLimiter')
    expect(read('db/03-roles.sql')).toContain('ci_migrator')
    expect(read('db/01-schema.sql')).toContain('LockedUntilUtc')
  })
})
