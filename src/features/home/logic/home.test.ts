import { describe, expect, it } from 'vitest'
import { homeDashboardOf, isStandalone } from './home'

describe('homeDashboardOf', () => {
  it('accepts the cockpits it knows and nothing else', () => {
    expect(homeDashboardOf({ homeDashboard: 'executive' })).toBe('executive')
    expect(homeDashboardOf({ homeDashboard: 'operations' })).toBe('operations')
    expect(homeDashboardOf({ homeDashboard: 'finance' })).toBe('finance')
    expect(homeDashboardOf({ homeDashboard: 'facilities' })).toBe('facilities')
    expect(homeDashboardOf({ homeDashboard: 'marketing' })).toBe('marketing')
    expect(homeDashboardOf({ homeDashboard: 'investor' })).toBe('investor')
    expect(homeDashboardOf({ homeDashboard: 'legal' })).toBe('legal')
    expect(homeDashboardOf({ homeDashboard: 'property' })).toBe('property')
    expect(homeDashboardOf({ homeDashboard: 'platform' })).toBe('platform')
    expect(homeDashboardOf({ homeDashboard: 'mystery' })).toBeNull()
    expect(homeDashboardOf({})).toBeNull()
    expect(homeDashboardOf(undefined)).toBeNull()
  })
})

describe('isStandalone', () => {
  it('is true only for the pages that take no scope filters', () => {
    expect(isStandalone('investor')).toBe(true)
    expect(isStandalone('legal')).toBe(true)
    expect(isStandalone('platform')).toBe(true)
    expect(isStandalone('finance')).toBe(false)
    expect(isStandalone('partnerships')).toBe(false)
  })
})
