// Guard: every persona with an introduction has collaboration details, and no entry is left over.
import { describe, expect, it } from 'vitest'
import { ALL_APPS } from '../features/constituent/domain/allApps'
import { PROFILE_TOGETHER } from '../features/constituent/domain/introCollaboration'
import { PERSONA_TOGETHER } from '../shared/persona/collaboration'
import { INTRO_CODES } from '../shared/persona/introCodes'
import { LIVING_INTROS, LIVING_TOGETHER } from '../shared/living/livingIntros'

describe('collaboration in the introductions', () => {
  it('covers every staff role, app profile and lease phase', () => {
    expect(Object.keys(PERSONA_TOGETHER).sort()).toEqual([...INTRO_CODES].sort())
    expect(Object.keys(PROFILE_TOGETHER).sort()).toEqual(Object.values(ALL_APPS).flatMap((a) => a.profiles.map((p) => a.id + ':' + p.code)).sort())
    expect(Object.keys(LIVING_TOGETHER)).toEqual(LIVING_INTROS.map((i) => i.stageCode))
  })
  it('keeps to the wording we use and says Slack is simulated', () => {
    for (const rows of [...Object.values(PERSONA_TOGETHER), ...Object.values(PROFILE_TOGETHER), ...Object.values(LIVING_TOGETHER)]) {
      const words = rows.flat().join(' ')
      expect(words).not.toMatch(/\bAI\b|language model|Claude|Campus Apartments|Entrata|Yardi|RealPage/)
      if (/Slack/.test(words)) expect(words).toMatch(/simulated/i)
    }
  })
})
