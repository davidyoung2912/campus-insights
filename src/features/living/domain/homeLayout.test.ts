import { describe, expect, it } from 'vitest'
import { DEFAULT_LAYOUT, MAX_PINS, moveBlock, parseLayout, toggleHidden, togglePagePin } from './homeLayout'

describe('parseLayout', () => {
  it('gives the usual arrangement for nothing or rubbish', () => {
    expect(parseLayout(null)).toEqual(DEFAULT_LAYOUT)
    expect(parseLayout('not json')).toEqual(DEFAULT_LAYOUT)
    expect(parseLayout('[1]')).toEqual(DEFAULT_LAYOUT)
  })
  it('keeps what it knows, drops the rest and never hides Needs you', () => {
    const l = parseLayout(JSON.stringify({ order: ['phase', 'gone', 'needs'], hidden: ['needs', 'university'], pins: ['/living/me/words', 'https://example.test', 7] }))
    expect(l.order).toEqual(['phase', 'needs', 'pins', 'university'])
    expect(l.hidden).toEqual(['university'])
    expect(l.pins).toEqual(['/living/me/words'])
  })
})

describe('changes', () => {
  it('moves a block and stops at the ends', () => {
    expect(moveBlock(DEFAULT_LAYOUT, 'pins', -1).order[0]).toBe('pins')
    expect(moveBlock(DEFAULT_LAYOUT, 'needs', -1)).toBe(DEFAULT_LAYOUT)
    expect(moveBlock(DEFAULT_LAYOUT, 'phase', 1)).toBe(DEFAULT_LAYOUT)
  })
  it('hides and shows, but not Needs you', () => {
    expect(toggleHidden(DEFAULT_LAYOUT, 'phase').hidden).toEqual(['phase'])
    expect(toggleHidden(toggleHidden(DEFAULT_LAYOUT, 'phase'), 'phase').hidden).toEqual([])
    expect(toggleHidden(DEFAULT_LAYOUT, 'needs')).toBe(DEFAULT_LAYOUT)
  })
  it('pins up to the limit', () => {
    let l = DEFAULT_LAYOUT
    for (let i = 0; i < MAX_PINS; i++) l = togglePagePin(l, `/living/p${i}`)
    expect(l.pins).toHaveLength(MAX_PINS)
    expect(togglePagePin(l, '/living/extra')).toBe(l)
    expect(togglePagePin(l, '/living/p0').pins).toHaveLength(MAX_PINS - 1)
  })
})
