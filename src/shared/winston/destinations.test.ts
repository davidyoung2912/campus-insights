import { describe, expect, it } from 'vitest'
import type { WinstonDestinationData } from '../api/types'
import { ARRIVAL_STATE, directDestination, isSafeLink, matchPlaces, placeInView } from './destinations'

const p = (pageKey: string, sectionId: string, title: string, label: string, route: string, keywords: string[] = []): WinstonDestinationData => ({ code: `${pageKey}/${sectionId}`, page: pageKey, sectionId, title, label, route, keywords })
const PLACES = [
  p('finance', 'receivables', 'Receivables and cash', 'Finance › Receivables and cash', '/finance#sect-finance-receivables', ['aging']),
  p('finance', 'variance', 'Variance and profit and loss', 'Finance › Variance and profit and loss', '/finance#sect-finance-variance', ['noi']),
  p('collections', 'chase', 'Accounts to chase', 'Collections › Accounts to chase', '/collections#sect-collections-chase', ['delinquent']),
]

describe('winston places', () => {
  it('follows only plain in-app paths with one section fragment', () => {
    expect(isSafeLink('/finance#sect-finance-variance')).toBe(true)
    expect(isSafeLink('/kpi/OCC-001')).toBe(true)
    for (const bad of ['//evil.example', 'https://evil.example', '/finance?x=1', '/a#other', 'javascript:alert(1)', '/a b']) expect(isSafeLink(bad)).toBe(false)
  })
  it('matches every typed word against label and keywords, best first', () => {
    expect(matchPlaces('receivables', PLACES).map((d) => d.code)).toEqual(['finance/receivables'])
    expect(matchPlaces('aging', PLACES)[0]?.code).toBe('finance/receivables')
    expect(matchPlaces('chase accounts', PLACES)[0]?.code).toBe('collections/chase')
    expect(matchPlaces('zz', PLACES)).toEqual([])
  })
  it('treats only a "take me there" phrase as a direct request', () => {
    expect(directDestination('Take me to receivables', PLACES)[0]?.route).toBe('/finance#sect-finance-receivables')
    expect(directDestination('please go to the variance section', PLACES)[0]?.route).toBe('/finance#sect-finance-variance')
    expect(directDestination('show me receivables', PLACES)).toEqual([])
    expect(directDestination('What is receivables aging?', PLACES)).toEqual([])
  })
  it('finds the place for the section in view, only on its own page', () => {
    expect(placeInView(PLACES, 'finance', 'finance', 'variance')?.code).toBe('finance/variance')
    expect(placeInView(PLACES, 'collections', 'finance', 'variance')).toBeNull()
    expect(placeInView(PLACES, 'finance', 'finance', null)).toBeNull()
  })
  it('carries no data in the arrival state', () => { expect(Object.keys(ARRIVAL_STATE)).toEqual(['winstonArrival']) })
})
