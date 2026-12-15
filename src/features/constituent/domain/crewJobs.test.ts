import { describe, expect, it } from 'vitest'
import type { CrewJobData } from '../../../shared/api/types'
import { assigneeText, holdsContact, jobTone, offerText, orderJobs, placeText, queueSummary, questionSchema } from './crewJobs'
import { formatDay } from './familyTasks'

const job = (state: CrewJobData['state'], id: string): CrewJobData => ({ id, state } as CrewJobData)

describe('crew work queue words', () => {
  it('says the offer in whole days', () => {
    expect(offerText({ state: 'OFFERED', offeredUntil: '2026-12-18', declineReason: null }, formatDay)).toBe('Answer by 18 Dec 2026')
    expect(offerText({ state: 'EXPIRED', offeredUntil: '2026-12-10', declineReason: null }, formatDay)).toBe('Offer ended 10 Dec 2026')
    expect(offerText({ state: 'DECLINED', offeredUntil: '2026-12-18', declineReason: 'No one free in that window' }, formatDay)).toBe('Declined: no one free in that window')
    expect(offerText({ state: 'ACCEPTED', offeredUntil: '2026-12-18', declineReason: null }, formatDay)).toBe('Accepted')
  })

  it('tones each state', () => {
    expect(['ACCEPTED', 'OFFERED', 'DECLINED', 'EXPIRED'].map((s) => jobTone(s as CrewJobData['state']))).toEqual(['good', 'warn', 'neutral', 'bad'])
  })

  it('summarises the queue for each role', () => {
    const base = { waitingCount: 2, acceptedCount: 1, endedCount: 0, jobs: [job('OFFERED', 'a')] }
    expect(queueSummary({ ...base, roleCode: 'DISPATCHER' })).toBe('2 waiting for an answer, 1 accepted.')
    expect(queueSummary({ ...base, roleCode: 'DISPATCHER', endedCount: 3 })).toBe('2 waiting for an answer, 1 accepted, 3 ended.')
    expect(queueSummary({ ...base, roleCode: 'TECHNICIAN', jobs: [] })).toBe('No jobs are assigned to you.')
    expect(queueSummary({ ...base, roleCode: 'ADMIN', jobs: [] })).toBe('No jobs have been offered to your company.')
    expect(queueSummary({ ...base, roleCode: 'INVOICE_SUBMITTER' })).toBe('Your role does not work the queue.')
  })

  it('orders waiting first, keeping the server order within a state', () => {
    const ordered = orderJobs([job('DECLINED', 'd'), job('ACCEPTED', 'a'), job('OFFERED', 'o1'), job('EXPIRED', 'e'), job('OFFERED', 'o2')])
    expect(ordered.map((j) => j.id)).toEqual(['o1', 'o2', 'a', 'e', 'd'])
  })

  it('names the place by property and unit code and the assignee plainly', () => {
    expect(placeText({ propertyName: 'Oak Hall', unitCode: 'B-204' })).toBe('Oak Hall, unit B-204')
    expect(placeText({ propertyName: 'Oak Hall', unitCode: null })).toBe('Oak Hall')
    expect(assigneeText({ assignedTo: 'Casey', assignedToYou: true })).toBe('Assigned to you')
    expect(assigneeText({ assignedTo: 'Casey', assignedToYou: false })).toBe('Assigned to Casey')
    expect(assigneeText({ assignedTo: null, assignedToYou: false })).toBe('Not assigned yet')
  })

  it('rejects contact details in a note, as the server does', () => {
    expect(holdsContact('call me on 555 123 4567')).toBe(true)
    expect(holdsContact('write to a@b.co')).toBe(true)
    expect(holdsContact('Unit 204, floor 2, 6 beds')).toBe(false)
    expect(holdsContact('1234 56 78x')).toBe(true)
    expect(holdsContact('12 34 ab 56 78')).toBe(false)
  })

  it('checks the question form', () => {
    expect(questionSchema.safeParse({ topic: 'ACCESS', note: '' }).success).toBe(true)
    expect(questionSchema.safeParse({ topic: '', note: '' }).success).toBe(false)
    expect(questionSchema.safeParse({ topic: 'OTHER', note: '' }).success).toBe(false)
    expect(questionSchema.safeParse({ topic: 'PARTS', note: 'x'.repeat(201) }).success).toBe(false)
    expect(questionSchema.safeParse({ topic: 'PARTS', note: 'ring 07123456789' }).success).toBe(false)
  })
})
