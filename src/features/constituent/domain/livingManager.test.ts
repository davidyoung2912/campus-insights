import { describe, expect, it } from 'vitest'
import { capacityOf, long, minuteOf, percentText } from './livingManager'

describe('community manager input rules', () => {
  it('reads a time of day and refuses anything else', () => {
    expect(minuteOf('19:30')).toBe(1170)
    expect(minuteOf('24:00')).toBeNull()
    expect(minuteOf('')).toBeNull()
  })

  it('treats an empty capacity as no limit and refuses a bad one', () => {
    expect(capacityOf('')).toBeNull()
    expect(capacityOf('30')).toBe(30)
    expect(capacityOf('0')).toBeUndefined()
    expect(capacityOf('2.5')).toBeUndefined()
  })

  it('counts words only, not surrounding space', () => {
    expect(long('  ab  ', 3)).toBe(false)
  })

  it('never shows a missing share as zero', () => {
    expect(percentText(null)).toBe('Unavailable')
    expect(percentText(0)).toBe('0%')
  })
})
