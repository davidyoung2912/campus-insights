import { describe, expect, it } from 'vitest'
import { deliveryText, minutesToTime, settingsRequest, timeToMinutes } from './noticeSettings'

describe('notice settings', () => {
  it('converts quiet hours both ways and refuses nonsense', () => {
    expect(minutesToTime(1320)).toBe('22:00')
    expect(timeToMinutes('07:30')).toBe(450)
    expect(timeToMinutes('25:00')).toBeNull()
    expect(minutesToTime(null)).toBe('')
  })
  it('saves only the choices that were made', () => {
    expect(settingsRequest({ '*': 'DAILY', ACTION_MENTION: '' }, '', '')).toEqual({ preferences: [{ kindCode: '*', channelCode: 'EMAIL', modeCode: 'DAILY' }], quietStartMinute: null, quietEndMinute: null })
  })
  it('keeps the email and Slack choices apart', () => {
    expect(settingsRequest({ '*': 'OFF' }, '', '', { '*': 'DAILY' }).preferences).toEqual([
      { kindCode: '*', channelCode: 'EMAIL', modeCode: 'OFF' },
      { kindCode: '*', channelCode: 'SLACK', modeCode: 'DAILY' },
    ])
  })
  it('says a simulated delivery was not sent', () => {
    expect(deliveryText({ name: 'A', eventLabel: 'E', occurredAtUtc: '2026-12-14T09:00:00Z', channelCode: 'EMAIL', outcomeCode: 'SENT', simulated: true, reasonCode: 'OWNER' })).toBe('Email: sent (simulated, not sent)')
  })
})
