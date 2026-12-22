import { describe, expect, it } from 'vitest'
import type { RequestData, TouchpointItemData } from '../../../shared/api/types'
import { searchRecords } from './recordSearch'

const update = { id: 'u1', kind: 'NOTICE', status: 'SEEN', title: 'Water off on Tuesday', body: 'Plumbing work in your building.' } as TouchpointItemData
const request = { id: 'r1', categoryLabel: 'Heating', description: 'The radiator is cold.' } as RequestData

describe('searchRecords', () => {
  it('finds nothing for an empty search', () => {
    expect(searchRecords('  ', [update], [request], '/living/daily/fix/track')).toEqual([])
  })
  it('finds an update and links to it', () => {
    expect(searchRecords('water', [update], [], undefined)[0]?.route).toBe('/living/updates/u1')
  })
  it('lists a repair only where the tracking page is in the navigation', () => {
    expect(searchRecords('radiator', [], [request], '/living/daily/fix/track')[0]?.title).toBe('Repair: Heating')
    expect(searchRecords('radiator', [], [request], undefined)).toEqual([])
  })
})
