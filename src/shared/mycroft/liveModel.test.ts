import { describe, expect, it } from 'vitest'
import { CHANGE_KINDS, CURSOR_POLL_LONG_DOWN_MS, CURSOR_POLL_MS, HINT_NAMES, RECONNECT_MS, canReadFindings, cursorPollDelay, gapLine, hubUrl, mayConnect, needsFreshToken, parseFindingHint, reconnectDelay, refreshFor, toastFor, tokenExpiresAtMs } from './liveModel'

const ID = 'f0000000-0000-0000-0000-000000000001'
const token = (exp: number) => `h.${btoa(JSON.stringify({ exp })).replace(/=+$/, '')}.s`

describe('hints', () => {
  it('accepts a finding id and a known kind and nothing else', () => {
    expect(parseFindingHint({ findingId: ID, kind: 'FINDING_OPENED' })).toEqual({ findingId: ID, kind: 'FINDING_OPENED' })
    expect(parseFindingHint({ findingId: ID, kind: 'FINDING_OPENED', title: 'x' })).toEqual({ findingId: ID, kind: 'FINDING_OPENED' })
    expect(parseFindingHint({ findingId: 'not-a-guid', kind: 'FINDING_OPENED' })).toBeNull()
    expect(parseFindingHint({ findingId: ID, kind: 'SOMETHING_ELSE' })).toBeNull()
    expect(parseFindingHint(null)).toBeNull()
    expect(parseFindingHint('text')).toBeNull()
  })
  it('names a refresh for every hint', () => {
    for (const h of HINT_NAMES) expect(refreshFor(h).length).toBeGreaterThan(0)
    expect(refreshFor('findingChanged')).toContain('finding')
    expect(refreshFor('notificationCreated')).toEqual(['notifications'])
  })
  it('says something only for the changes that deserve a line', () => {
    expect(CHANGE_KINDS.filter((k) => toastFor(k) !== null)).toEqual(['FINDING_OPENED', 'FINDING_WORSENED', 'FINDING_RECOVERED', 'FINDING_ASSIGNED'])
    expect(toastFor('FINDING_COMMENTED')).toBeNull()
  })
  it('sums up a gap in one sentence', () => {
    expect(gapLine(0)).toBeNull()
    expect(gapLine(1)).toBe('One finding changed while you were away.')
    expect(gapLine(4)).toBe('4 findings changed while you were away.')
  })
})

describe('connection', () => {
  it('puts the hub beside the REST routes', () => {
    expect(hubUrl('/api/v1')).toBe('/hubs/mycroft')
    expect(hubUrl('https://api.example.test/api/v1/')).toBe('https://api.example.test/hubs/mycroft')
  })
  it('backs off and then holds at the last delay', () => {
    expect(reconnectDelay(0)).toBe(0)
    expect(reconnectDelay(2)).toBe(5000)
    expect(reconnectDelay(99)).toBe(RECONNECT_MS.at(-1))
    expect(reconnectDelay(-3)).toBe(0)
  })
  it('polls the cursor every minute, and faster after a long outage', () => {
    expect(cursorPollDelay(0)).toBe(CURSOR_POLL_MS)
    expect(cursorPollDelay(4 * 60_000)).toBe(CURSOR_POLL_MS)
    expect(cursorPollDelay(6 * 60_000)).toBe(CURSOR_POLL_LONG_DOWN_MS)
  })
  it('reads a token expiry and asks for a fresh token inside the last minute', () => {
    const now = 1_800_000_000_000
    expect(tokenExpiresAtMs(token(1_800_000_600))).toBe(1_800_000_600_000)
    expect(tokenExpiresAtMs('garbage')).toBeNull()
    expect(tokenExpiresAtMs(null)).toBeNull()
    expect(needsFreshToken(token(1_800_000_600), now)).toBe(false)
    expect(needsFreshToken(token(1_800_000_030), now)).toBe(true)
    expect(needsFreshToken(token(1_799_999_000), now)).toBe(true)
    expect(needsFreshToken(null, now)).toBe(true)
  })
  it('connects staff who read findings or administer data, never a resident', () => {
    expect(mayConnect({ accessDomain: 'EMPLOYEE', permissions: ['MYCROFT.READ'] })).toBe(true)
    expect(mayConnect({ accessDomain: 'PLATFORM_ADMIN', permissions: ['ADMIN.DATA'] })).toBe(true)
    expect(mayConnect({ accessDomain: 'EMPLOYEE', permissions: ['PORTFOLIO.READ'] })).toBe(false)
    expect(mayConnect({ accessDomain: 'RESIDENT', permissions: ['MYCROFT.READ'] })).toBe(false)
    expect(mayConnect(undefined)).toBe(false)
    expect(canReadFindings(['MYCROFT.READ'])).toBe(true)
    expect(canReadFindings(['ADMIN.DATA'])).toBe(false)
  })
})
