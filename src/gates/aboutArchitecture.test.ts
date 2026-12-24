import { readFileSync, readdirSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { API_AREAS, API_FIGURES, API_PARTS, CONSTRAINT_ROWS, DB_FIGURES, DB_PARTS, ERDS, OVERVIEW_FIGURES, PLATFORM_APPS, TABLES_BY_SCHEMA, UX_FIGURES, UX_PARTS } from '../features/about/domain/architecture'
import { PRODUCT_IDS } from '../shared/product/product'

const read = (p: string) => readFileSync(p, 'utf8')
const schema = read('db/01-schema.sql')
const spec = read('docs/CampusInsights_API_OpenAPI_3.1.yaml')

/** Every CREATE TABLE in the schema script, with its schema, name and body. */
function tables(): { schema: string; name: string; body: string }[] {
  const out: { schema: string; name: string; body: string }[] = []
  const re = /CREATE TABLE\s+(\w+)\.(\w+)\s*\(/g
  let m: RegExpExecArray | null
  while ((m = re.exec(schema))) {
    let i = re.lastIndex
    let d = 1
    while (d > 0 && i < schema.length) { const c = schema[i]; if (c === '(') d++; else if (c === ')') d--; i++ }
    out.push({ schema: m[1]!, name: m[2]!, body: schema.slice(re.lastIndex, i - 1) })
  }
  return out
}

/** Operations in the OpenAPI file, by method and path. */
function operations(): { method: string; path: string }[] {
  const ops: { method: string; path: string }[] = []
  let cur: string | null = null
  for (const l of spec.split('\n')) {
    const p = /^ {2}(\/[^:\s]*):\s*$/.exec(l)
    if (p) { cur = p[1]!; continue }
    if (/^ {2}\S/.test(l)) cur = null
    const o = /^ {4}(get|post|put|patch|delete):\s*$/.exec(l)
    if (o && cur) ops.push({ method: o[1]!, path: cur })
  }
  return ops
}

/** The number in a stated figure such as "1,200". Figures are stated exactly: a "+" floor goes stale without anyone noticing. */
const floor = (v: string): number => {
  expect(v, 'state the exact number').toMatch(/^[\d,]+$/)
  return Number(v.replace(/,/g, ''))
}
/** Sizes that move with almost every commit (lines, files, tests) may drift this far before the page has to be updated. UNTUNED. */
const DRIFT = 0.02
const near = (stated: number, actual: number, what: string) =>
  expect(Math.abs(actual - stated), `${what}: the page says ${stated}, the code has ${actual}`).toBeLessThanOrEqual(Math.ceil(actual * DRIFT))
/** The schema script without its comments. */
const sql = schema.replace(/\/\*[\s\S]*?\*\//g, '').replace(/--[^\n]*/g, '')
const fig = (label: string): number => floor(OVERVIEW_FIGURES.find((f) => f.label === label)!.value)
const figIn = (figs: readonly { value: string; label: string }[], label: string): number => floor(figs.find((f) => f.label === label)!.value)
const count = (re: RegExp, s: string): number => (s.match(re) ?? []).length
const files = (dir: string, ext: RegExp, skip: RegExp = /node_modules|\/bin\/|\/obj\//): string[] =>
  readdirSync(dir, { withFileTypes: true }).flatMap((e) => {
    const p = dir + '/' + e.name
    return skip.test(p) ? [] : e.isDirectory() ? files(p, ext, skip) : ext.test(e.name) ? [p] : []
  })

describe('the Architecture page matches the code', () => {
  const t = tables()
  it('lists every table exactly once, by schema', () => {
    const real: Record<string, string[]> = {}
    for (const x of t) (real[x.schema] ??= []).push(x.name)
    expect(TABLES_BY_SCHEMA).toEqual(real)
    expect(t.length).toBe(Object.values(TABLES_BY_SCHEMA).flat().length)
    expect(fig('SQL tables')).toBe(t.length)
  })
  it('states exactly what the schema holds', () => {
    const indexes = [...sql.matchAll(/CREATE\s+(UNIQUE\s+)?(?:NONCLUSTERED\s+)?INDEX\s[\s\S]*?(?=;|\n\s*(?:IF|GO|CREATE|END)\b)/gi)]
    const stated = {
      'foreign keys': count(/REFERENCES\s+\w+\.\w+\s*\(/g, sql),
      'unique constraints': count(/\bUNIQUE\b/g, sql) - count(/CREATE UNIQUE/gi, sql),
      'CHECK constraints': count(/\bCHECK\s*\(/g, sql),
      'DEFAULT constraints': count(/\bDEFAULT\b/g, sql),
      'explicit indexes': indexes.length,
      'tables with a public GUID': t.filter((x) => /\bPublicId\b/.test(x.body)).length,
    }
    for (const [label, n] of Object.entries(stated)) expect(figIn(DB_FIGURES, label), label).toBe(n)
    expect(fig('foreign keys')).toBe(stated['foreign keys'])
    const row = (kind: string) => floor(CONSTRAINT_ROWS.rows.find((r) => r[0] === kind)![1]!)
    expect(row('PRIMARY KEY')).toBe(count(/PRIMARY KEY/g, sql))
    expect(row('FOREIGN KEY')).toBe(stated['foreign keys'])
    expect(row('UNIQUE')).toBe(stated['unique constraints'])
    expect(row('CHECK')).toBe(stated['CHECK constraints'])
    expect(row('DEFAULT')).toBe(stated['DEFAULT constraints'])
    expect(row('Filtered unique index')).toBe(indexes.filter((m) => m[1] && /\bWHERE\b/i.test(m[0])).length)
    expect(figIn(DB_FIGURES, 'tables')).toBe(t.length)
    expect(figIn(DB_FIGURES, 'seed scripts')).toBe(readdirSync('db/seed').length)
    expect(figIn(DB_FIGURES, 'inline table functions')).toBe(count(/CREATE (?:OR ALTER )?FUNCTION/gi, sql))
    expect(figIn(DB_FIGURES, 'semantic views')).toBe(count(/CREATE (?:OR ALTER )?VIEW/gi, sql))
    expect(figIn(DB_FIGURES, 'immutability triggers')).toBe(count(/CREATE (?:OR ALTER )?TRIGGER/gi, sql))
  })
  it('keeps every key a BIGINT and every PublicId unique', () => {
    for (const x of t) {
      for (const m of x.body.matchAll(/^\s*(\w+Key)\s+(\w+)/gm)) expect(m[2], x.schema + '.' + x.name + '.' + m[1]).toBe('BIGINT')
      if (/\bPublicId\b/.test(x.body)) expect(x.body, x.name).toMatch(/UNIQUE\s*\(\s*PublicId\s*\)/)
    }
  })
  it('draws only tables and columns that exist', () => {
    const by = new Map(t.map((x) => [x.schema + '.' + x.name, x.body]))
    for (const erd of ERDS) {
      const ids = new Set(erd.entities.map((e) => e.id))
      for (const r of erd.relations) { expect(ids.has(r.from), erd.id + ' ' + r.from).toBe(true); expect(ids.has(r.to), erd.id + ' ' + r.to).toBe(true) }
      for (const e of erd.entities) {
        if (e.table.startsWith('what a grant')) continue
        const body = by.get(e.table)
        expect(body, e.table).toBeDefined()
        for (const c of e.cols) {
          expect(new RegExp('\\b' + c.name + '\\b').test(body!), e.table + '.' + c.name).toBe(true)
          if (c.key === 'FK') expect(body, e.table + '.' + c.name + ' is a foreign key').toMatch(new RegExp('FOREIGN KEY\\s*\\(\\s*' + c.name + '\\s*\\)'))
        }
        const w = e.w
        expect(e.x + w, e.id + ' fits the picture').toBeLessThanOrEqual(erd.width)
        expect(e.y + 28 + e.cols.length * 18 + 6, e.id + ' fits the picture').toBeLessThanOrEqual(erd.height)
      }
    }
  })
  it('names the API areas against the contract', () => {
    const ops = operations()
    const area = (path: string) => API_AREAS.find((a) => a.prefixes.includes((path.startsWith('/api/v1/') ? path.split('/')[3]! : path.split('/')[1]!).replace(/[{}]/g, '')))
    for (const a of API_AREAS) expect(ops.filter((o) => area(o.path) === a).length, a.name).toBe(a.count)
    expect(ops.filter((o) => !area(o.path))).toEqual([])
    expect(API_AREAS.reduce((s, a) => s + a.count, 0)).toBe(ops.length)
    expect(fig('API operations')).toBe(ops.length)
    expect(figIn(API_FIGURES, 'operations')).toBe(ops.length)
    const lead = API_PARTS.flatMap((p) => p.blocks).find((b) => b.kind === 'text' && b.title === 'Nineteen areas')
    expect(lead?.kind === 'text' && lead.lead).toContain(ops.length.toLocaleString('en-US') + ' operations')
    const get = ops.filter((o) => o.method === 'get').length
    const post = ops.filter((o) => o.method === 'post').length
    expect(figIn(API_FIGURES, 'reads (GET)')).toBe(get)
    expect(figIn(API_FIGURES, 'creates and actions (POST)')).toBe(post)
    expect(figIn(API_FIGURES, 'changes and removals')).toBe(ops.length - get - post)
    const after = spec.slice(spec.indexOf('\n  schemas:') + '\n  schemas:'.length)
    const schemasBlock = after.slice(0, after.search(/\n {2}\w+:\s*\n/))
    expect(figIn(API_FIGURES, 'contract schemas')).toBe(count(/^ {4}\w[\w.-]*:\s*$/gm, schemasBlock))
  })
  it('counts the server and the web app', () => {
    expect(figIn(API_FIGURES, 'endpoint files')).toBe(readdirSync('server/CampusInsights.Api/Endpoints').length)
    const cs = files('server/CampusInsights.Api', /\.cs$/)
    const lines = (list: string[]) => list.reduce((n, f) => n + count(/\n/g, read(f)), 0)
    near(figIn(API_FIGURES, 'C# files'), cs.length, 'C# files')
    near(fig('lines of C#'), lines(cs), 'lines of C#')
    const tests = files('server/CampusInsights.Api.Tests', /\.cs$/).reduce((n, f) => n + count(/\[(?:Fact|Theory)/g, read(f)), 0)
    near(figIn(API_FIGURES, 'automated tests'), tests, '.NET tests')
    near(fig('automated .NET tests'), tests, '.NET tests')
    const ts = files('src', /\.tsx?$/).filter((f) => !/\.test\.tsx?$/.test(f) && !f.endsWith('schema.d.ts'))
    near(fig('lines of hand-written TypeScript'), lines(ts), 'lines of TypeScript')
    near(figIn(UX_FIGURES, 'React component files'), ts.filter((f) => f.endsWith('.tsx')).length, 'component files')
    near(figIn(UX_FIGURES, 'TypeScript modules'), ts.filter((f) => f.endsWith('.ts')).length, 'modules')
    near(figIn(UX_FIGURES, 'web test files'), files('src', /\.test\.tsx?$/).length, 'web test files')
    const screens = count(/= screen\(/g, read('src/app/screens.ts'))
    expect(fig('screens')).toBe(screens)
    expect(figIn(UX_FIGURES, 'screens')).toBe(screens)
    const features = readdirSync('src/features', { withFileTypes: true }).filter((e) => e.isDirectory()).length
    expect(fig('feature areas')).toBe(features)
    expect(figIn(UX_FIGURES, 'feature folders')).toBe(features)
    expect(figIn(UX_FIGURES, 'stylesheets')).toBe(readdirSync('src/styles').filter((n) => n.endsWith('.css')).length)
    expect(figIn(UX_FIGURES, 'owl poses')).toBe(readdirSync('src/assets/mascot').length)
    expect(figIn(UX_FIGURES, 'guard tests')).toBe(readdirSync('src/gates').length)
    const tested = API_PARTS.concat(DB_PARTS, UX_PARTS).flatMap((p) => p.blocks).flatMap((x) => (x.kind === 'stats' ? x.stats : []))
    const stat = (label: string) => floor(tested.find((s) => s.label === label)!.value)
    near(stat('.NET tests'), tests, '.NET tests')
    expect(stat('SQL fixtures')).toBe(readdirSync('db/fixtures').length)
    expect(stat('runbooks')).toBe(readdirSync('docs/runbooks').filter((n) => n !== 'README.md').length)
    expect(stat('fixture sections')).toBe(count(/^## \d/gm, read('docs/kpi-fixtures.md')))
  })
  it('describes every app and the access domains the code has', () => {
    expect(PLATFORM_APPS.rows.length).toBe(PRODUCT_IDS.length)
    expect(fig('apps')).toBe(PRODUCT_IDS.length)
    const domains = /CK_AppUser_Domain CHECK\(AccessDomainCode IN\(([^)]*)\)/.exec(schema)![1]!.split(',').length
    expect(fig('access domains')).toBe(domains)
    expect(figIn(API_FIGURES, 'access domains')).toBe(domains)
    for (const a of API_AREAS.filter((x) => /^Campus /.test(x.name))) expect(a.count, a.name).toBeGreaterThan(0)
  })
  it('has unique part ids and keeps every code snippet short enough to read', () => {
    for (const parts of [DB_PARTS, API_PARTS, UX_PARTS]) {
      expect(new Set(parts.map((p) => p.id)).size).toBe(parts.length)
      for (const p of parts) expect(p.blocks.length, p.id).toBeGreaterThan(0)
    }
    for (const p of [...DB_PARTS, ...API_PARTS, ...UX_PARTS]) for (const b of p.blocks) if (b.kind === 'code') expect(b.code.split('\n').length, b.title).toBeLessThanOrEqual(30)
  })
  it('serves the documentation to the page, and only to the page', () => {
    expect(read('vercel.json')).toContain('/swagger/:path*')
    expect(read('server/CampusInsights.Api/Services/Correlation.cs')).toContain('SAMEORIGIN')
    expect(read('pwa.config.ts')).toContain('swagger')
  })
})
