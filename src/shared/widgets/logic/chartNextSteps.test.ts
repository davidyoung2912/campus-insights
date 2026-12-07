import { describe, expect, it } from 'vitest'
import type { ChartSeriesInput } from './chart'
import { ASSISTANT_ROUTE, contributors, nextSteps, WORK_ROUTE } from './chartNextSteps'

const months = ['2026-01', '2026-02', '2026-03', '2026-04']
const ts = (id: string, ys: number[], target?: number[], unit = 'COUNT'): ChartSeriesInput => ({ id, name: id, unit, points: ys.map((y, i) => ({ x: months[i], y, label: `M${i + 1}`, target: target?.[i] })) })
const rank = (): ChartSeriesInput => ({ id: 'r', name: 'Beds', unit: 'BEDS', points: [{ x: 'a', y: 60, label: 'Bay Court', route: '/performance/properties/11111111-1111-1111-1111-111111111111' }, { x: 'b', y: 30, label: 'Oak Hall' }, { x: 'c', y: 10, label: 'Elm' }] })

describe('contributors', () => {
  it('lists marked points with the change from the period before, biggest first', () => {
    const rows = contributors([ts('a', [10, 12, 30, 31])], [{ label: 'M3' }, { label: 'M4' }])
    expect(rows.map((r) => r.label)).toEqual(['M3', 'M4'])
    expect(rows[0]).toMatchObject({ change: '+18', share: null })
  })
  it('gives a share of the total for categories', () => {
    const rows = contributors([rank()], [{ label: 'Bay Court' }, { label: 'Elm' }])
    expect(rows[0]).toMatchObject({ label: 'Bay Court', share: '60.0%', change: null })
  })
  it('returns nothing without marks and caps the list', () => {
    expect(contributors([rank()], [])).toEqual([])
    const wide = { id: 'w', name: 'w', unit: 'COUNT', points: Array.from({ length: 10 }, (_, i) => ({ x: `c${i}`, y: i + 1, label: `L${i}` })) }
    expect(contributors([wide], [{}])).toHaveLength(6)
  })
})

describe('next steps', () => {
  it('opens the property an observation is about', () => {
    const s = nextSteps({ text: 'x', marks: [{ label: 'Bay Court' }] }, [rank()])
    expect(s[0]).toMatchObject({ kind: 'route', label: 'Open Bay Court' })
    expect(s.at(-1)?.route).toBe(ASSISTANT_ROUTE)
  })
  it('suggests a follow-up action for a shortfall against target and names the gap', () => {
    const s = nextSteps({ text: 'x', marks: [{ label: 'M4' }] }, [ts('a', [10, 10, 10, 8], [10, 10, 10, 12])])
    const w = s.find((x) => x.kind === 'work')
    expect(w?.route).toBe(WORK_ROUTE)
    expect(w?.text).toContain('4 under target')
  })
  it('points at the biggest mover among several series, without judging direction', () => {
    const s = nextSteps({ text: 'x', marks: [{ label: 'M3' }] }, [ts('a', [10, 10, 11, 11]), ts('b', [10, 10, 20, 20])])
    const n = s.find((x) => x.label === 'Start with the biggest mover')
    expect(n?.text).toContain('b moved most')
    expect(s.some((x) => /bad|good|worse|better/i.test(x.text))).toBe(false)
  })
  it('warns about a lone peak, checks data gaps, and is capped at three', () => {
    expect(nextSteps({ text: 'x', marks: [{ label: 'M2' }] }, [ts('a', [1, 9, 2, 3])]).some((x) => x.label === 'Check for a one-off')).toBe(true)
    expect(nextSteps({ text: '2 periods have no value, shown as a gap, never as zero.', marks: [] }, [ts('a', [1, 2, 3, 4])])[0].label).toBe('Check the data first')
    expect(nextSteps({ text: 'x', marks: [{ label: 'Bay Court' }, { label: 'Oak Hall' }] }, [rank()]).length).toBeLessThanOrEqual(3)
  })
  it('only links inside the app', () => {
    const bad: ChartSeriesInput = { id: 'r', name: 'r', unit: 'BEDS', points: [{ x: 'a', y: 5, label: 'Evil', route: '//evil.example' }, { x: 'b', y: 1, label: 'B' }] }
    expect(nextSteps({ text: 'x', marks: [{ label: 'Evil' }] }, [bad]).some((s) => s.route?.includes('evil'))).toBe(false)
  })
})
