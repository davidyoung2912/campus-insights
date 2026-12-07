// Static contract check: the OpenAPI file and the endpoint code agree, ids are GUIDs, bearer security is declared.
// An operation marked `x-status: planned` in the spec may have no endpoint yet; any other operation must.
import { readFileSync, readdirSync } from 'node:fs'
import { join } from 'node:path'

const specText = readFileSync('docs/CampusInsights_API_OpenAPI_3.1.yaml', 'utf8').replace(/\r\n/g, '\n')
const norm = (p) => p.replace(/^\/api\/v1/, '').replace(/\{[A-Za-z]+(?::[a-z]+)?\}/g, '{p}')
const errors = []

// Spec operations: path + method, with the planned flag.
const spec = new Map()
let path = null
let method = null
for (const line of specText.split('\n')) {
  const p = /^ {2}(\/\S*):\s*$/.exec(line)
  if (p) { path = p[1]; method = null; continue }
  if (/^\S/.test(line)) { path = null; continue }
  const m = /^ {4}(get|post|put|patch|delete):\s*$/.exec(line)
  if (m && path) { method = m[1].toUpperCase(); spec.set(`${method} ${norm(path)}`, { planned: false, raw: path }); continue }
  if (path && method && /^ {6}x-status: planned\s*$/.test(line)) spec.get(`${method} ${norm(path)}`).planned = true
  if (path && method && /^ {6}x-status:/.test(line) && !/planned/.test(line)) errors.push(`${method} ${path}: unknown x-status`)
}

// Implemented operations: every Map* call, with MapGroup prefixes resolved per file.
const dir = 'server/CampusInsights.Api/Endpoints'
const impl = new Map()
for (const f of readdirSync(dir).filter((x) => x.endsWith('.cs'))) {
  const src = readFileSync(join(dir, f), 'utf8')
  const prefix = /(\w+)\s*=\s*v1\.MapGroup\("([^"]*)"\)/.exec(src)
  for (const m of src.matchAll(/(\w+)\.Map(Get|Post|Put|Patch|Delete)\(\s*"([^"]*)"/g)) {
    const full = prefix && m[1] === prefix[1] ? prefix[2] + m[3] : m[3]
    impl.set(`${m[2].toUpperCase()} ${norm(full)}`, f)
    if (/\{\w*[iI]d\}/.test(m[3])) errors.push(`${f}: ${m[3]} has an id parameter without :guid`)
  }
}

for (const [k, v] of spec) {
  if (!impl.has(k) && !v.planned) errors.push(`${k} is in the spec but has no endpoint (build it or mark it x-status: planned)`)
  if (impl.has(k) && v.planned) errors.push(`${k} is built but still marked planned`)
}
for (const k of impl.keys()) if (!spec.has(k)) errors.push(`${k} has an endpoint (${impl.get(k)}) but no spec entry`)

if (!/securitySchemes:\s*\n\s+\w+:\s*\n\s+type: http\s*\n\s+scheme: bearer/.test(specText)) errors.push('bearer security scheme is not declared')
for (const m of specText.matchAll(/^ {2}(\/\S*\{(\w*[iI]d)\}\S*):/gm)) {
  const block = specText.slice(m.index, m.index + 3000).split(/\n {2}\/\S/)[0]
  if (new RegExp(`name: ${m[2]}\\b[\\s\\S]{0,200}?type: integer`).test(block)) errors.push(`${m[1]}: ${m[2]} is numeric`)
}

if (errors.length) { console.error('api:check failed:\n- ' + errors.join('\n- ')); process.exit(1) }
const planned = [...spec.values()].filter((v) => v.planned).length
console.log(`api:check passed: ${spec.size} operations (${planned} planned, ${spec.size - planned} built).`)
