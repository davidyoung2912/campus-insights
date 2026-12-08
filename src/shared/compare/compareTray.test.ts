import { describe, expect, it } from 'vitest'
import { MAX_PINNED, readTray, togglePin } from './compareTray'

describe('compare tray', () => {
  it('pins, unpins and never holds more than four', () => {
    let tray: string[] = []
    for (const id of ['a', 'b', 'c', 'd', 'e']) tray = togglePin(tray, id)
    expect(tray).toHaveLength(MAX_PINNED)
    expect(togglePin(tray, 'a')).toEqual(['b', 'c', 'd'])
  })
  it('ignores damaged text', () => {
    expect(readTray('{')).toEqual([])
    expect(readTray('[1,"a"]')).toEqual(['a'])
  })
})
