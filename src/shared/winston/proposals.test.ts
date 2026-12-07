import { describe, expect, it } from 'vitest'
import { cleanParams, isKind, missingField, priorityFor, routeIds, seedFor } from './proposals'

const id = '11111111-2222-3333-4444-555555555555'

describe('report, action and meeting steps', () => {
  it('say what is still missing', () => {
    expect(missingField('SUBMIT_REPORT', {})).toBe('Choose a report.')
    expect(missingField('UPDATE_ACTION', { actionId: 'a' })).toBe('Change the status, the due date or the owner.')
    expect(missingField('ADD_MEETING_ITEM', { title: 'Finance', route: '/finance' })).toBe('Choose a meeting pack.')
    expect(missingField('RECORD_MEETING', { packId: 'p' })).toBe('Choose a meeting pack and the date it was held.')
  })
})

describe('later steps', () => {
  it('say what is still missing', () => {
    expect(missingField('PARTNER_ISSUE', { title: 'Late' })).toBe('Choose an agreement.')
    expect(missingField('GATE_EVIDENCE', { title: 'Permit', projectId: 'p', gateId: 'g' })).toBe('Give the document reference code.')
    expect(missingField('BULK_ACTIONS', { exceptionIds: [] })).toBe('Tick at least one exception.')
    expect(missingField('RESET_HOME', {})).toBeNull()
    expect(priorityFor('HIGH')).toBe('HIGH')
    expect(priorityFor('WATCH')).toBe('MEDIUM')
  })
})

describe('proposal seeds', () => {
  it('takes public ids from the route only when they are GUIDs', () => {
    expect(routeIds('/work/actions/:actionId', `/work/actions/${id}`)).toEqual({ actionId: id })
    expect(routeIds('/work/actions/:actionId', '/work/actions/42')).toEqual({})
    expect(routeIds('/work', `/work/actions/${id}`)).toEqual({})
  })
  it('offers a kind only when the page carries what it needs', () => {
    const action = { key: 'work-action', route: '/work/actions/:actionId', title: 'Action' }
    expect(seedFor('COMMENT_ACTION', action, `/work/actions/${id}`)).toEqual({ actionId: id, text: '' })
    expect(seedFor('UPDATE_EXCEPTION', action, `/work/actions/${id}`)).toBeNull()
    expect(seedFor('ADD_MEETING_ITEM', action, `/work/actions/${id}`)).toBeNull()
    const finance = { key: 'finance', route: '/finance', title: 'Finance' }
    expect(seedFor('ADD_MEETING_ITEM', finance, '/finance')).toEqual({ route: '/finance', title: 'Finance' })
    expect(seedFor('SAVE_VIEW', finance, '/finance')).toEqual({ title: 'Finance', moduleCode: 'FINANCE' })
    expect(seedFor('EXPORT_TABLE', finance, '/finance')).toEqual({ dashboard: 'finance' })
    expect(seedFor('EXPORT_TABLE', action, `/work/actions/${id}`)).toBeNull()
    expect(missingField('EXPORT_TABLE', { dashboard: 'finance' })).toBe('Choose a table.')
  })
  it('names what is missing and drops blank optional text', () => {
    expect(missingField('COMMENT_ACTION', { actionId: id, text: ' ' })).toBe('Write the comment.')
    expect(missingField('UPDATE_EXCEPTION', { exceptionId: id, statusCode: 'RESOLVED' })).toBeNull()
    expect(cleanParams({ exceptionId: id, statusCode: 'RESOLVED', text: '  ' })).toEqual({ exceptionId: id, statusCode: 'RESOLVED' })
  })
  it('knows its own kinds and nothing that decides', () => {
    expect(isKind('ANNOTATE')).toBe(true)
    expect(isKind('APPROVE_REPORT')).toBe(false)
    expect(isKind('toString')).toBe(false)
  })
})
