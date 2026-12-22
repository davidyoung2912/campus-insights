// Guard: the Campus Living client stays in step with the server's navigation catalogue (LivingStageCatalog.cs), and the two products stay apart.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'
import { PAGE_BLURBS, PREVIEWS, STAGE_LABELS } from '../features/living/domain/livingCopy'
import { LIVING_TAB_ICONS } from '../features/living/shell/livingIcons'
import { LIVING_TIP_CATALOGUE, livingTipId } from '../shared/tips/livingTips'

const catalogue = readFileSync('server/CampusInsights.Api/Domain/LivingStageCatalog.cs', 'utf8')
const tabs = [...catalogue.matchAll(/T\("([^"]+)", "([^"]+)", "([^"]+)", "(\w+)"/g)].map((m) => ({ key: `${m[1]}-${m[2]}`, route: `/living/${m[1]}/${m[2]}`, label: m[3], area: m[4] }))
const pages = [...catalogue.matchAll(/P\("([^"]+)", "([^"]+)", "([^"]+)", "([^"]+)"(?:, (true|false))?(?:, (true|false))?\)/g)].map((m) => ({ stage: m[1], tab: m[2], key: m[3], label: m[4], preview: m[5] === 'true', landing: m[6] === 'true' }))
const stages = [...catalogue.matchAll(/new\(LivingStages\.\w+, "([^"]+)", "([^"]+)"/g)].map((m) => m[1])

describe('the server catalogue is read', () => {
  it('finds six phases, eighteen tabs and a landing page for each tab', () => {
    expect(stages).toHaveLength(6)
    expect(tabs).toHaveLength(18)
    for (const t of tabs) expect(pages.some((p) => `${p.stage}-${p.tab}` === t.key && p.landing), t.key).toBe(true)
  })
})

describe('client and catalogue agree', () => {
  it('has an icon for Home, Me and every tab', () => {
    for (const k of ['home', 'me', ...tabs.map((t) => t.key)]) expect(LIVING_TAB_ICONS[k], k).toBeTruthy()
    expect(Object.keys(LIVING_TAB_ICONS).sort()).toEqual(['home', 'me', ...tabs.map((t) => t.key)].sort())
  })
  it('names each phase as the server does', () => {
    expect(Object.values(STAGE_LABELS).sort()).toEqual([...stages].sort())
  })
  it('describes every page, and has a preview and tips for every preview page', () => {
    for (const p of pages) expect(PAGE_BLURBS[p.key], p.key).toBeTruthy()
    for (const p of pages.filter((x) => x.preview)) {
      expect(PREVIEWS[p.key], p.key).toBeTruthy()
      expect(p.landing, `${p.key} is a tab's landing page`).toBe(true)
      expect(LIVING_TIP_CATALOGUE[`${p.stage}-${p.tab}`], p.key).toHaveLength(6)
    }
    expect(Object.keys(PREVIEWS).sort()).toEqual(pages.filter((x) => x.preview).map((x) => x.key).sort())
  })
  it('gives every tab route a tip id only when it has tips', () => {
    for (const t of tabs) expect(livingTipId(t.route) !== null, t.key).toBe(t.key in LIVING_TIP_CATALOGUE)
  })
  it('gives every page route six tips', () => {
    expect(pages.length).toBeGreaterThan(tabs.length)
    for (const p of pages) {
      const route = p.landing ? `/living/${p.stage}/${p.tab}` : `/living/${p.stage}/${p.tab}/${p.key}`
      const id = livingTipId(route)
      expect(id, route).not.toBeNull()
      expect(LIVING_TIP_CATALOGUE[id!]?.length, route).toBeGreaterThanOrEqual(6)
    }
  })
  it('uses a colour area the client knows', () => {
    for (const t of tabs) expect(['blue', 'teal', 'pink', 'gold', 'plum'], t.key).toContain(t.area)
  })
})

describe('the 100-feature coverage document', () => {
  const doc = readFileSync('docs/living-requirements-coverage.md', 'utf8')
  const rows = [...doc.matchAll(/^\| (\d+) \| [^|]+ \| (Built|Partly|Not built) \| [^|]+ \|$/gm)]
  it('lists every feature once', () => {
    expect(rows.map((m) => Number(m[1]))).toEqual(Array.from({ length: 100 }, (_, i) => i + 1))
  })
  it('states the counts its rows add up to', () => {
    const of = (s: string) => rows.filter((m) => m[2] === s).length
    expect(doc).toContain(`Built: ${of('Built')}. Partly: ${of('Partly')}. Not built: ${of('Not built')}.`)
  })
})

describe('the products stay apart', () => {
  const walk = (dir: string): string[] => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]))
  const living = walk('src/features/living').filter((f) => /\.tsx?$/.test(f) && !/\.test\./.test(f))
  it('makes no Campus Insights call from the Living client (a resident account is refused every one)', () => {
    const insights = /(useWorkspace|WorkspaceProvider|getWorkspace|getMe\b|useUnreadCount|ServiceNotices|DemoDateNote|getPreferences|savePreferences|useSectionPrefs|useViewPrefs)/
    expect(living.filter((f) => insights.test(readFileSync(f, 'utf8').replace(/\/\*[\s\S]*?\*\/|\/\/.*$/gm, '')))).toEqual([])
  })
  it('mounts the Living routes only for a resident session', () => {
    const app = readFileSync('src/app/App.tsx', 'utf8')
    expect(app).toMatch(/own === 'living'[\s\S]*<LivingApp \/>/)
  })
})
