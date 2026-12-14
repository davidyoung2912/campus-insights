import { describe, expect, it } from 'vitest'
import { DEMO_ACCOUNTS } from '../../../shared/auth/demoAccounts'
import { BUILD_LABELS, CONCEPTS, NEXT_HUB, buildCounts, conceptFor, nextConcept, previousConcept } from './next'

const ALL_TEXT = JSON.stringify([CONCEPTS, NEXT_HUB])

describe("What's Next content", () => {
  it('has the six concepts, each with a unique slug and logo', () => {
    expect(CONCEPTS).toHaveLength(6)
    expect(new Set(CONCEPTS.map((c) => c.slug)).size).toBe(6)
    expect(new Set(CONCEPTS.map((c) => c.logo)).size).toBe(6)
  })

  it('says something under every heading of every concept', () => {
    for (const c of CONCEPTS) {
      expect(c.vision.length, c.slug).toBeGreaterThan(0)
      expect(c.questions.length, c.slug).toBeGreaterThan(4)
      expect(c.capabilities.length, c.slug).toBeGreaterThanOrEqual(5)
      expect(c.engine.mycroft.length, c.slug).toBeGreaterThan(1)
      expect(c.engine.charts.length, c.slug).toBeGreaterThan(1)
      expect(c.engine.winston.length, c.slug).toBeGreaterThan(1)
      expect(c.workflow.steps.length, c.slug).toBeGreaterThan(5)
      expect(c.measures.length, c.slug).toBeGreaterThan(4)
      expect(c.delivery, c.slug).toHaveLength(4)
      expect(c.principles, c.slug).toHaveLength(3)
    }
  })

  it('labels every capability and stage, and keeps the label honest about the words beside it', () => {
    for (const c of CONCEPTS) {
      expect(new Set(c.capabilities.map((k) => k.key)).size, c.slug).toBe(c.capabilities.length)
      for (const k of c.capabilities) {
        const id = c.slug + ' ' + k.title
        expect(BUILD_LABELS, id).toContain(k.status)
        if (k.status === 'Built') expect(k.today, id).not.toBe('')
        if (k.status === 'Partly built') { expect(k.today, id).not.toBe(''); expect(k.missing, id).not.toBe('') }
        if (k.status === 'Proposed') { expect(k.today, id).toBe(''); expect(k.missing, id).not.toBe('') }
        if (!k.table) expect(k.items.length, id).toBeGreaterThan(0)
      }
      for (const s of c.delivery) expect(BUILD_LABELS, c.slug + ' ' + s.title).toContain(s.status)
    }
  })

  it('starts the last column of a table with a label, so a row cannot claim more than it says', () => {
    const ok = (cell: string) => BUILD_LABELS.some((l) => cell.startsWith(l)) || cell === 'Not planned'
    for (const c of CONCEPTS) {
      for (const t of [c.autonomy, ...c.capabilities.map((k) => k.table)]) {
        if (!t) continue
        for (const row of t.rows) {
          expect(row.length).toBe(t.head.length)
          expect(ok(row[row.length - 1]!), c.slug + ' ' + row[0]).toBe(true)
        }
      }
    }
  })

  it('offers only real demonstration accounts', () => {
    const names = new Set(DEMO_ACCOUNTS.map((a) => a.username))
    for (const c of CONCEPTS) for (const u of c.tryAs) expect(names.has(u), c.slug + ' ' + u).toBe(true)
  })

  it('walks the concepts in order, and the lifecycle and questions name real concepts', () => {
    expect(previousConcept(CONCEPTS[0]!.slug)).toBeUndefined()
    expect(nextConcept(CONCEPTS[5]!.slug)).toBeUndefined()
    expect(nextConcept(CONCEPTS[0]!.slug)?.slug).toBe(CONCEPTS[1]!.slug)
    expect(conceptFor('nope')).toBeUndefined()
    for (const l of NEXT_HUB.lifecycle) expect(conceptFor(l.concept), l.step).toBeDefined()
    for (const q of NEXT_HUB.questions) expect(conceptFor(q[1]), q[0]).toBeDefined()
  })

  it('counts a concept by label', () => {
    for (const c of CONCEPTS) {
      const n = buildCounts(c)
      expect(n.Built + n['Partly built'] + n.Proposed).toBe(c.capabilities.length)
    }
  })

  it('names no real company or person (the roadmap named competitors and stakeholders; this site does not)', () => {
    const banned = ['Entrata', 'RealPage', 'Yardi', 'Greystar', 'RSM', 'Campus Apartments', 'Cardinal', 'Scion', 'PeakMade', 'Lumina', 'Virtuoso', 'Bernstein', 'Schundler', 'Caliguire', 'Castelli', 'Marshall', 'Apriceno', 'Adelman', 'Steinmiller', 'Burke']
    for (const word of banned) expect(ALL_TEXT.includes(word), word).toBe(false)
  })

  it('does not quote market statistics', () => {
    expect(/\d+(\.\d+)?%/.test(ALL_TEXT)).toBe(false)
  })
})
