import { describe, expect, it } from 'vitest'
import { chartDepth } from './chartDepth'

describe('chart depth', () => {
  it('says nothing for a chart that follows nothing', () => {
    expect(chartDepth('OCC-001')).toBeNull()
    expect(chartDepth(undefined)).toBeNull()
  })

  it('shows all three for the pace gap', () => {
    const d = chartDepth('LEA-012')!
    expect([d.monitored, d.playbooks, d.outcome]).toEqual([true, true, true])
    expect(d.summary).toBe('Decision chart: watched by Mycroft, has next steps, checks the outcome')
  })

  it('is honest about what a chart lacks', () => {
    const scatter = chartDepth('MKT-002')!
    expect([scatter.monitored, scatter.playbooks, scatter.outcome]).toEqual([false, true, false])
    expect(scatter.rows.map((r) => r.text)).toEqual(['Not watched by Mycroft', 'Next steps from playbooks', 'No outcome check'])
    const peer = chartDepth('OCC-004')!
    expect([peer.monitored, peer.playbooks]).toEqual([true, false])
  })
})
