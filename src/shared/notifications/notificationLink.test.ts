import { describe, expect, it } from 'vitest'
import { notificationLink, unreadBadge } from './notificationLink'

const id = '11111111-2222-3333-4444-555555555555'

describe('notificationLink', () => {
  it('opens the record each type is about', () => {
    expect(notificationLink({ typeCode: 'ACTION_ASSIGNED', relatedEntityId: id })?.to).toBe(`/work/actions/${id}`)
    expect(notificationLink({ typeCode: 'ACTION_COMMENT', relatedEntityId: id })?.to).toBe(`/work/actions/${id}`)
    expect(notificationLink({ typeCode: 'EXCEPTION', relatedEntityId: id })?.to).toBe(`/work/exceptions/${id}`)
    expect(notificationLink({ typeCode: 'ACCESS_DELEGATION', relatedEntityId: id })?.to).toBe('/me/access#sect-access-review')
    expect(notificationLink({ typeCode: 'REPORT_SHARED', relatedEntityId: id })?.to).toBe('/me/reports#sect-reports-reports')
    expect(notificationLink({ typeCode: 'EXPORT_READY' })?.to).toBe('/me/reports#sect-reports-reports')
    expect(notificationLink({ typeCode: 'EXCEPTION_SUMMARY' })?.to).toBe('/work?tab=exceptions')
    expect(notificationLink({ typeCode: 'DATA_FEED', relatedEntityId: id })?.to).toBe('/me/data-health#sect-data-health-datasets')
    expect(notificationLink({ typeCode: 'MYCROFT_FINDING', relatedEntityId: id })?.to).toBe('/findings/11111111-2222-3333-4444-555555555555')
  })
  it('never guesses: no link for an unknown type, a decision with no page, or an id that is not one', () => {
    expect(notificationLink({ typeCode: 'TARGET_DECISION', relatedEntityId: id })).toBeNull()
    expect(notificationLink({ typeCode: 'SOMETHING_NEW', relatedEntityId: id })).toBeNull()
    expect(notificationLink({ typeCode: 'EXCEPTION' })).toBeNull()
    expect(notificationLink({ typeCode: 'ACTION_ASSIGNED', relatedEntityId: '../me' })).toBeNull()
  })
})

describe('work and figure notices', () => {
  it('follow the server address only when it has the expected shape', () => {
    expect(notificationLink({ typeCode: 'BLOCKER_WAITING', targetRoute: `/work/cases/${id}` })?.to).toBe(`/work/cases/${id}`)
    expect(notificationLink({ typeCode: 'FIGURE_QUESTION', targetRoute: `/performance/properties/${id}` })?.to).toBe(`/performance/properties/${id}`)
    expect(notificationLink({ typeCode: 'BLOCKER_CLEARED', targetRoute: 'https://example.test/x' })).toBeNull()
    expect(notificationLink({ typeCode: 'CASE_ADDED', relatedEntityId: id })?.to).toBe(`/work/cases/${id}`)
  })
})

describe('unreadBadge', () => {
  it('shows nothing for none and caps a large count', () => {
    expect(unreadBadge(0)).toBeNull()
    expect(unreadBadge(7)).toBe('7')
    expect(unreadBadge(240)).toBe('99+')
  })
})

describe('note notices', () => {
  const id = '0f8fad5b-d9cb-469f-a165-70867728950e'
  it('open the note when the address names one, else the team page', () => {
    expect(notificationLink({ typeCode: 'NOTE_REPLY', targetRoute: `/me/team?propertyId=${id}&note=${id}` })?.to).toContain('&note=')
    expect(notificationLink({ typeCode: 'NOTE_MENTION', targetRoute: '/me/team?propertyId=1&note=//x' })?.to).toBe('/me/team')
  })
})

describe('review hand-offs', () => {
  it('opens the review, and only an address of that shape', () => {
    expect(notificationLink({ typeCode: 'REVIEW_HANDOFF', targetRoute: '/reviews/leads' })?.to).toBe('/reviews/leads')
    expect(notificationLink({ typeCode: 'REVIEW_HANDOFF_PRIVATE', targetRoute: 'https://example.test/reviews/leads' })).toBeNull()
  })
})
