/** What the tool gates read, found by folder so a new catalogue part or seed file is never left out of a hand list. For gates only (node). */
import { readdirSync, readFileSync } from 'node:fs'

const read = (path: string) => readFileSync(path, 'utf8')
const folder = (dir: string, end: string) => readdirSync(dir).filter((f) => f.endsWith(end)).sort().map((f) => read(`${dir}/${f}`))

const DOMAIN = 'server/CampusInsights.Api/Domain'

/** The tool catalogue: the main file, then any part of it under Domain/Tools. */
export function toolCatalogueText(): string {
  const parts = readdirSync(DOMAIN).includes('Tools') ? folder(`${DOMAIN}/Tools`, '.cs') : []
  return [read(`${DOMAIN}/ToolCatalog.cs`), ...parts].join('\n')
}

const quoted = (text: string) => [...text.matchAll(/N'([^']+)'/g)].map((m) => m[1]!)

/** Role to permissions, as every seed file grants them, whichever way round the WHERE is written. */
export function seededGrants(): Map<string, Set<string>> {
  const seed = folder('db/seed', '.sql').join('\n')
  const grants = new Map<string, Set<string>>()
  const add = (roles: string[], permissions: string[]) => {
    for (const role of roles) {
      const held = grants.get(role) ?? new Set<string>()
      permissions.forEach((p) => held.add(p))
      grants.set(role, held)
    }
  }
  for (const [, one, many, permissions, single] of seed.matchAll(/r\.RoleCode(?:=N'(\w+)'| IN\(([^)]*)\)) AND p\.PermissionCode(?: IN\(([^)]*)\)|=(N'[A-Z.]+'))/g)) add(one ? [one] : quoted(many!), quoted(permissions ?? single!))
  for (const [, permission, roles] of seed.matchAll(/p\.PermissionCode=N'([A-Z.]+)' AND r\.RoleCode IN\(([^)]*)\)/g)) add(quoted(roles!), [permission!])
  return grants
}
