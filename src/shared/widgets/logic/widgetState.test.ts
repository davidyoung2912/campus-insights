import { describe, expect, it } from 'vitest'
import { copyFor, showsData, stateFor } from './widgetState'

describe('stateFor', () => {
  it('covers loading, error and access', () => {
    expect(stateFor({ fetch: 'pending' })).toBe('loading')
    expect(stateFor({ fetch: 'error', errorCode: 'server' })).toBe('error')
    expect(stateFor({ fetch: 'error', errorCode: 'forbidden' })).toBe('unauthorized')
    expect(stateFor({ fetch: 'error', errorCode: 'notFound' })).toBe('unauthorized')
  })
  it('lets empty beat a status label but not an unavailable envelope', () => {
    expect(stateFor({ fetch: 'success', isEmpty: true, dataStatus: 'STALE' })).toBe('empty')
    expect(stateFor({ fetch: 'success', isEmpty: true, dataStatus: 'UNAVAILABLE' })).toBe('error')
  })
  it('maps the data status', () => {
    expect(stateFor({ fetch: 'success', dataStatus: 'CURRENT' })).toBe('ready')
    expect(stateFor({ fetch: 'success', dataStatus: 'STALE' })).toBe('stale')
    expect(stateFor({ fetch: 'success', dataStatus: 'PARTIAL' })).toBe('partial')
    expect(stateFor({ fetch: 'success', dataStatus: 'ILLUSTRATIVE' })).toBe('illustrative')
    expect(stateFor({ fetch: 'success', dataStatus: 'UNCERTIFIED' })).toBe('ready')
  })
  it('knows which states keep values on screen', () => {
    expect(['ready', 'stale', 'partial', 'illustrative'].every((s) => showsData(s as never))).toBe(true)
    expect(['loading', 'empty', 'error', 'unauthorized'].some((s) => showsData(s as never))).toBe(false)
  })
  it('has copy for each replacing state and offers retry only where it can help', () => {
    expect(copyFor('ready')).toBeNull()
    expect(copyFor('empty')?.retry).toBe(false)
    expect(copyFor('unauthorized')?.retry).toBe(false)
    expect(copyFor('error', 'offline')?.title).toBe('You are offline')
    expect(copyFor('error', 'invalid')?.retry).toBe(false)
    expect(copyFor('error', 'server')?.retry).toBe(true)
  })
})
