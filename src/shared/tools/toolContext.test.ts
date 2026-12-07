import { describe, expect, it } from 'vitest'
import type { FilterContextData, WinstonPageData } from '../api/types'
import type { ContextSelection } from '../context/contextModel'
import { pageSubject } from './pageSubject'
import { toolContext } from './toolContext'
import { createToolMemory } from './toolMemory'

const P1 = '11111111-1111-1111-1111-111111111111'
const P2 = '22222222-2222-2222-2222-222222222222'
const page = (key: string, route: string, title: string) => ({ key, route, title }) as WinstonPageData
const pages = [page('home', '/', 'Home'), page('property', '/portfolio/properties/:propertyId', 'Property'), page('legal', '/legal', 'Legal')]
const filters = {
  regions: [{ regionId: 'r', regionName: 'North' }],
  properties: [{ propertyId: P1, propertyName: 'Alder Hall', regionId: 'r' }, { propertyId: P2, propertyName: 'Birch Court', regionId: 'r' }],
  academicYears: [{ academicYearId: 'y', academicYearCode: 'AY27', academicYearName: '2027-28' }],
  academicTerms: [],
} as unknown as FilterContextData
const selection: ContextSelection = { propertyId: P1, academicYearId: 'y', termType: 'FALL', comparison: 'NONE' }

describe('toolContext', () => {
  it('takes the scope from the context bar', () => {
    const c = toolContext({ pathname: '/', pages, selection, filters, subject: null })
    expect(c).toMatchObject({ pageKey: 'home', propertyId: P1, academicYearId: 'y', termType: 'FALL', line: 'Alder Hall · Fall 2027-28' })
  })
  it('prefers the property in the address', () => {
    const c = toolContext({ pathname: `/portfolio/properties/${P2}`, pages, selection, filters, subject: null })
    expect(c).toMatchObject({ pageKey: 'property', propertyId: P2, regionId: undefined, line: 'Birch Court · Fall 2027-28' })
  })
  it('names the page for a role with no context bar, and adds the selected record', () => {
    const subject = { type: 'vehicle', id: 'v', label: 'Fund II' } as const
    const c = toolContext({ pathname: '/legal', pages, selection: null, filters: undefined, subject })
    expect(c.line).toBe('Legal · Fund II')
    expect(c.propertyId).toBeUndefined()
    expect(c.subject).toBe(subject)
  })
})

describe('page subject', () => {
  it('is released only by whoever set the current one', () => {
    const first = pageSubject.set({ type: 'project', id: 'a', label: 'A' })
    const second = pageSubject.set({ type: 'project', id: 'b', label: 'B' })
    first()
    expect(pageSubject.get()?.id).toBe('b')
    second()
    expect(pageSubject.get()).toBeNull()
  })
})

describe('tool memory', () => {
  it('starts from the initial value and is separate for each owner', () => {
    const a = createToolMemory('FINANCE')
    a.set('calc', 1)
    expect(a.get('calc', 0)).toBe(1)
    expect(createToolMemory('LEGAL').get('calc', 0)).toBe(0)
  })
})
