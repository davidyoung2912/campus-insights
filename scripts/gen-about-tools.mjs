// Writes the tool lists the About "Tools" pages show, read from the server catalogues and the drawer's own registry, so the pages cannot claim a tool that is not there.
// `node scripts/gen-about-tools.mjs` writes; `--check` fails when the files are stale (src/gates/aboutTools.test.ts runs it).
import { readFileSync, writeFileSync } from 'node:fs'

const DOMAIN = 'server/CampusInsights.Api/Domain'
const OUT = 'src/features/about/domain/tools'
const read = (path) => readFileSync(path, 'utf8').replace(/\r\n/g, '\n')
const text = (s) => s.replace(/\\(.)/g, '$1')

// Builders that start a catalogue entry: an optional permission, then code, title and summary.
const ENTRY = /(?<![\w.])(?:T|F|D|V|M|K|L|H|A|Spec)\(\s*(?:[\w.?]+,\s*)?"([a-z0-9-]+)",\s*"((?:[^"\\]|\\.)*)",\s*"((?:[^"\\]|\\.)*)"/g
const entries = (source) => [...source.matchAll(ENTRY)].map((m) => [m[1], text(m[2]), text(m[3])])

/** The named lists of one catalogue file: { Visitor: [...], All: [...] }. */
function lists(file) {
  const parts = read(`${DOMAIN}/${file}`).split(/(?:public|private) static readonly (?:IReadOnlyList<ToolSpec>|ToolSpec\[\]) (\w+)\s*=/)
  return Object.fromEntries(parts.flatMap((p, i) => (i % 2 ? [[p, entries(parts[i + 1])]] : [])))
}

const insights = [
  ['Leasing, pricing, finance and operations', 'ToolCatalog.cs'],
  ['Home, performance and property pages', 'Tools/InsightToolSpecs.cs'],
  ['Operations, commercial, resident, legal and data desks', 'Tools/OfficeToolSpecs.cs'],
  ['The record in view', 'Tools/RecordToolSpecs.cs'],
  ['Leasing, residents and market reviews', 'Tools/ReviewToolSpecs.cs'],
  ['Money reviews', 'Tools/MoneyToolSpecs.cs'],
  ['Buildings, people and risk reviews', 'Tools/SiteToolSpecs.cs'],
  ['Engines, planners and findings', 'Tools/EngineToolSpecs.cs'],
  ['The Work tab', 'Tools/WorkToolSpecs.cs'],
  ['The Me pages, governance and Mycroft', 'Tools/MeToolSpecs.cs'],
].map(([title, file]) => [title, lists(file).All])

const appLists = (file, name) => lists(file)[name]
const monthly = insights[0][1].filter(([code]) => code === 'monthly-cost')
const visitor = appLists('Tools/LeasingToolSpecs.cs', 'Public')
const signedIn = appLists('Tools/LeasingToolSpecs.cs', 'SignedIn')

const apps = {
  living: [
    ['For residents', appLists('Tools/LivingToolSpecs.cs', 'All')],
    ['For roommates', appLists('Tools/TeamToolSpecs.cs', 'Household')],
    ['For the community team', appLists('Tools/TeamToolSpecs.cs', 'Team')],
  ],
  family: [['For families and guarantors', appLists('Tools/FamilyToolSpecs.cs', 'All')]],
  leasing: [
    ['For visitors, before signing in', [...monthly, ...visitor]],
    ['For applicants and their families', signedIn],
    ['For the leasing team', appLists('Tools/LeasingTeamToolSpecs.cs', 'All')],
  ],
}

// The drawer's own instruments, which run in the browser.
const model = read('src/shared/tools/toolModel.ts')
const registry = model.slice(model.indexOf('export const PAGE_TOOLS'), model.indexOf('/** What the page has that'))
const PAGE = /(?:\{ code: '([\w-]+)', title: '((?:[^'\\]|\\.)*)', summary: '((?:[^'\\]|\\.)*)'|(?:following\('([\w-]+)', '\w+'|reading\('([\w-]+)'), '((?:[^'\\]|\\.)*)', '((?:[^'\\]|\\.)*)'\))/g
const page = [...registry.matchAll(PAGE)].map((m) => (m[1] ? [m[1], text(m[2]), text(m[3])] : [m[4] ?? m[5], text(m[6]), text(m[7])]))
const appCodes = [...model.match(/APP_TOOL_CODES[^=]*=\s*\[([^\]]*)\]/)[1].matchAll(/'([\w-]+)'/g)].map((m) => m[1])
const everyday = appCodes.map((code) => page.find((t) => t[0] === code))
// A list tool shows only where a page reports rows (useReportRows), and no app outside Insights reports ticked rows. So an app without such a list has these three alone.
const ANYWHERE = ['calc', 'dates', 'one-pager']
const anywhere = everyday.filter((t) => ANYWHERE.includes(t[0]))
const onLists = everyday.filter((t) => t[0] !== 'ticked-rows')
const WITH_LISTS = 'Everyday, and on your lists'

const shelves = (rows) => rows.map(([title, tools]) => {
  if (!tools?.length) throw new Error(`No tools read for "${title}"`)
  return { title, tools }
})
const catalogues = {
  insights: shelves([['On any page, in the browser', page], ...insights]),
  ...Object.fromEntries(Object.entries(apps).map(([id, rows]) => [id, shelves([...rows, id === 'leasing' ? ['Everyday, on any page', anywhere] : [WITH_LISTS, onLists]])])),
}
for (const id of ['crew', 'connect']) catalogues[id] = shelves([[WITH_LISTS, onLists]])
for (const id of ['capital', 'projects', 'talent', 'marketplace', 'safety']) catalogues[id] = shelves([['Everyday, on any page', anywhere]])

const codes = (rows) => new Set(rows.flatMap((s) => s.tools.map((t) => t[0])))
const counts = Object.fromEntries(Object.entries(catalogues).map(([id, rows]) => [id, codes(rows).size]))
const total = new Set(Object.values(catalogues).flatMap((rows) => [...codes(rows)])).size

const HEAD = '// Written by scripts/gen-about-tools.mjs. Do not edit.\n'
const names = Object.keys(catalogues)
const distinct = [...new Set(names.map((id) => catalogues[id]))]
const catalogueFile = `${HEAD}import type { ProductId } from '../../../../shared/product/product'

export type ToolRow = readonly [code: string, title: string, summary: string]
export interface Shelf { title: string; tools: readonly ToolRow[] }

${distinct.map((rows, i) => `const C${i}: readonly Shelf[] = [\n${rows.map((s) => `  { title: ${JSON.stringify(s.title)}, tools: [\n${s.tools.map((t) => `    ${JSON.stringify(t)},`).join('\n')}\n  ] },`).join('\n')}\n]`).join('\n')}

export const TOOL_CATALOGUES: Readonly<Record<ProductId, readonly Shelf[]>> = {
${names.map((id) => `  ${id}: C${distinct.indexOf(catalogues[id])},`).join('\n')}
}
`
const countsFile = `${HEAD}import type { ProductId } from '../../../../shared/product/product'

/** Different tools each app's drawer can offer, across all the people who use it. */
export const TOOL_COUNTS: Readonly<Record<ProductId, number>> = ${JSON.stringify(counts)}
/** Different tools across the whole suite (a tool two apps share counts once). */
export const TOOL_TOTAL = ${total}
`

let stale = false
for (const [name, body] of [['catalogue.gen.ts', catalogueFile], ['counts.gen.ts', countsFile]]) {
  const path = `${OUT}/${name}`
  if (!process.argv.includes('--check')) writeFileSync(path, body)
  else if (read(path) !== body) { console.error(`${path} is stale: run node scripts/gen-about-tools.mjs`); stale = true }
}
if (stale) process.exit(1)
console.log(JSON.stringify({ counts, total }))
