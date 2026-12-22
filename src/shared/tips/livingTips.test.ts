import { describe, expect, it } from 'vitest'
import { LIVING_TIP_CATALOGUE, livingTipId } from './livingTips'

describe('livingTipId', () => {
  it('maps the frame pages and the tab pages that have tips', () => {
    expect(livingTipId('/living')).toBe('home')
    expect(livingTipId('/living/')).toBe('home')
    expect(livingTipId('/living/me')).toBe('me')
    expect(livingTipId('/living/me/settings')).toBe('settings')
    expect(livingTipId('/living/me/sections')).toBe('sections')
    expect(livingTipId('/living/me/notifications')).toBe('notifications')
    expect(livingTipId('/living/updates')).toBe('updates')
    expect(livingTipId('/living/updates/0a1b2c3d-0000-4000-8000-0123456789ab')).toBe('update-detail')
    expect(livingTipId('/living/daily/pay')).toBe('daily-pay')
    expect(livingTipId('/living/welcome')).toBe('welcome')
    expect(livingTipId('/living/daily/fix')).toBe('daily-fix')
    expect(livingTipId('/living/daily/fix/track')).toBe('daily-fix-track')
  })
  it('gives no tip to an address without a catalogue entry', () => {
    expect(livingTipId('/living/daily/nothing')).toBeNull()
    expect(livingTipId('/living/daily/fix/nothing')).toBeNull()
    expect(livingTipId('/performance')).toBeNull()
  })
})

describe('catalogue', () => {
  it('gives every page six real tips', () => {
    for (const [id, tips] of Object.entries(LIVING_TIP_CATALOGUE)) {
      expect(tips, id).toHaveLength(6)
      for (const t of tips) expect(t.trim().length, id).toBeGreaterThan(10)
    }
  })
})
