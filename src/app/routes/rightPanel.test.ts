import { describe, expect, it } from 'vitest'
import { isToolsShortcut, visiblePanel } from './rightPanel'

describe('the right-hand slot', () => {
  it('shows what was opened on this page', () => {
    expect(visiblePanel({ kind: 'winston', at: 'a' }, 'a', true)).toBe('winston')
    expect(visiblePanel({ kind: 'tools', at: 'a' }, 'a', false)).toBe('tools')
    expect(visiblePanel(null, 'a', true)).toBeNull()
  })
  it('keeps only docked tools and the workbench open across pages', () => {
    expect(visiblePanel({ kind: 'bench', at: 'a' }, 'b', true)).toBe('bench')
    expect(visiblePanel({ kind: 'bench', at: 'a' }, 'b', false)).toBeNull()
    expect(visiblePanel({ kind: 'tools', at: 'a' }, 'b', true)).toBe('tools')
    expect(visiblePanel({ kind: 'tools', at: 'a' }, 'b', false)).toBeNull()
    expect(visiblePanel({ kind: 'winston', at: 'a' }, 'b', true)).toBeNull()
  })
})

describe('the tools shortcut', () => {
  const key = { code: 'KeyT', altKey: true, ctrlKey: false, metaKey: false, shiftKey: false, repeat: false }
  it('is Alt+T', () => expect(isToolsShortcut(key, false)).toBe(true))
  it('is ignored while typing, repeating or with other modifiers', () => {
    expect(isToolsShortcut(key, true)).toBe(false)
    expect(isToolsShortcut({ ...key, repeat: true }, false)).toBe(false)
    expect(isToolsShortcut({ ...key, ctrlKey: true }, false)).toBe(false)
    expect(isToolsShortcut({ ...key, altKey: false }, false)).toBe(false)
  })
})
