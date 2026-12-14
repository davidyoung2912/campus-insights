import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { A11Y_OPEN, DECISION_GROUPS, READINESS_ROWS, SECURITY_EDGES, TRUST_INTELLIGENCE } from '../features/about/domain/assurance'
import { ASSISTANT_POINTS, SECURITY_POINTS } from '../features/about/domain/content'
import { BUILD_PHASES, COVERAGE, DOMAINS, GUARDS, HOOD, SESSION_STEPS } from '../features/about/domain/sections'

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
  it('lists every open accessibility item in the audit', () => {
    const audit = read('docs/accessibility-audit.md').split('## Not yet done')[1]!.split('## How to close')[0]!
    expect([...audit.matchAll(/^\d+\. /gm)].length).toBe(A11Y_OPEN.length)
  })
  it('shows every access domain the schema allows', () => {
    const domains = /CK_AppRole_Domain CHECK\(AccessDomainCode IN\(([^)]*)\)/.exec(read('db/01-schema.sql'))![1]!.match(/N'[A-Z_]+'/g)!
    expect(DOMAINS.length).toBe(domains.length)
  })
  it('says “more than twenty” only while there are more than twenty kinds of step', () => {
    const src = read('server/CampusInsights.Api/Domain/WinstonProposals.cs')
    const kinds = [...src.matchAll(/public const string (\w+) = "([A-Z_]+)";/g)].map((m) => m[2]!).filter((k) => !['NAVIGATE', 'FORM', 'WRITE', 'DISPLAY', 'OFFERED', 'CONFIRMED', 'DISMISSED'].includes(k))
    expect(kinds.length).toBeGreaterThan(20)
    expect(ASSISTANT_POINTS.map((p) => p.text).join(' ')).toContain('More than twenty kinds of step')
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
