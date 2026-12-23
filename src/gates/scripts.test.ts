// Guard: the load test statistics and the secret scan patterns behave as documented. The scripts are plain Node modules under scripts/, imported by path so the tests need no types for them.
import { readdirSync, readFileSync } from 'node:fs'
import { join } from 'node:path'
import { describe, expect, it } from 'vitest'

interface Stats {
  percentile: (v: number[], p: number) => number | null
  summarise: (s: { ms: number; ok: boolean }[]) => { requests: number; errors: number; p50: number | null; p95: number | null; p99: number | null; max: number | null }
  judge: (s: ReturnType<Stats['summarise']>, budget: number, maxErrorRate?: number) => { pass: boolean; reason: string }
  isLocalUrl: (u: string) => boolean
}
interface Secrets {
  scanText: (t: string) => { line: number; id: string }[]
}
const load = async <T>(path: string): Promise<T> => (await import(/* @vite-ignore */ path)) as T
const stats = () => load<Stats>('../../scripts/lib/stats.mjs')
const secrets = () => load<Secrets>('../../scripts/lib/secretPatterns.mjs')

describe('load test statistics', () => {
  it('uses the nearest-rank percentile', async () => {
    const { percentile } = await stats()
    const hundred = Array.from({ length: 100 }, (_, i) => i + 1)
    expect(percentile(hundred, 50)).toBe(50)
    expect(percentile(hundred, 95)).toBe(95)
    expect(percentile(hundred, 99)).toBe(99)
    expect(percentile(hundred, 100)).toBe(100)
    expect(percentile([7], 95)).toBe(7)
    expect(percentile([], 95)).toBeNull()
    expect(percentile([5, 1, 3], 50)).toBe(3)
  })

  it('summarises counts, errors and the slowest request', async () => {
    const { summarise } = await stats()
    const s = summarise([{ ms: 10, ok: true }, { ms: 20, ok: true }, { ms: 30, ok: false }, { ms: 40, ok: true }])
    expect(s.requests).toBe(4)
    expect(s.errors).toBe(1)
    expect(s.p50).toBe(20)
    expect(s.max).toBe(40)
  })

  it('fails a route over its p95 budget, with any error, or with no requests', async () => {
    const { summarise, judge } = await stats()
    const fast = summarise([{ ms: 100, ok: true }, { ms: 200, ok: true }])
    expect(judge(fast, 2000).pass).toBe(true)
    expect(judge(fast, 150).pass).toBe(false)
    expect(judge(summarise([{ ms: 1, ok: true }, { ms: 1, ok: false }]), 2000).pass).toBe(false)
    expect(judge(summarise([{ ms: 1, ok: false }, { ms: 1, ok: true }]), 2000, 0.5).pass).toBe(true)
    expect(judge(summarise([]), 2000).pass).toBe(false)
  })

  it('treats only localhost addresses as local', async () => {
    const { isLocalUrl } = await stats()
    for (const u of ['https://localhost:7143', 'http://127.0.0.1:5000', 'http://[::1]:5000']) expect(isLocalUrl(u)).toBe(true)
    for (const u of ['https://example.com', 'https://localhost.example.com', 'not a url', '']) expect(isLocalUrl(u)).toBe(false)
  })
})

describe('secret scan patterns', () => {
  // Samples are built at run time so this file does not itself contain what the scan looks for.
  const ant = 'sk-' + 'ant-' + 'a1B2c3D4e5F6g7H8i9J0k1L2'
  const aws = 'AK' + 'IA' + '1234567890ABCDEF'
  const pem = '-----BEGIN ' + 'RSA PRIVATE ' + 'KEY-----'
  const jwt = ['eyJhbGciOiJIUzI1NiJ9', 'eyJzdWIiOiIxMjM0NTY3ODkwIn0', 'abcdefghij1234567890'].join('.')

  it('finds real-looking credentials', async () => {
    const { scanText } = await secrets()
    expect(scanText(`key = "${ant}"`).map((f) => f.id)).toContain('anthropic-key')
    expect(scanText(aws).map((f) => f.id)).toContain('aws-access-key')
    expect(scanText(pem).map((f) => f.id)).toContain('private-key-block')
    expect(scanText(`token: ${jwt}`).map((f) => f.id)).toContain('jwt')
    expect(scanText('Server=db;Database=x;User Id=app;Password=Sup3rS3cret!;').map((f) => f.id)).toContain('connection-password') // secrets:allow
    expect(scanText('a\nb\nPwd=hunter22hunter').at(0)?.line).toBe(3)
    expect(scanText('const string RemoteJwtSigningKeyOverride = "abcdefghijklmnop";').map((f) => f.id)).toContain('remote-override') // secrets:allow
    expect(scanText('const string RemoteAnthropicApiKeyOverride = "abcdefghijklmnop";').map((f) => f.id)).toContain('remote-override') // secrets:allow
  })

  it('leaves placeholders, variables and marked samples alone', async () => {
    const { scanText } = await secrets()
    expect(scanText('Password=<password>;')).toEqual([])
    expect(scanText('Password=${DB_PASSWORD};')).toEqual([])
    expect(scanText('Password=;')).toEqual([])
    expect(scanText('const string RemoteConnectionStringOverride = "";')).toEqual([])
    expect(scanText('const string RemoteAnthropicApiKeyOverride = "";')).toEqual([])
    expect(scanText('password = ApiFactory.DemoPassword')).toEqual([])
    expect(scanText('Server=unused;Database=unused')).toEqual([])
    expect(scanText(`${ant} // secrets:allow`)).toEqual([])
    expect(scanText('dotnet user-secrets set "Ai:ApiKey" "<key>"')).toEqual([])
  })

  it('never returns the matched text', async () => {
    const { scanText } = await secrets()
    expect(JSON.stringify(scanText(ant))).not.toContain('a1B2c3D4')
  })
})

const filesUnder = (dir: string, ext: string): string[] =>
  readdirSync(dir, { withFileTypes: true }).flatMap((e) => (e.isDirectory() ? filesUnder(join(dir, e.name), ext) : e.name.endsWith(ext) ? [join(dir, e.name)] : []))

// The API's SQL is only run against a real database by hand, so a name that no script creates is caught here.
describe('the SQL in the API', () => {
  it('reads and writes only tables, views and functions that the database scripts create', () => {
    const scripts = filesUnder('db', '.sql').map((f) => readFileSync(f, 'utf8')).join('\n')
    const made = new Set([...scripts.matchAll(/CREATE\s+(?:OR\s+ALTER\s+)?(?:TABLE|VIEW|FUNCTION|PROCEDURE)\s+((?:ref|stg|dw|sem|app|ops|audit|comm|mycroft|cdcsim|slacksim)\.\w+)/gi)].map((m) => m[1]!.toLowerCase()))
    const missing = filesUnder('server/CampusInsights.Api', '.cs')
      .filter((f) => !/[\\/](bin|obj)[\\/]/.test(f))
      .flatMap((f) => [...readFileSync(f, 'utf8').matchAll(/\b(?:FROM|JOIN|INTO|UPDATE|APPLY|MERGE)\s+((?:ref|stg|dw|sem|app|ops|audit|comm|mycroft|cdcsim|slacksim)\.\w+)/g)].map((m) => ({ file: f, name: m[1]!.toLowerCase() })))
      .filter((x) => !made.has(x.name))
    expect(missing).toEqual([])
  })
})
