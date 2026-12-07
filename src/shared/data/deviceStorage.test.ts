import { afterEach, describe, expect, it, vi } from 'vitest'
import { clearDeviceData } from './deviceStorage'

const fake = () => { const m = new Map<string, string>(); return { setItem: (k: string, v: string) => void m.set(k, v), getItem: (k: string) => m.get(k) ?? null, removeItem: (k: string) => void m.delete(k), clear: () => m.clear(), get length() { return m.size } } }

afterEach(() => vi.unstubAllGlobals())

describe('clearDeviceData', () => {
  it('empties both the device and the session store', () => {
    const local = fake(); const session = fake()
    vi.stubGlobal('localStorage', local); vi.stubGlobal('sessionStorage', session)
    local.setItem('settings', '{}'); session.setItem('token', 'x')
    clearDeviceData()
    expect(local.length).toBe(0)
    expect(session.length).toBe(0)
  })

  it('does nothing when storage is blocked', () => {
    vi.stubGlobal('localStorage', { clear() { throw new Error('blocked') } })
    expect(() => clearDeviceData()).not.toThrow()
  })
})
