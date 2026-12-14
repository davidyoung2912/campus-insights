import { describe, expect, it } from 'vitest'
import { KIND_LABEL, type ProposalKind } from './proposals'
import { typedDetails, typedStep } from './typedStep'

const all = Object.keys(KIND_LABEL) as ProposalKind[]

describe('typed requests', () => {
  it.each([
    ['Save this view', 'SAVE_VIEW'],
    ['please download this table', 'EXPORT_TABLE'],
    ['Can you export the property NOI table?', 'EXPORT_TABLE'],
    ['Create an action', 'CREATE_ACTION'],
    ['create actions for these exceptions', 'BULK_ACTIONS'],
    ['Mark all my notifications as read', 'MARK_NOTIFICATIONS_READ'],
    ['submit this report', 'SUBMIT_REPORT'],
    ['change the due date', 'UPDATE_ACTION'],
  ])('%s opens %s', (text, kind) => expect(typedStep(text, all)).toBe(kind))

  it.each(['How do I save a view?', 'What actions are overdue?', 'Why is NOI off?', 'approve this report', 'publish the forecast'])('%s stays a question', (text) => expect(typedStep(text, all)).toBeNull())

  it('fills the title or note from what else was typed', () => {
    expect(typedDetails('ANNOTATE', 'Add a note: Chased the vendor')).toEqual({ text: 'Chased the vendor' })
    expect(typedDetails('CREATE_ACTION', 'create an action: "Call the vendor: today"')).toEqual({ title: 'Call the vendor: today' })
    expect(typedDetails('SAVE_VIEW', 'save this view as West region')).toEqual({ title: 'West region' })
    expect(typedDetails('UPDATE_EXCEPTION', 'resolve this exception: fixed on site')).toEqual({ text: 'fixed on site', statusCode: 'RESOLVED' })
    expect(typedDetails('SAVE_VIEW', 'save this view')).toEqual({})
    expect(typedDetails('COMMENT_ACTION', 'add a comment as discussed')).toEqual({})
  })

  it('opens the table set-up for a request to sort, keep or hide, and keeps the sentence as the request', () => {
    expect(typedStep('sort by cost, highest first', ['TABLE_VIEW'])).toBe('TABLE_VIEW')
    expect(typedStep('please only late ones', ['TABLE_VIEW'])).toBe('TABLE_VIEW')
    expect(typedStep('sort by cost', ['SAVE_VIEW'])).toBeNull()
    expect(typedStep('save this view', ['SAVE_VIEW', 'TABLE_VIEW'])).toBe('SAVE_VIEW')
    expect(typedDetails('TABLE_VIEW', ' Sort by cost, save as Costly ')).toEqual({ text: 'Sort by cost, save as Costly' })
  })

  it('opens only what the page offers, and shares wording with the page', () => {
    expect(typedStep('Save this view', ['ANNOTATE'])).toBeNull()
    expect(typedStep('add a note', ['COMMENT_ACTION'])).toBe('COMMENT_ACTION')
    expect(typedStep('add a note', ['ANNOTATE'])).toBe('ANNOTATE')
  })
})
