import { describe, expect, it } from 'vitest'
import type { Meta, RenewalSummaryData } from '../../api/types'
import { metricCard, renewalCards } from './rentalCards'

const meta = { dataStatus: 'CURRENT', metricDefinitionVersion: 'v1' } as Meta

describe('rental cards', () => {
  it('keeps a missing value missing, never 0', () => {
    const c = metricCard({ code: 'REN-005', name: 'Renewal conversion', unit: 'PERCENT', unavailableReason: 'NoData' }, meta, 'x')
    expect(c.metric.value).toBeUndefined()
    expect(c.subtitle).toBe('No value for this scope')
  })

  it('shows the server numerator and denominator and maps the data status to certification', () => {
    const d = { metrics: [{ code: 'REN-005', name: 'Conversion', unit: 'PERCENT', value: 0.5, numerator: 5, denominator: 10 }, { code: 'XXX', name: 'Other', unit: 'COUNT', value: 1 }] } as RenewalSummaryData
    const cards = renewalCards(d, { ...meta, dataStatus: 'PARTIAL' })
    expect(cards).toHaveLength(1)
    expect(cards[0].subtitle).toBe('5 of 10 beds')
    expect(cards[0].metric.certificationStatus).toBe('PROVISIONAL')
  })
})
