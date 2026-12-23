import { describe, expect, it } from 'vitest'
import type { ToolInputSpec } from '../../../shared/api/types'
import { buildRequest, toolDelta, toolValue } from './calcTool'

const context = { propertyId: 'p', regionId: 'r', academicYearId: 'y', termType: 'FALL', line: '' }
const inputs: ToolInputSpec[] = [
  { key: 'leases', label: 'Leases', kind: 'INTEGER', min: 1, max: 1000 },
  { key: 'percent', label: 'Percent', kind: 'NUMBER', min: 0.1, max: 100 },
]

describe('buildRequest', () => {
  it('sends the page scope and only what was typed', () => {
    const r = buildRequest(context, inputs, { leases: '1,000', percent: '  ' })
    expect(r.problems).toEqual({})
    expect(r.request).toEqual({ filters: { propertyId: 'p', academicYearId: 'y', termType: 'FALL' }, inputs: { leases: 1000 } })
  })
  it('uses the region when there is no property, and neither for a chosen list', () => {
    expect(buildRequest({ ...context, propertyId: undefined }, [], {}).request.filters).toMatchObject({ regionId: 'r' })
    const listed = buildRequest(context, [], {}, ['a', 'b']).request
    expect(listed.filters).toEqual({ academicYearId: 'y', termType: 'FALL' })
    expect(listed.propertyIds).toEqual(['a', 'b'])
  })
  it('sends dates, text and fixed options with the choices', () => {
    const written: ToolInputSpec[] = [
      { key: 'on', label: 'On', kind: 'DATE', min: 0, max: 0 },
      { key: 'note', label: 'Note', kind: 'TEXT', min: 0, max: 0 },
      { key: 'way', label: 'Way', kind: 'CHOICE', min: 0, max: 0, options: [{ value: 'a', label: 'A' }] },
    ]
    const r = buildRequest(context, written, { on: '2026-10-31', note: ' one, two ', way: '' }, undefined, { property: 'p' })
    expect(r.request.choices).toEqual({ property: 'p', on: '2026-10-31', note: 'one, two' })
    expect(r.request.inputs).toEqual({})
  })
  it('names what is outside the limits instead of sending it', () => {
    const r = buildRequest(context, inputs, { leases: '1.5', percent: '101' })
    expect(Object.keys(r.problems)).toEqual(['leases', 'percent'])
    expect(r.request.inputs).toEqual({})
    expect(buildRequest(context, inputs, { leases: 'ten' }).problems.leases).toContain('1 to 1,000')
  })
})

describe('values and changes', () => {
  it('never writes a missing value as zero', () => {
    expect(toolValue(null, 'BEDS')).toBe('Not available')
    expect(toolDelta(undefined, 'BEDS')).toBeNull()
  })
  it('keeps the cents of money that has them and the currency it is in', () => {
    expect(toolValue(750, 'CURRENCY', 'USD')).toBe('$750')
    expect(toolValue(812.5, 'CURRENCY', 'USD')).toBe('$812.50')
    expect(toolValue(750, 'CURRENCY', 'GBP')).toBe('£750')
  })
  it('writes the sign, and points for percentages', () => {
    expect(toolDelta(-0.0125, 'PERCENT')).toBe('−1.3 points')
    expect(toolDelta(13, 'COUNT')).toBe('+13')
    expect(toolDelta(0, 'CURRENCY')).toBe('no change')
  })
})
