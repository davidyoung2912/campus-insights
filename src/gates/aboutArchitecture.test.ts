import { readFileSync, readdirSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { API_AREAS, API_FIGURES, API_PARTS, DB_FIGURES, DB_PARTS, ERDS, OVERVIEW_FIGURES, PLATFORM_APPS, TABLES_BY_SCHEMA, UX_FIGURES, UX_PARTS } from '../features/about/domain/architecture'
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

/** The number in a stated figure such as "360+" or "1,200+". */
const floor = (v: string): number => Number(v.replace(/[^0-9]/g, ''))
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
  it('never states more than the schema holds', () => {
    expect(count(/REFERENCES\s+\w+\.\w+\s*\(/g, schema)).toBeGreaterThanOrEqual(fig('foreign keys'))
    expect(count(/\bUNIQUE\b/g, schema)).toBeGreaterThanOrEqual(figIn(DB_FIGURES, 'unique constraints'))
    expect(count(/\bCHECK\s*\(/g, schema)).toBeGreaterThanOrEqual(figIn(DB_FIGURES, 'CHECK constraints'))
    expect(count(/\bDEFAULT\b/g, schema)).toBeGreaterThanOrEqual(figIn(DB_FIGURES, 'DEFAULT constraints'))
    expect(count(/CREATE (?:UNIQUE )?(?:NONCLUSTERED )?INDEX/gi, schema)).toBeGreaterThanOrEqual(figIn(DB_FIGURES, 'explicit indexes'))
    expect(figIn(DB_FIGURES, 'tables')).toBe(t.length)
    expect(figIn(DB_FIGURES, 'seed scripts')).toBe(readdirSync('db/seed').length)
    expect(count(/CREATE (?:OR ALTER )?FUNCTION/gi, schema)).toBeGreaterThanOrEqual(46)
    expect(count(/CREATE (?:OR ALTER )?VIEW/gi, schema)).toBe(6)
    expect(count(/CREATE (?:OR ALTER )?TRIGGER/gi, schema)).toBe(3)
    expect(t.filter((x) => /\bPublicId\b/.test(x.body)).length).toBeGreaterThanOrEqual(figIn(DB_FIGURES, 'tables with a public GUID'))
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
    expect(ops.length).toBeGreaterThanOrEqual(fig('API operations'))
    const get = ops.filter((o) => o.method === 'get').length
    expect(get).toBeGreaterThanOrEqual(figIn(API_FIGURES, 'reads (GET)'))
    expect(ops.filter((o) => o.method === 'post').length).toBeGreaterThanOrEqual(figIn(API_FIGURES, 'creates and actions (POST)'))
    expect(ops.length - get - ops.filter((o) => o.method === 'post').length).toBeGreaterThanOrEqual(figIn(API_FIGURES, 'changes and removals'))
    expect(ops.length).toBeGreaterThanOrEqual(figIn(API_FIGURES, 'operations'))
    const schemasBlock = spec.slice(spec.indexOf('\n  schemas:'))
    expect(count(/^ {4}\w[\w.-]*:\s*$/gm, schemasBlock)).toBeGreaterThanOrEqual(figIn(API_FIGURES, 'contract schemas'))
  })
  it('counts the server and the web app', () => {
    expect(readdirSync('server/CampusInsights.Api/Endpoints').length).toBeGreaterThanOrEqual(figIn(API_FIGURES, 'endpoint files'))
    const cs = files('server/CampusInsights.Api', /\.cs$/)
    expect(cs.length).toBeGreaterThanOrEqual(figIn(API_FIGURES, 'C# files'))
    expect(cs.reduce((n, f) => n + read(f).split('\n').length, 0)).toBeGreaterThanOrEqual(fig('lines of C#') )
    const tests = files('server/CampusInsights.Api.Tests', /\.cs$/).reduce((n, f) => n + count(/\[(?:Fact|Theory)/g, read(f)), 0)
    expect(tests).toBeGreaterThanOrEqual(figIn(API_FIGURES, 'automated tests'))
    expect(tests).toBeGreaterThanOrEqual(fig('automated .NET tests'))
    const ts = files('src', /\.tsx?$/).filter((f) => !/\.test\.tsx?$/.test(f) && !f.endsWith('schema.d.ts'))
    expect(ts.reduce((n, f) => n + read(f).split('\n').length, 0)).toBeGreaterThanOrEqual(fig('lines of hand-written TypeScript'))
    expect(ts.filter((f) => f.endsWith('.tsx')).length).toBeGreaterThanOrEqual(figIn(UX_FIGURES, 'React components'))
    expect(ts.filter((f) => f.endsWith('.ts')).length).toBeGreaterThanOrEqual(figIn(UX_FIGURES, 'TypeScript modules'))
    expect(count(/= screen\(/g, read('src/app/screens.ts'))).toBeGreaterThanOrEqual(fig('screens'))
    expect(readdirSync('src/features', { withFileTypes: true }).filter((e) => e.isDirectory()).length).toBeGreaterThanOrEqual(fig('feature areas'))
    expect(readdirSync('src/styles').filter((n) => n.endsWith('.css')).length).toBe(figIn(UX_FIGURES, 'stylesheets'))
    expect(readdirSync('src/assets/mascot').length).toBe(18)
    expect(files('src', /\.test\.tsx?$/).length).toBeGreaterThanOrEqual(figIn(UX_FIGURES, 'web test files'))
    expect(readdirSync('src/gates').length).toBeGreaterThanOrEqual(figIn(UX_FIGURES, 'guard tests'))
    expect(readdirSync('db/fixtures').length).toBeGreaterThanOrEqual(17)
    expect(readdirSync('docs/runbooks').filter((n) => n !== 'README.md').length).toBeGreaterThanOrEqual(13)
    expect(count(/^## /gm, read('docs/kpi-fixtures.md'))).toBeGreaterThanOrEqual(90)
  })
  it('describes the six apps and the nine access domains the code has', () => {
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
