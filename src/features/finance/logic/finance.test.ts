import { describe, expect, it } from 'vitest'
import { FINANCE_ROUTE, financeOverride, financePropertyRoute, isPropertyId } from './finance'

const ID = '0f8fad5b-d9cb-469f-a165-70867728950e'

describe('finance routes', () => {
  it('accepts only a GUID as the property in the address', () => {
    expect(isPropertyId(ID)).toBe(true)
    expect(isPropertyId('12345')).toBe(false)
    expect(isPropertyId('../admin')).toBe(false)
    expect(isPropertyId(undefined)).toBe(false)
  })
  it('builds the drill-down route under the finance tab', () => {
    expect(financePropertyRoute(ID)).toBe(`${FINANCE_ROUTE}/properties/${ID}`)
    expect(financePropertyRoute(ID).startsWith('/finance')).toBe(true)
  })
  it('overrides the property only when one is in the address', () => {
    expect(financeOverride(ID)).toEqual({ propertyId: ID })
    expect(financeOverride(undefined)).toEqual({})
  })
})
