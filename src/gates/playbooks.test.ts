import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { RECOMMENDATION_METRICS } from '../shared/widgets/logic/recommendation'

/**
 * Playbooks are data (Phase 27 C5): db/seed/14-playbooks.sql. The server rejects nothing at run time, so this keeps the rows honest: no vague step (design 6.4, mirrored by
 * RecommendationRules.VaguePhrases), a role and a measure on every row, a trigger the code knows, and only measures the client asks about.
 */
const seed = readFileSync('db/seed/14-playbooks.sql', 'utf8')
const rules = readFileSync('server/CampusInsights.Api/Domain/Recommendations.cs', 'utf8')
const block = seed.slice(seed.indexOf('INSERT INTO app.Playbook'))
const rows = [...block.matchAll(/\(N'([A-Z0-9-]+)',N'([A-Z0-9_]+)',N'([A-Z_]+)',N'((?:[^']|'')+)',\s*N'((?:[^']|'')+)',\s*N'([A-Z_]+)',N'([A-Z]{2,4}-\d{3})',(\d+),(NULL|N'(?:[^']|'')*'),(\d+)\)/g)]
  .map((m) => ({ code: m[1], kind: m[2], trigger: m[3], title: m[4], step: m[5], role: m[6], metric: m[7], days: Number(m[8]) }))

describe('playbook seed', () => {
  it('has rows', () => expect(rows.length).toBe(28))
  it('uses unique codes', () => expect(new Set(rows.map((r) => r.code)).size).toBe(rows.length))
  it('keeps every step specific', () => {
    const vague = [...rules.matchAll(/"(look into this|improve leasing|review the property|consider contacting the vendor|start with the biggest mover)"/g)].map((m) => m[1])
    expect(vague).toHaveLength(5)
    for (const r of rows) {
      const text = `${r.title} ${r.step}`.toLowerCase()
      for (const v of vague) expect(text, r.code).not.toContain(v)
      expect(r.step.length, r.code).toBeGreaterThanOrEqual(60)
    }
  })
  it('knows its triggers, review window, role and measure', () => {
    const triggers = [...rules.matchAll(/(?:Always|NotLikeForLike|HasExcluded) = "([A-Z_]+)"/g)].map((m) => m[1])
    for (const r of rows) {
      expect(triggers, r.code).toContain(r.trigger)
      expect(r.days, r.code).toBeGreaterThanOrEqual(1)
      expect(r.days, r.code).toBeLessThanOrEqual(90)
      expect(r.role, r.code).toMatch(/^[A-Z_]+$/)
      expect(RECOMMENDATION_METRICS, r.code).toContain(r.metric)
      expect(['PACE_GAP', 'STAGE_L2A', 'STAGE_A2L', 'TURN_READINESS', 'BACKLOG_AGE', 'NOI_BEHIND', 'MARKETING_CHANNEL', 'VENDOR_VALUE', 'CREW_REWORK'], r.code).toContain(r.kind)
      expect(r.kind === 'PACE_GAP' ? ['LEA-010', 'LEA-011', 'LEA-012'] : r.kind === 'STAGE_L2A' ? ['LEA-004'] : r.kind === 'STAGE_A2L' ? ['LEA-005'] : r.kind === 'BACKLOG_AGE' ? ['MNT-002'] : r.kind === 'NOI_BEHIND' ? ['FIN-007'] : r.kind === 'MARKETING_CHANNEL' ? ['MKT-002'] : r.kind === 'VENDOR_VALUE' ? ['EXP-010'] : r.kind === 'CREW_REWORK' ? ['CRW-004'] : ['OCC-010'], r.code).toContain(r.metric)
    }
  })
  it('names a role, never a person, and promises no result', () => {
    for (const r of rows) expect(`${r.title} ${r.step}`, r.code).not.toMatch(/will (improve|increase|raise|recover)|guarantee/i)
  })
  it('is in the reset manifest and the run list', () => {
    expect(readFileSync('db/reset-manifest.json', 'utf8')).toContain('seed/14-playbooks.sql')
    expect(readFileSync('db/run-all.sql', 'utf8')).toContain('seed/14-playbooks.sql')
  })
})
