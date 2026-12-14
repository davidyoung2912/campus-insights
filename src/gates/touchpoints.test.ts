// Guard: Campus Living touchpoints stay in step across the server catalogue (TouchpointCatalog.cs, AckCatalog.cs), the schema, the seed and the client's words.
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import { CATEGORY_LABELS, EVENT_LABELS, KIND_LABELS, STATUS_LABELS } from '../features/living/domain/touchpointView'

const catalogue = readFileSync('server/CampusInsights.Api/Domain/TouchpointCatalog.cs', 'utf8')
const acks = readFileSync('server/CampusInsights.Api/Domain/AckCatalog.cs', 'utf8')
const schema = readFileSync('db/01-schema.sql', 'utf8')
const seed = readFileSync('db/seed/10-touchpoints.sql', 'utf8')
const openapi = readFileSync('docs/CampusInsights_API_OpenAPI_3.1.yaml', 'utf8')

const templates = [...catalogue.matchAll(/^\s*T\("(\w+)", "(\w+)", "(\w+)", "([\w,]+)", "[^"]*", (\d+|null), "([\d,]*)", "(\w+)", (?:"(\w+)"|null), (\d+)\),/gm)]
  .map((m) => ({ code: m[1], kind: m[2], category: m[3], phases: m[4].split(','), due: m[5] === 'null' ? null : Number(m[5]), silence: m[7], ack: m[8] ?? null }))
const ackCodes = [...acks.matchAll(/new\("(\w+)", "(\d+)",/g)].map((m) => m[1] + '@' + m[2])
const rows = [...seed.matchAll(/^\s*\(N'demo\.living\.(\w+)',N'(\w+)',N'(\w+)',N'(\w+)',N'(\w+)',N'(?:[^']|'')*',N'(?:[^']|'')*',(NULL|N'\w+'),(NULL|N'\d+'),N'(\w+)'/gm)]
  .map((m) => ({ who: m[1], template: m[2], kind: m[3], category: m[4], stage: m[5], ack: m[6] === 'NULL' ? null : m[6].slice(2, -1), version: m[7] === 'NULL' ? null : m[7].slice(2, -1), status: m[8] }))

const checkList = (constraint: string): string[] => {
  const m = new RegExp('CONSTRAINT ' + constraint + ' CHECK\\(\\w+ IN\\(([^)]*)\\)').exec(schema)
  return m ? [...m[1].matchAll(/N'(\w+)'/g)].map((x) => x[1]) : []
}

describe('the touchpoint catalogue is read', () => {
  it('finds the templates and the acknowledgement wording', () => {
    expect(templates.length).toBeGreaterThanOrEqual(20)
    expect(new Set(templates.map((t) => t.code)).size).toBe(templates.length)
    expect(ackCodes.length).toBeGreaterThanOrEqual(4)
  })
  it('gives a request or acknowledgement a due date and nothing else one', () => {
    for (const t of templates) expect(t.due !== null, t.code).toBe(t.kind === 'REQUEST' || t.kind === 'ACKNOWLEDGEMENT')
  })
})

describe('the seed agrees with the catalogue', () => {
  it('loads the touchpoints it says it loads', () => {
    expect(rows).toHaveLength(Number(/Adds (\d+) touchpoints/.exec(seed)?.[1]))
    expect(seed).toContain('<>' + rows.length + ' RAISERROR')
  })
  it("uses only catalogue templates, with the template's own kind and category, in a phase the template applies to", () => {
    for (const r of rows) {
      const t = templates.find((x) => x.code === r.template)
      expect(t, r.template).toBeTruthy()
      expect(r.kind, r.template).toBe(t?.kind)
      expect(r.category, r.template).toBe(t?.category)
      expect(t?.phases, r.template + ' in ' + r.stage).toContain(r.stage)
      expect(r.ack, r.template).toBe(t?.ack)
      if (t?.ack) expect(ackCodes, r.template).toContain(t.ack + '@' + r.version)
      else expect(r.version).toBeNull()
    }
  })
  it('puts each resident in the phase the story says, and gives all six residents touchpoints', () => {
    const stage: Record<string, string> = { prearrival: 'PRE_ARRIVAL', movein: 'MOVE_IN', daily: 'DAILY', community: 'COMMUNITY', renewal: 'RENEWAL', moveout: 'MOVE_OUT' }
    expect(new Set(rows.map((r) => r.who))).toEqual(new Set(Object.keys(stage)))
    for (const r of rows) expect(r.stage, r.template).toBe(stage[r.who])
  })
  it('shows every kind and every status a resident can reach', () => {
    expect(new Set(rows.map((r) => r.kind))).toEqual(new Set(Object.keys(KIND_LABELS)))
    for (const s of ['DELIVERED', 'SEEN', 'ACTIONED', 'ACKNOWLEDGED', 'DISPUTED', 'DECLINED', 'ANSWERED', 'SKIPPED', 'CLOSED', 'EXPIRED', 'WITHDRAWN']) expect(rows.map((r) => r.status), s).toContain(s)
  })
})

describe('the client words match the schema and the contract', () => {
  it('names every status, kind, category and event the schema allows', () => {
    expect(Object.keys(STATUS_LABELS).sort()).toEqual(checkList('CK_ResidentTouchpoint_Status').sort())
    expect(Object.keys(KIND_LABELS).sort()).toEqual(checkList('CK_ResidentTouchpoint_Kind').sort())
    expect(Object.keys(CATEGORY_LABELS).sort()).toEqual(checkList('CK_ResidentTouchpoint_Category').sort())
    expect(Object.keys(EVENT_LABELS).sort()).toEqual(checkList('CK_ResidentTouchpointEvent_Code').sort())
  })
  it('lists the same statuses in the OpenAPI contract', () => {
    const block = /TouchpointItemData:[\s\S]*?status:\s+type: string\s+enum:\n((?:\s+- \w+\n)+)/.exec(openapi)?.[1] ?? ''
    expect([...block.matchAll(/- (\w+)/g)].map((m) => m[1]).sort()).toEqual(Object.keys(STATUS_LABELS).sort())
  })
})
