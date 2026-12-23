import { describe, expect, it } from 'vitest'
import { EXTENDED_APPS } from '../domain/constituentApps'
import { previewApp } from '../domain/constituentApps/preview/apps'
import { PREVIEW_PERSONAS } from '../domain/constituentApps/preview/personas'
import { tipKey } from '../domain/constituentApps/tipKey'
import type { AppDef } from '../domain/constituentApps/types'
import { APPS } from '../features/constituent/domain/apps'
import { TEAM_HOME } from '../features/constituent/domain/leasingPersonas'
import { LIVING_HOUSEHOLD_APP, LIVING_TEAM_APP } from '../features/constituent/domain/livingPersonas'
import { appTips } from '../shared/tips/apps'

const idsOf = (app: AppDef, profile = ''): string[] => app.tabs.flatMap((t) => t.pages.map((p) => tipKey(app, profile, t.key, p.key)))

/** Every page id of every app the constituent frame draws, grouped so a failure names the app. */
const GROUPS: Readonly<Record<string, readonly string[]>> = {
  ...Object.fromEntries(Object.values({ ...APPS, ...EXTENDED_APPS }).map((a) => [a.id, [...idsOf(a), ...(a.id === 'leasing' ? TEAM_HOME.pages.map((p) => tipKey(a, '', 'home', p.key)) : [])]])),
  livingPersonas: [...idsOf(LIVING_HOUSEHOLD_APP), ...idsOf(LIVING_TEAM_APP)],
  // Routed beside the tabs (ConstituentApp, LivingPersonaApp), so no app definition lists them.
  teamCoordination: [
    ...['announcements', 'heads-ups'].map((p) => `leasing/team/${p}`),
    ...['announcements', 'heads-ups', 'incidents', 'notices', 'day'].map((p) => `living/team/${p}`),
  ],
  preview: PREVIEW_PERSONAS.flatMap((p) => idsOf(previewApp(p), p.code)),
}

describe('constituent app tips', () => {
  for (const [name, ids] of Object.entries(GROUPS)) {
    it(`gives every page of ${name} at least six different tips`, () => {
      expect(ids.filter((id) => (appTips(id)?.length ?? 0) < 6)).toEqual([])
      for (const id of ids) {
        const tips = appTips(id)!
        expect(new Set(tips).size, id).toBe(tips.length)
        for (const t of tips) expect(t.trim().length, id).toBeGreaterThan(10)
      }
    })
  }
})
