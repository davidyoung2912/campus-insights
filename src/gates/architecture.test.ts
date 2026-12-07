// Guard: the layering and storage rules in CLAUDE.md, checked over the whole front-end source.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join, relative, sep } from 'node:path'
import { describe, expect, it } from 'vitest'

const SRC = 'src'

function walk(dir: string): string[] {
  return readdirSync(dir).flatMap((name) => {
    const path = join(dir, name)
    return statSync(path).isDirectory() ? walk(path) : [path]
  })
}

const rel = (f: string) => relative(SRC, f).split(sep).join('/')
const code = walk(SRC).filter((f) => /\.(ts|tsx)$/.test(f) && !f.endsWith('.d.ts') && !f.includes(`${sep}gates${sep}`))
const production = code.filter((f) => !/\.test\.tsx?$/.test(f))
const read = (f: string) => readFileSync(f, 'utf8')
const importsOf = (f: string) => [...read(f).matchAll(/(?:from|import)\s*\(?\s*['"]([^'"]+)['"]/g)].map((m) => m[1])

/** The folder a relative import resolves into, as a path under src (or null for a package import). */
function target(file: string, spec: string): string | null {
  if (!spec.startsWith('.')) return null
  return relative(SRC, join(file, '..', spec)).split(sep).join('/')
}

describe('browser storage', () => {
  it('is reached only through shared/data/deviceStorage', () => {
    const offenders = production.filter((f) => rel(f) !== 'shared/data/deviceStorage.ts' && /\b(localStorage|sessionStorage|indexedDB|caches)\b/.test(read(f).replace(/\/\*[\s\S]*?\*\/|\/\/.*$/gm, '')))
    expect(offenders.map(rel)).toEqual([])
  })
})

describe('layers', () => {
  it('shared and domain import neither a feature nor the app', () => {
    const offenders = production.filter((f) => /^(shared|domain)\//.test(rel(f))).flatMap((f) => importsOf(f).map((s) => [rel(f), target(f, s)] as const)).filter(([, t]) => t && /^(features|app)(\/|$)/.test(t))
    expect(offenders).toEqual([])
  })

  it('features do not import the app, and do not import each other', () => {
    const offenders = production.filter((f) => rel(f).startsWith('features/')).flatMap((f) => {
      const own = rel(f).split('/')[1]
      return importsOf(f).map((s) => [rel(f), target(f, s)] as const).filter(([, t]) => t && (/^app(\/|$)/.test(t) || (t.startsWith('features/') && t.split('/')[1] !== own)))
    })
    expect(offenders).toEqual([])
  })

  it('framework-free modules (logic, domain, pure shared files) do not import React', () => {
    const pure = production.filter((f) => /\/(logic|domain)\//.test(`/${rel(f)}`) || /^shared\/(design|context)\//.test(rel(f)) || /^shared\/api\/(errors|queryKeys|types|http)\.ts$/.test(rel(f)) || /^shared\/auth\/(signIn|demoAccounts|provider)\.ts$/.test(rel(f)) || /^shared\/settings\/settings\.ts$/.test(rel(f)) || /^app\/routes\//.test(rel(f)))
    expect(pure.length).toBeGreaterThan(5)
    expect(pure.filter((f) => importsOf(f).some((s) => s === 'react' || s.startsWith('react-dom') || s === 'react-router'))).toEqual([])
  })
})

describe('thin client', () => {
  it('has no in-browser mock API or data store', () => {
    const offenders = production.filter((f) => /\b(msw|setupWorker|mockServiceWorker|dexie|idb-keyval)\b/.test(read(f)))
    expect(offenders.map(rel)).toEqual([])
  })
})

describe('file names', () => {
  it('no two files differ only by case or extension (a case-insensitive disk or dev server resolves the wrong one: Mascot.tsx vs mascot.ts)', () => {
    const seen = new Map<string, string>()
    const clashes: string[] = []
    for (const f of code) {
      const key = rel(f).toLowerCase().replace(/\.(tsx?|css)$/, '')
      const other = seen.get(key)
      if (other) clashes.push(`${other} and ${rel(f)}`)
      else seen.set(key, rel(f))
    }
    expect(clashes).toEqual([])
  })
})
