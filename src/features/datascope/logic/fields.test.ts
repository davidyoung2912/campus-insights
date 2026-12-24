import { describe, expect, it } from 'vitest'
import { matches } from './fields'

describe('field search', () => {
  it('finds by part of a label or a synonym, whatever the case', () => {
    expect(matches(' VEND ', 'Vendor')).toBe(true)
    expect(matches('supplier', 'Vendor', ['supplier'])).toBe(true)
    expect(matches('region', 'Vendor', ['supplier'])).toBe(false)
    expect(matches('  ', 'Vendor')).toBe(true)
  })
})
