import { describe, expect, it } from 'vitest'
import { FALLBACK_TABS, areaAttribute, isLanding, pageTitle, tabFor, tabsFromNavigation } from './tabs'

const nav = [
  { key: 'home', label: 'Home', route: '/' },
  { key: 'performance', label: 'Performance', route: '/performance' },
  { key: 'me', label: 'Me', route: '/me' },
  { key: 'mystery', label: 'Mystery', route: '/mystery' },
  { key: 'bad', label: 'Bad', route: 'https://elsewhere.example/' },
  { key: 'worse', label: 'Worse', route: '//elsewhere.example/' },
]

describe('tabsFromNavigation', () => {
  const tabs = tabsFromNavigation(nav)
  it('keeps the server order and gives each known tab its area and icon', () => {
    expect(tabs.map((t) => t.key)).toEqual(['home', 'performance', 'me', 'mystery'])
    expect(tabs[1]).toMatchObject({ area: 'teal', icon: 'chart' })
    expect(tabs[2]).toMatchObject({ area: 'plum', icon: 'user' })
  })
  it('gives the facilities and marketing tabs their own icons', () => {
    expect(tabsFromNavigation([{ key: 'facilities', label: 'Facilities', route: '/facilities' }])[0]).toMatchObject({ area: 'teal', icon: 'facilities' })
    expect(tabsFromNavigation([{ key: 'marketing', label: 'Marketing', route: '/marketing' }])[0]).toMatchObject({ area: 'gold', icon: 'marketing' })
  })

  it('gives the finance tab its own icon', () => {
    expect(tabsFromNavigation([{ key: 'finance', label: 'Finance', route: '/finance' }])[0]).toMatchObject({ area: 'gold', icon: 'finance' })
  })
  it('falls back to blue for a tab it does not know', () => {
    expect(tabs[3]).toMatchObject({ area: 'blue', icon: 'circle' })
  })
  it('drops routes that leave the app', () => {
    expect(tabs.some((t) => t.key === 'bad' || t.key === 'worse')).toBe(false)
  })
  it('has a fallback of Home and Me', () => {
    expect(FALLBACK_TABS.map((t) => t.route)).toEqual(['/', '/me'])
  })
})

describe('tabFor', () => {
  const tabs = tabsFromNavigation(nav)
  it('matches the longest route, and Home only on /', () => {
    expect(tabFor('/', tabs)?.key).toBe('home')
    expect(tabFor('/performance/leasing', tabs)?.key).toBe('performance')
    expect(tabFor('/me/settings', tabs)?.key).toBe('me')
    expect(tabFor('/performances', tabs)).toBeUndefined()
    expect(tabFor('/elsewhere', tabs)).toBeUndefined()
  })
  it('gives data-area only for the coloured tabs', () => {
    expect(areaAttribute(tabFor('/', tabs))).toBeUndefined()
    expect(areaAttribute(tabFor('/performance', tabs))).toBe('teal')
    expect(areaAttribute(undefined)).toBeUndefined()
  })
  it('knows a landing page', () => {
    expect(isLanding('/performance', tabs)).toBe(true)
    expect(isLanding('/performance/leasing', tabs)).toBe(false)
  })
})

describe('pageTitle', () => {
  it('adds the app name', () => {
    expect(pageTitle('Home')).toBe('Home · Campus Insights')
    expect(pageTitle(undefined)).toBe('Campus Insights')
  })
})
