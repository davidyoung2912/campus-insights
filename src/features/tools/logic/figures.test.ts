import { describe, expect, it } from 'vitest'
import type { KpiCardData, MetricValue } from '../../../shared/api/types'
import { pageFigures } from '../../../shared/tools/pageFigures'
import { asOfFor, briefingText, partsText, quoteCheck, workingFor } from './figures'

const card = (key: string, over: Partial<MetricValue> = {}): KpiCardData => ({
  key, title: key, metric: { code: 'OCC-004', label: key, unit: 'PERCENT', value: 0.92, certificationStatus: 'CERTIFIED', definitionVersion: '1.0', ...over },
})

describe('working', () => {
  it('writes the two sums as counts, not as percentages', () => {
    expect(partsText(card('a', { numerator: 920, denominator: 1000 }).metric)).toBe('920 divided by 1,000')
    expect(partsText(card('a').metric)).toBeNull()
  })
  it('lists the figure, target, change and standing', () => {
    const lines = workingFor(card('a', { targetValue: 0.95, variance: 0.02, comparisonLabel: 'last year' }))
    expect(lines.map((l) => l.label)).toEqual(['Figure', 'Target', 'Change against last year', 'Metric', 'Standing'])
    expect(lines[0].value).toBe('92.0%')
  })
  it('says why a figure is missing', () => {
    const lines = workingFor(card('a', { value: undefined, unavailableReason: 'ZeroDenominator' }))
    expect(lines[0].value).toBe('Not available')
    expect(lines[1].value).toMatch(/nothing to measure against/)
  })
})

describe('quote check', () => {
  it('is clear only when nothing is flagged', () => {
    expect(quoteCheck({ cards: [card('a')], statuses: [{ dataStatus: 'CURRENT', warnings: [] }] }).clear).toBe(true)
  })
  it('gathers the worst status, warnings once, missing and uncertified figures', () => {
    const r = quoteCheck({
      cards: [card('Pace', { value: undefined }), card('Rent', { certificationStatus: 'PROVISIONAL' })],
      statuses: [{ dataStatus: 'CURRENT', warnings: ['Month not closed.'] }, { dataStatus: 'STALE', warnings: ['Month not closed.'] }],
    })
    expect(r.clear).toBe(false)
    expect(r.concerns).toHaveLength(4)
    expect(r.concerns[0]).toMatch(/stale/)
    expect(r.concerns.filter((c) => c === 'Month not closed.')).toHaveLength(1)
  })
})

describe('briefing lists', () => {
  it('carries the first rows of each list and says how many there are', () => {
    const rows = Array.from({ length: 12 }, (_, i) => ({ name: `Unit ${i + 1}` }))
    const text = briefingText('Turns', 'Turns', { cards: [], statuses: [] }, [{ title: 'Open', columns: [{ key: 'name', label: 'Name', dataType: 'TEXT' }], rows, total: 30 }])
    expect(text).toContain('Open (first 10 of 30):\n- Name: Unit 1')
    expect(text).not.toContain('Unit 11')
  })
})

describe('briefing', () => {
  const figures = { cards: [card('Occupancy', { certificationStatus: 'ILLUSTRATIVE', targetValue: 0.95 }), card('Pace', { value: undefined })], statuses: [{ dataStatus: 'CURRENT', asOfUtc: '2026-11-30T00:00:00Z', warnings: [] }] }
  it('quotes the oldest as-of date', () => {
    expect(asOfFor({ ...figures, cards: [card('x', { freshness: { asOfUtc: '2026-11-01T00:00:00Z' } as MetricValue['freshness'] })] })).toBe('2026-11-01T00:00:00Z')
  })
  it('is plain text with scope, basis and no zero for a missing value', () => {
    const text = briefingText('Home', 'Alder Hall · Fall 2027-28', figures)
    expect(text.split('\n')[0]).toBe('Home: Alder Hall · Fall 2027-28')
    expect(text).toContain('- Occupancy: 92.0% (target 95.0%; illustrative demo data)')
    expect(text).toContain('- Pace: Not available')
    expect(text).toContain('synthetic')
  })
})

describe('page figures', () => {
  it('counts a card drawn twice once, and forgets it when it leaves the screen', () => {
    const first = pageFigures.report({ cards: [card('a'), card('b')] })
    const again = pageFigures.report({ cards: [card('a')] })
    expect(pageFigures.get().cards.map((c) => c.key)).toEqual(['a', 'b'])
    first()
    again()
    expect(pageFigures.get().cards).toEqual([])
  })
})

describe('pages whose numbers are not registry metrics', () => {
  it('are briefed as the page writes them', () => {
    const off = pageFigures.report({ plain: [{ label: 'Past due', value: '$12,400' }] })
    expect(briefingText('Collections', 'One property', pageFigures.get())).toContain('- Past due: $12,400')
    off()
    expect(pageFigures.get().plain).toEqual([])
  })
})
