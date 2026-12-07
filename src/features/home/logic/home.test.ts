import { describe, expect, it } from 'vitest'
import type { DashboardData } from '../../../shared/api/types'
import { EMPTY_LAYOUT, applyLayout, arrangeWidgets, canDo, homeDashboardOf, isStandalone, moveWidget, parseLayout, setWidgetVisible } from './home'

const widget = (key: string, priority?: number) => ({ key, widgetType: 'NARRATIVE', title: key, priority })
const dashboard = { dashboardCode: 'EXECUTIVE', personaCode: 'P01', title: 'T', context: {}, kpis: [], widgets: [widget('a', 10), widget('b', 20), widget('c', 30)] } as unknown as DashboardData

describe('homeDashboardOf', () => {
  it('accepts the two cockpits and nothing else', () => {
    expect(homeDashboardOf({ homeDashboard: 'executive' })).toBe('executive')
    expect(homeDashboardOf({ homeDashboard: 'operations' })).toBe('operations')
    expect(homeDashboardOf({ homeDashboard: 'finance' })).toBe('finance')
    expect(homeDashboardOf({ homeDashboard: 'facilities' })).toBe('facilities')
    expect(homeDashboardOf({ homeDashboard: 'marketing' })).toBe('marketing')
    expect(homeDashboardOf({ homeDashboard: 'investor' })).toBe('investor')
    expect(homeDashboardOf({ homeDashboard: 'legal' })).toBe('legal')
    expect(homeDashboardOf({ homeDashboard: 'mystery' })).toBeNull()
    expect(homeDashboardOf({})).toBeNull()
    expect(homeDashboardOf(undefined)).toBeNull()
  })
})

describe('isStandalone', () => {
  it('is true only for the pages that take no scope filters', () => {
    expect(isStandalone('investor')).toBe(true)
    expect(isStandalone('legal')).toBe(true)
    expect(isStandalone('finance')).toBe(false)
    expect(isStandalone('partnerships')).toBe(false)
  })
})

describe('canDo', () => {
  it('reads the configured permitted actions', () => {
    expect(canDo({ permittedActions: ['action.create'] }, 'action.create')).toBe(true)
    expect(canDo({ permittedActions: ['action.create'] }, 'report.export')).toBe(false)
    expect(canDo({}, 'action.create')).toBe(false)
    expect(canDo(undefined, 'action.create')).toBe(false)
  })
})

describe('arrangeWidgets', () => {
  it('keeps only the configured widgets, in the configured order', () => {
    const out = arrangeWidgets(dashboard, ['c', 'a'])
    expect(out.widgets.map((w) => w.key)).toEqual(['c', 'a'])
    expect(out.widgets.map((w) => w.priority)).toEqual([10, 20])
  })
  it('skips a configured key the dashboard did not send', () => {
    expect(arrangeWidgets(dashboard, ['x', 'b']).widgets.map((w) => w.key)).toEqual(['b'])
  })
  it('leaves the dashboard as sent when nothing is configured', () => {
    expect(arrangeWidgets(dashboard, undefined)).toBe(dashboard)
    expect(arrangeWidgets(dashboard, [])).toBe(dashboard)
  })
  it('does not change the original', () => {
    arrangeWidgets(dashboard, ['c'])
    expect(dashboard.widgets.map((w) => w.key)).toEqual(['a', 'b', 'c'])
  })
})

describe('personal layout', () => {
  const keys = ['a', 'b', 'c']
  it('keeps the role order with an empty layout', () => expect(applyLayout(keys, EMPTY_LAYOUT)).toEqual(keys))
  it('follows the person order, hides what they hid and cannot add what the role does not offer', () => {
    expect(applyLayout(keys, { order: ['c', 'x', 'a'], hidden: [] })).toEqual(['c', 'a', 'b'])
    expect(applyLayout(keys, { order: [], hidden: ['b', 'zzz'] })).toEqual(['a', 'c'])
  })
  it('reads stored data defensively', () => {
    expect(parseLayout(null)).toEqual(EMPTY_LAYOUT)
    expect(parseLayout({ order: ['a', 3], hidden: 'x' })).toEqual({ order: ['a'], hidden: [] })
  })
  it('moves a widget a step and stops at the ends', () => {
    expect(moveWidget(keys, EMPTY_LAYOUT, 'b', -1).order).toEqual(['b', 'a', 'c'])
    expect(moveWidget(keys, EMPTY_LAYOUT, 'a', -1).order).toEqual(['a', 'b', 'c'])
    expect(moveWidget(keys, { order: ['a', 'b', 'c'], hidden: [] }, 'c', 1).order).toEqual(['a', 'b', 'c'])
  })
  it('never hides the last visible widget', () => {
    let l = setWidgetVisible(keys, EMPTY_LAYOUT, 'a', false)
    l = setWidgetVisible(keys, l, 'b', false)
    l = setWidgetVisible(keys, l, 'c', false)
    expect(applyLayout(keys, l)).toEqual(['c'])
    expect(setWidgetVisible(keys, l, 'a', true).hidden).toEqual(['b'])
  })
})
