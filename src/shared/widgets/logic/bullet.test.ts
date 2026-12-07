import { describe, expect, it } from 'vitest'
import { bulletRows, hasBulletData } from './bullet'

const s = { id: 'a', name: 'Occupancy', unit: 'PERCENT', points: [{ x: 'p1', y: 0.92, target: 0.95, label: 'Bay Court' }, { x: 'p2', y: 0.97, target: 0.95, label: 'Oak Hall' }, { x: 'p3', y: null, target: 0.95, label: 'Elm' }, { x: 'p4', y: 0.5, label: 'Pine' }] }

describe('bullet rows', () => {
  it('scales values and targets together and says under or over in words', () => {
    const r = bulletRows(s)
    expect(r[0].text).toBe('Bay Court: 92.0% against a target of 95.0% (3.0 pp under).')
    expect(r[1].text).toContain('over')
    expect(r[0].valueAt).toBeLessThan(r[0].targetAt as number)
    expect(r[1].valueAt).toBeGreaterThan(r[1].targetAt as number)
    expect(r[0].ofTarget).toBeCloseTo(0.9684, 3)
  })
  it('puts four ordered bands around the target and none without one', () => {
    const r = bulletRows(s)
    expect(r[0].bands).toHaveLength(4)
    expect([...r[0].bands].sort((a, b) => a - b)).toEqual(r[0].bands)
    expect(r[3].bands).toEqual([])
    expect(r[3].text).toContain('no target')
  })
  it('does not turn a missing value into zero', () => {
    const r = bulletRows(s)[2]
    expect(r.value).toBeNull()
    expect(r.text).toBe('Elm: no value.')
  })
  it('detects usable data', () => {
    expect(hasBulletData(s)).toBe(true)
    expect(hasBulletData({ id: 'x', name: 'x', points: [{ x: 'a', y: 1 }] })).toBe(false)
    expect(hasBulletData(undefined)).toBe(false)
    expect(bulletRows(undefined)).toEqual([])
  })
})
