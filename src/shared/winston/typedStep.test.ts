import { describe, expect, it } from 'vitest'
import { KIND_LABEL, type ProposalKind } from './proposals'
import { typedStep } from './typedStep'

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

  it('opens only what the page offers, and shares wording with the page', () => {
    expect(typedStep('Save this view', ['ANNOTATE'])).toBeNull()
    expect(typedStep('add a note', ['COMMENT_ACTION'])).toBe('COMMENT_ACTION')
    expect(typedStep('add a note', ['ANNOTATE'])).toBe('ANNOTATE')
  })
})
