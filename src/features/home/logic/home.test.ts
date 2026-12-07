import { describe, expect, it } from 'vitest'
import type { DashboardData } from '../../../shared/api/types'
import { arrangeWidgets, canDo, homeDashboardOf, isStandalone } from './home'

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
