// Guard: Slack is simulated (collaboration SL1, SIM-01 and 02). Nothing in the build can call out to Slack, and only the adapter knows there is a pretend one.
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join, sep } from 'node:path'
import { describe, expect, it } from 'vitest'

const walk = (dir: string): string[] => readdirSync(dir).flatMap((n) => (statSync(join(dir, n)).isDirectory() ? walk(join(dir, n)) : [join(dir, n)]))
const api = walk('server/CampusInsights.Api').filter((f) => /\.(cs|json)$/.test(f) && !f.includes(`${sep}bin${sep}`) && !f.includes(`${sep}obj${sep}`))
const sources = new Map(api.map((f) => [f, readFileSync(f, 'utf8')]))
const slack = [...sources.keys()].filter((f) => f.endsWith('.cs') && /Slack/.test(f))

describe('simulated Slack', () => {
  it('has no Slack address anywhere', () => {
    expect([...sources].filter(([, t]) => /slack\.com|hooks\.slack|xox[abp]-/i.test(t)).map(([f]) => f)).toEqual([])
  })

  it('makes no network call from its code', () => {
    expect(slack.length).toBeGreaterThan(4)
    expect(slack.filter((f) => /HttpClient|IHttpClientFactory|WebRequest|ClientWebSocket|System\.Net/.test(sources.get(f)!))).toEqual([])
  })

  it('keeps the pretend workspace behind the adapter', () => {
    const knows = [...sources].filter(([f, t]) => f.endsWith('.cs') && /slacksim\./.test(t)).map(([f]) => f.split(sep).pop())
    expect(knows.filter((f) => !/^SimulatedSlack|^SlackSim/.test(f!))).toEqual([])
  })
})
