// Guard (docs/visual-pages-plan.md, VP0): every page of every app has a row in the page register, the picture stylesheet uses theme tokens only, and the kit imports no feature.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'
import { ALL_APPS } from '../features/constituent/domain/allApps'
import { LIVING_HOUSEHOLD_APP, LIVING_TEAM_APP } from '../features/constituent/domain/livingPersonas'
import { appBase, type AppDef } from '../domain/constituentApps/types'
import { PAGE_VISUALS, type PageVisual } from '../shared/visual/logic/pageVisuals'

const read = (path: string) => readFileSync(path, 'utf8')

const appKey = (app: AppDef) => (app.id === 'living' ? `living-${appBase(app).split('/')[2]}` : app.id)
const APPS: readonly AppDef[] = [...Object.values(ALL_APPS), LIVING_HOUSEHOLD_APP, LIVING_TEAM_APP]

const catalogue = read('server/CampusInsights.Api/Domain/LivingStageCatalog.cs')
const residentPages = [...catalogue.matchAll(/P\("([^"]+)", "([^"]+)", "([^"]+)", "([^"]+)"/g)].map((m) => m[3]!)

const routesIn = (source: string) => [...source.matchAll(/<Route\s+(?:path="([^"]+)"|index)/g)].map((m) => m[1] ?? '/')
const app = read('src/app/App.tsx')
const insightsRoutes = routesIn(app.slice(app.indexOf('<Route element={<Shell />}>'), app.indexOf('</WorkspaceProvider>')))
  .filter((r) => r !== '*' && r !== 'dev/widgets')
// The layout route itself has no path, so it is not listed; the index route is Home.
const livingRoutes = routesIn(read('src/app/LivingApp.tsx')).filter((r) => r.startsWith('me') || r.startsWith('updates') || r === 'welcome' || r === 'living')

const expected: Record<string, string[]> = {
  ...Object.fromEntries(APPS.map((a) => [appKey(a), [...new Set(a.tabs.flatMap((t) => t.pages.map((p) => p.key)))]])),
  living: residentPages,
  insights: insightsRoutes,
}

function sameKeys(key: string, pages: string[]) {
  const rows = Object.keys(PAGE_VISUALS[key] ?? {})
  expect(pages.filter((p) => !rows.includes(p)), `${key}: pages with no register row`).toEqual([])
  expect(rows.filter((r) => !pages.includes(r)), `${key}: rows for pages that do not exist`).toEqual([])
}

describe('the page register', () => {
  it('reads the catalogue and the routes', () => {
    expect(residentPages.length).toBeGreaterThan(30)
    expect(insightsRoutes.length).toBeGreaterThan(80)
    expect(livingRoutes).toContain('updates/:touchpointId')
  })
  it('has a row for every page of every app, and no other', () => {
    for (const [key, pages] of Object.entries(expected)) sameKeys(key, pages)
    expect(Object.keys(PAGE_VISUALS).sort()).toEqual([...Object.keys(expected), 'living-frame'].sort())
  })
  it('covers Campus Living’s own pages', () => {
    const rows = Object.keys(PAGE_VISUALS['living-frame']!)
    expect(livingRoutes.filter((r) => !rows.includes(r))).toEqual([])
  })
  it('gives a picture or a reason, and a phase', () => {
    for (const [key, rows] of Object.entries(PAGE_VISUALS)) {
      for (const [page, v] of Object.entries(rows) as [string, PageVisual][]) {
        expect(v.pictures.length > 0 || !!v.why, `${key}/${page}`).toBe(true)
        expect(v.phase, `${key}/${page}`).toMatch(/^V[IP]\d+$/)
      }
    }
  })
})

function files(dir: string): string[] {
  return readdirSync(dir).flatMap((name) => { const p = join(dir, name); return statSync(p).isDirectory() ? files(p) : [p] })
}

describe('the picture kit', () => {
  it('colours from theme tokens only', () => {
    const css = read('src/styles/visuals.css').replace(/\/\*[\s\S]*?\*\//g, '')
    expect(css.match(/#[0-9a-f]{3,8}\b|\brgba?\(|\bhsla?\(/gi)).toBeNull()
  })
  it('imports no feature', () => {
    for (const file of files('src/shared/visual')) expect(read(file), file).not.toMatch(/from '[./]*\/(features|app)\//)
  })
  it('never reads the device clock', () => {
    for (const file of files('src/shared/visual').filter((f) => !f.endsWith('.test.ts'))) expect(read(file), file).not.toMatch(/Date\.now\(|new Date\(\)/)
  })
})
