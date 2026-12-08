import { describe, expect, it } from 'vitest'
import { MASCOT_POSES } from '../../../shared/ui/mascotPoses'
import { readFileSync } from 'node:fs'
import { PERSONA_INTROS, personaIntroFor, WINSTON_ASKING_ROLES, winstonFor, ROLE_TOOLS, toolsFor } from './personaIntros'

/** The sixteen role codes seeded in db/seed/01-synthetic-seed.sql (app.Role). */
const ROLE_CODES = ['EXECUTIVE', 'COO', 'FINANCE', 'ASSET_MANAGER', 'REGIONAL_MANAGER', 'PROPERTY_MANAGER', 'LEASING_MANAGER', 'ANALYST', 'MARKETING', 'UNIVERSITY_PARTNERSHIP', 'FACILITIES', 'PROCUREMENT', 'DEVELOPMENT', 'INVESTOR_REPORTING', 'DATA_ADMIN', 'LEGAL_RISK']

describe('persona introductions', () => {
  it('covers every seeded role exactly once', () => {
    expect(PERSONA_INTROS.map((p) => p.code).sort()).toEqual([...ROLE_CODES].sort())
    expect(personaIntroFor('FINANCE')?.name).toMatch(/Finance/)
    expect(personaIntroFor('NOPE')).toBeUndefined()
    expect(personaIntroFor(null)).toBeUndefined()
  })

  it('gives each persona a full page: intro, responsibilities, goals, needs and features', () => {
    for (const p of PERSONA_INTROS) {
      expect(p.name.length, p.code).toBeGreaterThan(3)
      expect(p.subtext.length, p.code).toBeGreaterThan(10)
      expect(p.intro.length, p.code).toBeGreaterThanOrEqual(2)
      expect(p.responsibilities.length, p.code).toBeGreaterThanOrEqual(4)
      expect(p.goals.length, p.code).toBeGreaterThanOrEqual(3)
      expect(p.needs.length, p.code).toBeGreaterThanOrEqual(4)
      expect(p.features.length, p.code).toBeGreaterThanOrEqual(5)
      for (const f of p.features) expect(f.title && f.text && f.where, `${p.code}: ${f.title}`).toBeTruthy()
      expect(Object.keys(MASCOT_POSES), p.code).toContain(p.pose)
    }
  })
})

describe('Winston in the introductions', () => {
  it('lists asking only for the roles the seed grants AI.USE', () => {
    const grant = readFileSync('db/seed/01-synthetic-seed.sql', 'utf8').split('\n').find((l) => l.includes("p.PermissionCode=N'AI.USE'") && l.includes('r.RoleCode IN('))!
    const seeded = [...grant.matchAll(/N'([A-Z_]+)'/g)].map((m) => m[1]).filter((c) => c !== 'AI')
    expect([...WINSTON_ASKING_ROLES].sort()).toEqual(seeded.sort())
    expect(winstonFor('FINANCE').join(' ')).toContain('Ask a question')
    expect(winstonFor('LEGAL_RISK').join(' ')).not.toContain('Ask a question')
  })
})

describe('Tools in the introductions', () => {
  it('names the tools the server lists for each role', () => {
    const catalogue = readFileSync('server/CampusInsights.Api/Domain/ToolCatalog.cs', 'utf8')
    const tools = [...catalogue.matchAll(/T\("[\w-]+", "([^"]+)",[^\n]*\n\s*\[[^\]]*\],\s*\n\s*\[([^\]]*)\],/g)]
    for (const role of ROLE_CODES) expect(ROLE_TOOLS[role], role).toEqual(tools.filter((t) => t[2]!.includes(`"${role}"`)).map((t) => t[1]))
  })
  it('says nothing about role tools a role does not have', () => {
    expect(toolsFor('NOPE').join(' ')).not.toContain('For your role')
  })
})
