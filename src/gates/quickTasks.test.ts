import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { MAX_TASKS, MY_PROPERTY, PAGE_TASKS, ROLE_TASKS } from '../features/home/logic/quickTasks'

/**
 * Quick task guard (docs/home-and-alerts-plan.md, H1): every default is a seeded role's, goes to a real route or a tool listed for that role, and is allowed by the seeded grants.
 */
const read = (path: string) => readFileSync(path, 'utf8')
const routes = new Set([...read('src/app/App.tsx').matchAll(/path="([^"*]+)"/g)].map((m) => `/${m[1]}`))
const seed = read('db/seed/01-synthetic-seed.sql')
const added = read('db/seed/02-collaboration.sql')
const reviews = read('db/seed/05-supply-utilities.sql')
const grantBlock = seed.slice(seed.indexOf('INSERT INTO app.RolePermission'), seed.indexOf('INSERT INTO app.AppUser')) + added.slice(added.indexOf('INSERT INTO app.RolePermission'), added.indexOf('INSERT INTO app.ActionDetail'))
  + reviews.slice(reviews.indexOf('INSERT INTO app.RolePermission'), reviews.indexOf('The risk persona'))
  + ['68-v2-screening', '84-v3-deals', '98-v4-conduct', '99-v4-accommodations', '103-v4-controls', '123-v7-season'].map((f) => read(`db/seed/${f}.sql`)).join('\n')
const quoted = (text: string) => [...text.matchAll(/N'([^']+)'/g)].map((m) => m[1]!)
const grants = new Map<string, Set<string>>()
for (const [, one, many, permissions, single] of grantBlock.matchAll(/r\.RoleCode(?:=N'(\w+)'| IN\(([^)]*)\)) AND p\.PermissionCode(?: IN\(([^)]*)\)|=(N'[A-Z.]+'))/g)) {
  for (const role of one ? [one] : quoted(many!)) {
    const held = grants.get(role) ?? new Set<string>()
    quoted(permissions ?? single!).forEach((p) => held.add(p))
    grants.set(role, held)
  }
}
// Seed 127 writes its grant the other way round (permission, then roles), so it is read on its own.
for (const [, permission, roles] of read('db/seed/127-datascope-access.sql').matchAll(/p\.PermissionCode=N'(DATASCOPE\.USE)' AND r\.RoleCode IN\(([^)]*)\)/g)) {
  for (const role of quoted(roles!)) grants.get(role)?.add(permission!)
}
const toolPersonas = new Map([...read('server/CampusInsights.Api/Domain/ToolCatalog.cs').matchAll(/T\("([\w-]+)",[^\n]*\n\s*\[[^\]]*\],\s*\n\s*\[([^\]]*)\],/g)].map((m) => [m[1]!, [...m[2]!.matchAll(/"(\w+)"/g)].map((p) => p[1]!)]))
const defaults = Object.entries(ROLE_TASKS).flatMap(([role, codes]) => codes.map((code) => ({ role, code })))

describe('quick task defaults', () => {
  it('covers every seeded role and no other', () => {
    expect(Object.keys(ROLE_TASKS).sort()).toEqual([...grants.keys()].sort())
    expect(Object.values(ROLE_TASKS).filter((l) => l.length > MAX_TASKS)).toEqual([])
  })
  it('goes only to real routes', () => {
    expect(PAGE_TASKS.filter((t) => !routes.has(t.to.split('?')[0]!.replace(/^\/reviews\/[a-z]+$/, '/reviews/:reviewCode'))).map((t) => t.code)).toEqual([])
  })
  it('names only pages and tools the role may use', () => {
    const wrong = defaults.filter(({ role, code }) => {
      if (code.startsWith('tool:')) return !toolPersonas.get(code.slice(5))?.includes(role)
      const needed = code === MY_PROPERTY ? ['PORTFOLIO.READ', 'LEASING.READ'] : PAGE_TASKS.find((t) => t.code === code)?.permissions
      return !needed || needed.some((p) => !grants.get(role)?.has(p))
    })
    expect(wrong).toEqual([])
  })
})
