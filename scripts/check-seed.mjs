// Static checks of the synthetic seed against the scenario catalogue: `npm run db:seed:check`. No SQL Server is needed.
// It reads the property list from db/seed/01-synthetic-seed.sql and the catalogue table in docs/03_Canonical_Synthetic_Enterprise_and_Scenario_Catalogue.md
// and checks they agree: 16 properties, same codes, names, regions and beds, 11,000 beds in total, region totals, 9 campuses, 4 regions,
// academic years 2023-24 to 2027-28. The row counts the SQL generates (beds, leases, snapshots) are proven by db/02-verify.sql when you run it.
import { read, stripComments } from './db-sql.mjs'

const errors = []
const fail = (m) => errors.push(m)

const seed = stripComments(read('db/seed/01-synthetic-seed.sql'))
const catalogue = read('docs/03_Canonical_Synthetic_Enterprise_and_Scenario_Catalogue.md')

const marketRegion = new Map([...seed.matchAll(/\(N'([A-Z]+)',N'[^']+',N'(EAST|CENTRAL|SOUTH|WEST)'\)/g)].map((m) => [m[1], m[2]]))
const seedProps = [...seed.matchAll(/\(N'([A-Z]-\d{3})',N'([^']+)',N'([A-Z]+)',N'(CAM-[A-Z0-9]+)',N'[A-Z0-9_]+',N'[A-Z0-9_]+',N'[A-Z0-9_]+',N'[^']+',(\d+),/g)].map((m) => ({
  code: m[1], name: m[2], market: m[3], campus: m[4], beds: Number(m[5]), region: marketRegion.get(m[3]),
}))
const catProps = [...catalogue.matchAll(/^\| ([A-Z]-\d{3}) \| ([^|]+?) \| (East|Central|South|West) \|[^|]*\| ([\d,]+) \|/gm)].map((m) => ({
  code: m[1], name: m[2].trim(), region: m[3].toUpperCase(), beds: Number(m[4].replace(/,/g, '')),
}))

if (seedProps.length !== 16) fail(`seed lists ${seedProps.length} properties, expected 16`)
if (catProps.length !== 16) fail(`catalogue lists ${catProps.length} properties, expected 16`)
for (const c of catProps) {
  const s = seedProps.find((p) => p.code === c.code)
  if (!s) { fail(`catalogue property ${c.code} ${c.name} is not in the seed`); continue }
  if (s.name !== c.name) fail(`${c.code}: seed name "${s.name}" differs from catalogue "${c.name}"`)
  if (s.region !== c.region) fail(`${c.code}: seed region ${s.region} differs from catalogue ${c.region}`)
  if (s.beds !== c.beds) fail(`${c.code}: seed beds ${s.beds} differ from catalogue ${c.beds}`)
}
const total = seedProps.reduce((n, p) => n + p.beds, 0)
if (total !== 11000) fail(`seed bed total is ${total}, expected 11,000`)
const expectedRegions = { EAST: 2760, CENTRAL: 2820, SOUTH: 2460, WEST: 2960 }
for (const [region, beds] of Object.entries(expectedRegions)) {
  const sum = seedProps.filter((p) => p.region === region).reduce((n, p) => n + p.beds, 0)
  if (sum !== beds) fail(`${region} beds total ${sum}, expected ${beds}`)
}
const campuses = new Set([...seed.matchAll(/N'(CAM-[A-Z0-9]+)'/g)].map((m) => m[1]))
if (campuses.size !== 9) fail(`seed uses ${campuses.size} campus codes, expected 9 (${[...campuses].join(', ')})`)
for (const p of seedProps) if (!campuses.has(p.campus)) fail(`${p.code}: campus ${p.campus} is not defined`)
if (marketRegion.size !== 9) fail(`seed defines ${marketRegion.size} markets, expected 9`)
for (const y of ['2023-24', '2024-25', '2025-26', '2026-27', '2027-28']) if (!seed.includes(`N'${y}'`)) fail(`academic year ${y} is missing from the seed`)
const regions = [...seed.matchAll(/INSERT INTO dw\.DimRegion[\s\S]*?VALUES([\s\S]*?);/g)][0]?.[1] ?? ''
if ((regions.match(/N'(EAST|CENTRAL|SOUTH|WEST)'/g) ?? []).length !== 4) fail('seed does not define exactly the four regions')

if (errors.length) {
  console.error(`db:seed:check failed (${errors.length}):\n${errors.join('\n')}`)
  process.exit(1)
}
console.log(`db:seed:check passed: ${seedProps.length} properties, ${total} beds, regions ${Object.entries(expectedRegions).map(([r, b]) => `${r} ${b}`).join(' / ')}, ${campuses.size} campuses.`)
