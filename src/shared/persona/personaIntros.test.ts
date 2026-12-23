import { describe, expect, it } from 'vitest'
import { MASCOT_POSES } from '../ui/mascotPoses'
import { readFileSync } from 'node:fs'
import { PERSONA_FIT, PERSONA_INTROS, personaIntroFor, INTRO_FOR_ACCOUNT, WINSTON_ASKING_ROLES, winstonFor, ROLE_TOOLS, toolsFor } from './personaIntros'
import { toolCatalogueText } from '../../testing/toolSources'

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

describe('fit blocks', () => {
  it('belong to a real role, are complete and name no person, company or "AI"', () => {
    for (const [code, f] of Object.entries(PERSONA_FIT)) {
      expect(ROLE_CODES, code).toContain(code)
      expect(f.offers.length, code).toBeGreaterThanOrEqual(4)
      expect(f.commitments.length, code).toBeGreaterThanOrEqual(3)
      expect(f.start.length, code).toBeGreaterThanOrEqual(3)
      const all = [...f.messages, ...f.offers, ...f.commitments, ...f.questions, ...f.start].join(' ')
      expect(all, code).not.toMatch(/Andrew|Rebecca|Becky|Miles|Cara|Scott|Daniel|Adelman|James|Heather|Entrata|Campus Apartments|Mycroft|\bAI\b|language model/)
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
    const catalogue = toolCatalogueText()
    const tools = [...catalogue.matchAll(/T\("[\w-]+", "([^"]+)",[^\n]*\n\s*\[[^\]]*\],\s*\n\s*\[([^\]]*)\],/g)]
    for (const role of ROLE_CODES) expect(ROLE_TOOLS[role], role).toEqual(tools.filter((t) => t[2]!.includes(`"${role}"`)).map((t) => t[1]))
  })
  it('says nothing about role tools a role does not have', () => {
    expect(toolsFor('NOPE').join(' ')).not.toContain('For your role')
  })
})

describe('account introductions', () => {
  it('gives every demonstration account an introduction', async () => {
    const { DEMO_ACCOUNTS } = await import('../auth/demoAccounts')
    expect(Object.keys(INTRO_FOR_ACCOUNT).sort()).toEqual(DEMO_ACCOUNTS.map((a) => a.username).sort())
    for (const code of Object.values(INTRO_FOR_ACCOUNT)) expect(personaIntroFor(code), code).toBeDefined()
  })
})
