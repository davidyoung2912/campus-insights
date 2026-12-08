import { describe, expect, it } from 'vitest'
import type { DashboardData } from '../../../shared/api/types'
import { DEFAULT_LIMITS, EMPTY_LAYOUT, addWidget, moveWidget, orderedCodes, parseLayout, removeWidget, setHalf, setWidgetVisible, sourcesOf, visibleCodes, whyNot, widgetFrom } from './board'

const role = ['leasing:a', 'leasing:b', 'leasing:c']
const library = new Set([...role, 'finance:x', 'facilities:y'])

describe('stored layouts', () => {
  it('reads a layout saved before widgets had a page as the role page’s own', () => {
    expect(parseLayout({ order: ['b', 'a'], hidden: ['c'] }, 'leasing')).toEqual({ order: ['leasing:b', 'leasing:a'], hidden: ['leasing:c'], added: [], half: [] })
  })
  it('reads stored data defensively, and a reset is empty', () => {
    expect(parseLayout(null, 'leasing')).toEqual(EMPTY_LAYOUT)
    expect(parseLayout({ order: ['finance:x', 3, ''], hidden: 'no' }, 'leasing')).toEqual({ ...EMPTY_LAYOUT, order: ['finance:x'] })
    expect(parseLayout({ order: [], hidden: [] }, 'leasing')).toEqual(EMPTY_LAYOUT)
  })
})

describe('the board', () => {
  it('is the role’s list by default', () => expect(orderedCodes(role, EMPTY_LAYOUT, library)).toEqual(role))
  it('adds only what the library offers and follows the person’s order', () => {
    const layout = { ...EMPTY_LAYOUT, added: ['finance:x', 'legal:secret'], order: ['finance:x', 'leasing:c'] }
    expect(orderedCodes(role, layout, library)).toEqual(['finance:x', 'leasing:c', 'leasing:a', 'leasing:b'])
  })
  it('adds to the end and removes without a trace', () => {
    const added = addWidget(role, EMPTY_LAYOUT, 'finance:x')
    const all = orderedCodes(role, added, library)
    expect(all).toEqual([...role, 'finance:x'])
    expect(removeWidget(all, setHalf(added, 'finance:x', true), 'finance:x')).toEqual({ order: role, hidden: [], added: [], half: [] })
  })
  it('moves a widget a step and stops at the ends', () => {
    expect(moveWidget(role, EMPTY_LAYOUT, 'leasing:b', -1).order).toEqual(['leasing:b', 'leasing:a', 'leasing:c'])
    expect(moveWidget(role, EMPTY_LAYOUT, 'leasing:a', -1).order).toEqual(role)
  })
  it('never hides or removes the last visible widget', () => {
    let layout = setWidgetVisible(role, EMPTY_LAYOUT, 'leasing:a', false)
    layout = setWidgetVisible(role, layout, 'leasing:b', false)
    layout = setWidgetVisible(role, layout, 'leasing:c', false)
    expect(visibleCodes(role, layout)).toEqual(['leasing:c'])
    expect(removeWidget(role, layout, 'leasing:c')).toBe(layout)
  })
})

describe('limits', () => {
  it('counts the role page as a source and stops a page too many', () => {
    expect(sourcesOf('leasing', ['finance:x'])).toEqual(['leasing', 'finance'])
    const shown = ['finance:x', 'facilities:y']
    expect(whyNot('legal:z', 'leasing', shown, DEFAULT_LIMITS)).toContain('pages at most')
    expect(whyNot('finance:w', 'leasing', shown, DEFAULT_LIMITS)).toBeNull()
  })
  it('stops at the widget limit', () => expect(whyNot('leasing:d', 'leasing', role, { maxWidgets: 3, maxSourcePages: 3 })).toContain('holds 3 widgets'))
})

describe('widgetFrom', () => {
  const dashboard = { kpis: [{ key: 'pace' }], widgets: [{ key: 'funnel', widgetType: 'TABLE', title: 'Funnel' }] } as unknown as DashboardData
  it('draws the headline cards of a page that sends them outside its widgets', () => {
    expect(widgetFrom('leasing', 'leasing-kpis', dashboard)?.widgetType).toBe('KPI_STRIP')
    expect(widgetFrom('leasing', 'funnel', dashboard)?.title).toBe('Funnel')
    expect(widgetFrom('finance', 'finance-kpis', dashboard)).toBeUndefined()
  })
})
