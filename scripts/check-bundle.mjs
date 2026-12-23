// Bundle budget. Run after `npm run build`: `npm run bundle:check`. No browser needed.
// The first load is everything index.html pulls in before any screen: the entry script and its preloaded chunks. Screens load later, one chunk each.
// Budgets are in gzip bytes. They start generous for the Phase 0 scaffold and are tightened with real numbers in Phase 6b (performance budgets).
import { readFileSync, readdirSync } from 'node:fs'
import { gzipSync } from 'node:zlib'
import { join } from 'node:path'

const dist = 'dist'
const KB = 1024
const FIRST_LOAD_MAX = 250 * KB
const SCREEN_MAX = 60 * KB

const gz = (file) => gzipSync(readFileSync(file)).length
const html = readFileSync(join(dist, 'index.html'), 'utf8')
const first = [...html.matchAll(/(?:src|href)="\/?(assets\/[^"]+\.js)"/g)].map((m) => m[1])
const firstSet = new Set(first)
const firstLoad = first.reduce((sum, f) => sum + gz(join(dist, f)), 0)

const assets = readdirSync(join(dist, 'assets')).filter((f) => f.endsWith('.js'))
const screens = assets.map((f) => ({ f, size: gz(join(dist, 'assets', f)) })).filter((a) => !firstSet.has(`assets/${a.f}`))
const biggest = screens.reduce((a, b) => (b.size > a.size ? b : a), { f: '', size: 0 })

const problems = []
if (firstLoad > FIRST_LOAD_MAX) problems.push(`first load is ${(firstLoad / KB).toFixed(1)} kB gzip, budget ${FIRST_LOAD_MAX / KB} kB (${first.join(', ')})`)
for (const s of screens.filter((a) => a.size > SCREEN_MAX).sort((a, b) => b.size - a.size)) problems.push(`${s.f} is ${(s.size / KB).toFixed(1)} kB gzip, budget ${SCREEN_MAX / KB} kB for one screen chunk`)

console.log(`first load ${(firstLoad / KB).toFixed(1)} kB gzip of ${FIRST_LOAD_MAX / KB}; largest screen chunk ${biggest.f || '(none)'} ${(biggest.size / KB).toFixed(1)} kB of ${SCREEN_MAX / KB}`)
if (problems.length) {
  console.error(problems.join('\n'))
  process.exit(1)
}
