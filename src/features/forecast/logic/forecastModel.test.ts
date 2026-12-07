import { describe, expect, it } from 'vitest'
import type { ForecastVersionData } from '../../../shared/api/types'
import { beds, canCreate, percent, rangeText, versionActions, waitingFor } from './forecastModel'

const v = (statusCode: ForecastVersionData['statusCode'], isAuthor: boolean): ForecastVersionData => ({
  versionId: '11111111-1111-1111-1111-111111111111', modelCode: 'LEASING_PACE', subjectCode: 'FALL:2027-28', versionNumber: 1, statusCode, asOfDate: '2026-12-07', isAuthor,
  createdAtUtc: '2026-12-07T10:00:00Z', label: statusCode,
})

describe('forecast model', () => {
  it('formats absent values as n/a, never zero', () => {
    expect(percent(undefined)).toBe('n/a')
    expect(percent(0.855)).toBe('85.5%')
    expect(beds(null)).toBe('n/a')
    expect(beds(1234.4)).toBe('1,234')
  })
  it('describes a range, or says there is none', () => {
    expect(rangeText(undefined, 5, String)).toBe('no range')
    expect(rangeText(2, 2, String)).toBe('2')
    expect(rangeText(2, 5, String)).toBe('2 to 5')
  })
  it('never offers review or publish to the author', () => {
    const all = ['FORECAST.MANAGE', 'FORECAST.PUBLISH']
    expect(versionActions(v('DRAFT', true), all)).toEqual(['discard'])
    expect(versionActions(v('REVIEWED', true), all)).toEqual(['discard'])
    expect(versionActions(v('DRAFT', false), all)).toEqual(['review'])
    expect(versionActions(v('REVIEWED', false), all)).toEqual(['publish'])
  })
  it('offers nothing on a published version or without the permission', () => {
    expect(versionActions(v('PUBLISHED', false), ['FORECAST.PUBLISH', 'FORECAST.MANAGE'])).toEqual([])
    expect(versionActions(v('DRAFT', false), [])).toEqual([])
  })
  it('says what a version is waiting for', () => {
    expect(waitingFor(v('DRAFT', true), [])).toMatch(/someone else/)
    expect(waitingFor(v('DRAFT', false), ['FORECAST.PUBLISH'])).toBeNull()
    expect(waitingFor(v('PUBLISHED', false), [])).toBeNull()
  })
  it('creating needs manage and leasing read', () => {
    expect(canCreate(['FORECAST.MANAGE'])).toBe(false)
    expect(canCreate(['FORECAST.MANAGE', 'LEASING.READ'])).toBe(true)
  })
})
