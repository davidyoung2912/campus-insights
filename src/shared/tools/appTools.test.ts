import { describe, expect, it } from 'vitest'
import { readAppPins, toggleAppPin } from './appPins'
import { appToolRoute } from './appToolRoute'

const store = () => {
  const values = new Map<string, string>()
  return { getItem: (k: string) => values.get(k) ?? null, setItem: (k: string, v: string) => void values.set(k, v), removeItem: (k: string) => void values.delete(k) }
}

describe('app tools', () => {
  it('asks the route of the account’s own audience', () => {
    expect(appToolRoute('FAMILY', 'family')).toBe('/family/tools')
    expect(appToolRoute('LEASING_STAFF', 'leasing')).toBe('/leasing/team/tools')
  })
  it('asks nothing for a visitor outside Leasing, or for staff', () => {
    expect(appToolRoute(undefined, 'leasing')).toBe('/leasing/public/tools-calc')
    expect(appToolRoute(undefined, 'crew')).toBeNull()
    expect(appToolRoute('EMPLOYEE', 'living')).toBeNull()
  })
  it('keeps pins per app and survives a bad value', () => {
    const s = store()
    expect(toggleAppPin('crew', 'calc', s)).toEqual(['calc'])
    expect(readAppPins('living', s)).toEqual([])
    expect(toggleAppPin('crew', 'calc', s)).toEqual([])
    s.setItem('ci.toolPins.crew', 'not json')
    expect(readAppPins('crew', s)).toEqual([])
  })
})
