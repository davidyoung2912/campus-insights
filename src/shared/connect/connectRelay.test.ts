import { describe, expect, it } from 'vitest'
import { freshnessTone, linkTitleProblem, noticeProvenance, relayNoteProblem, relaySummary, toIsoInstant, urlProblem } from './connectRelay'

describe('link address', () => {
  it('accepts a plain https address of a named site', () => {
    expect(urlProblem('https://housing.valley.example.edu/contact')).toBeNull()
    expect(urlProblem('  https://dining.valley.example.edu/plans?term=fall  ')).toBeNull()
  })
  it.each([
    ['', 'Give the address'],
    ['http://housing.valley.example.edu', 'secure'],
    ['https://user:pw@housing.valley.example.edu', 'sign-in'],
    ['https://housing.valley.example.edu:8443/x', 'port'],
    ['https://10.0.0.1/x', 'IP'],
    ['https://localhost/x', 'IP'],
    ['https://[::1]/x', 'IP'],
    ['https://housing valley.example.edu', 'spaces'],
    ['housing.valley.example.edu', 'full web address'],
    ['javascript:alert(1)', 'secure'],
  ])('refuses %s', (value, part) => {
    expect(urlProblem(value)).toContain(part)
  })
  it('limits the length', () => {
    expect(urlProblem('https://a.example.edu/' + 'x'.repeat(300))).toContain('at most')
  })
})

describe('titles and notes', () => {
  it('needs a title of at most 80 characters', () => {
    expect(linkTitleProblem(' ')).toBe('Give it a title.')
    expect(linkTitleProblem('x'.repeat(81))).toContain('80')
    expect(linkTitleProblem('Dining')).toBeNull()
  })
  it('needs the source wording, without an address or link', () => {
    expect(relayNoteProblem('')).toContain('wording')
    expect(relayNoteProblem('Go to https://example.edu')).toContain('links')
    expect(relayNoteProblem('Mail alerts@example.edu')).toContain('links')
    expect(relayNoteProblem('x'.repeat(201))).toContain('200')
    expect(relayNoteProblem('Hot water is off in the east wing.')).toBeNull()
  })
})

describe('words', () => {
  it('turns a local date-time into an instant, or null', () => {
    expect(toIsoInstant('')).toBeNull()
    expect(toIsoInstant('not a date')).toBeNull()
    expect(toIsoInstant('2026-12-14T09:30')).toMatch(/^2026-12-1[45]T/)
  })
  it('says where a notice came from', () => {
    const t = noticeProvenance({ source: "The university's alert system", issuedAtUtc: '2026-12-14T09:30:00Z', relayedAtUtc: '2026-12-14T10:00:00Z' })
    expect(t).toContain("From the university's alert system.")
    expect(t).toContain('Issued')
    expect(t).toContain('Passed on')
  })
  it('marks a recent relay apart from an earlier one', () => {
    expect(freshnessTone('CURRENT')).toBe('watch')
    expect(freshnessTone('EARLIER')).toBe('neutral')
  })
  it('summarises, and says plainly when nothing is shared', () => {
    expect(relaySummary({ notices: [], links: [] })).toContain('Nothing is shared')
    const n = { id: 'a' } as never
    expect(relaySummary({ notices: [n], links: [] })).toBe('1 emergency notice.')
    expect(relaySummary({ notices: [n, n], links: [n] })).toBe('2 emergency notices and 1 link.')
  })
})
