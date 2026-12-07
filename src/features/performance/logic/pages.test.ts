import { describe, expect, it } from 'vitest'
import { defaultView, isPropertyId, viewFrom } from './pages'

describe('views', () => {
  it('starts a regional manager at the regional briefing', () => {
    expect(defaultView('REGIONAL_MANAGER')).toBe('regional')
    expect(defaultView('LEASING_ANALYST')).toBe('leasing')
    expect(defaultView(null)).toBe('leasing')
  })
  it('lets the address choose, ignoring anything unknown', () => {
    expect(viewFrom('leasing', 'REGIONAL_MANAGER')).toBe('leasing')
    expect(viewFrom('x', 'REGIONAL_MANAGER')).toBe('regional')
  })
  it('accepts only a GUID as a property id', () => {
    expect(isPropertyId('3f2504e0-4f89-11d3-9a0c-0305e82c3301')).toBe(true)
    expect(isPropertyId('12345')).toBe(false)
    expect(isPropertyId(undefined)).toBe(false)
  })
})
