#!/usr/bin/env node
// Load test for the Campus Insights API: a fixed set of read endpoints, run at a fixed concurrency for a fixed time, with p50, p95 and p99 per route
// against the p95 budget in the architecture spec (section 6: common dashboard queries p95 <= 2 seconds under expected demo load).
//
// Usage: node scripts/load-test.mjs [--profile insights|living] [--base https://localhost:7143] [--user demo.coo] [--seconds 30] [--concurrency 8] [--budget-ms 2000] [--allow-remote]
// The password is read from the LOAD_TEST_PASSWORD environment variable, never an argument (arguments show in process lists). Reads only: no write endpoint is called.
// It refuses a base URL that is not local unless --allow-remote is given, because this is a demonstration against synthetic data on your own machine.
import { isLocalUrl, judge, summarise } from './lib/stats.mjs'

const args = Object.fromEntries(process.argv.slice(2).reduce((acc, a, i, all) => (a.startsWith('--') ? [...acc, [a.slice(2), all[i + 1] && !all[i + 1].startsWith('--') ? all[i + 1] : 'true']] : acc), []))
const base = (args.base ?? 'https://localhost:7143').replace(/\/$/, '')
// --profile living reads the resident endpoints as a demonstration resident instead of the staff dashboards.
const profile = args.profile ?? 'insights'
const user = args.user ?? (profile === 'living' ? 'demo.living.daily' : 'demo.coo')
const seconds = Number(args.seconds ?? 30)
const concurrency = Number(args.concurrency ?? 8)
const budget = Number(args['budget-ms'] ?? 2000)
const password = process.env.LOAD_TEST_PASSWORD

const fail = (m) => { console.error(`load-test: ${m}`); process.exit(2) }
if (profile !== 'insights' && profile !== 'living') fail('--profile is insights or living.')
if (!password) fail('set LOAD_TEST_PASSWORD to the demo password (see docs/demo-accounts.md).')
if (!isLocalUrl(base) && args['allow-remote'] !== 'true') fail(`${base} is not local. Pass --allow-remote only for a system you own and are allowed to test.`)
if (!(seconds > 0 && seconds <= 600) || !(concurrency >= 1 && concurrency <= 64)) fail('--seconds must be 1 to 600 and --concurrency 1 to 64.')
// A local development server uses a self-signed certificate.
if (isLocalUrl(base)) process.env.NODE_TLS_REJECT_UNAUTHORIZED = '0'

const asOf = args['as-of'] ?? new Date().toISOString().slice(0, 10)
const LIVING_ROUTES = [
  '/api/v1/living/me', '/api/v1/living/touchpoints', '/api/v1/living/touchpoints/summary', '/api/v1/living/balance', '/api/v1/living/requests',
  '/api/v1/living/packages', '/api/v1/living/guests', '/api/v1/living/amenities', '/api/v1/living/community/events', '/api/v1/living/household',
]
const INSIGHTS_ROUTES = [
  '/api/v1/dashboards/executive', '/api/v1/dashboards/operations', '/api/v1/dashboards/leasing', '/api/v1/dashboards/regional', '/api/v1/dashboards/finance',
  '/api/v1/analytics/occupancy/summary', '/api/v1/analytics/occupancy/trend', '/api/v1/analytics/leasing/pace', '/api/v1/analytics/finance/noi',
  '/api/v1/forecasts/baselines/occupancy', '/api/v1/exceptions?pageSize=25',
].map((p) => `${p}${p.includes('?') ? '&' : '?'}asOfDate=${asOf}`)
const ROUTES = profile === 'living' ? LIVING_ROUTES : INSIGHTS_ROUTES

const login = await fetch(`${base}/api/v1/auth/login`, { method: 'POST', headers: { 'content-type': 'application/json' }, body: JSON.stringify({ identifier: user, password }) }).catch((e) => fail(`could not reach ${base}: ${e.message}`))
if (!login.ok) fail(`sign-in as ${user} returned ${login.status}.`)
const token = (await login.json()).data.accessToken

const samples = new Map(ROUTES.map((r) => [r, []]))
const stopAt = Date.now() + seconds * 1000
let next = 0
async function worker() {
  while (Date.now() < stopAt) {
    const route = ROUTES[next++ % ROUTES.length]
    const t0 = performance.now()
    let ok = false
    try {
      const r = await fetch(`${base}${route}`, { headers: { authorization: `Bearer ${token}` } })
      await r.arrayBuffer()
      // 200 is success. 403 means the persona may not read this route: it is skipped from the verdict, not counted as a failure.
      ok = r.ok
      if (r.status === 403) { samples.get(route).skipped = true; continue }
    } catch { ok = false }
    samples.get(route).push({ ms: performance.now() - t0, ok })
  }
}
console.log(`load-test: ${user} on ${base}, ${concurrency} workers for ${seconds} s, p95 budget ${budget} ms`)
await Promise.all(Array.from({ length: concurrency }, worker))

let failed = 0
const rows = []
for (const [route, s] of samples) {
  if (s.skipped && s.length === 0) { rows.push({ route: route.split('?')[0], note: 'skipped (not permitted for this persona)' }); continue }
  const sum = summarise(s)
  const verdict = judge(sum, budget)
  if (!verdict.pass) failed++
  rows.push({ route: route.split('?')[0], requests: sum.requests, errors: sum.errors, 'p50 ms': Math.round(sum.p50 ?? 0), 'p95 ms': Math.round(sum.p95 ?? 0), 'p99 ms': Math.round(sum.p99 ?? 0), 'max ms': Math.round(sum.max ?? 0), result: verdict.pass ? 'PASS' : `FAIL: ${verdict.reason}` })
}
console.table(rows)
console.log(failed === 0 ? 'load-test: PASS' : `load-test: FAIL (${failed} route${failed === 1 ? '' : 's'} over budget or failing)`)
process.exit(failed === 0 ? 0 : 1)
