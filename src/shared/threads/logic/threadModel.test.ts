import { describe, expect, it } from 'vitest'
import type { ThreadMessage } from '../../api/types'
import { composeProblem, groupThread, MESSAGE_MAX, typeLabel } from './threadModel'

const message = (messageId: string, replyToId?: string): ThreadMessage => ({
  messageId, replyToId, type: 'COMMENT', authorName: 'A', text: 't', createdAtUtc: '2026-12-22T10:00:00Z', edited: false, withdrawn: false, mine: false, openQuestion: false, reactions: [],
})

describe('threads', () => {
  it('puts replies under their message and keeps an orphaned reply on its own', () => {
    const groups = groupThread([message('1'), message('2'), message('3', '1'), message('4', 'gone')])
    expect(groups.map((g) => [g.message.messageId, g.replies.map((r) => r.messageId)])).toEqual([['1', ['3']], ['2', []], ['4', []]])
  })

  it('wants a person and a date on a question', () => {
    expect(composeProblem('COMMENT', 'hello', '', '', '2026-12-22')).toBeNull()
    expect(composeProblem('COMMENT', '  ', '', '', '2026-12-22')).not.toBeNull()
    expect(composeProblem('COMMENT', 'a'.repeat(MESSAGE_MAX + 1), '', '', '2026-12-22')).not.toBeNull()
    expect(composeProblem('QUESTION', 'who?', '', '2026-12-23', '2026-12-22')).not.toBeNull()
    expect(composeProblem('QUESTION', 'who?', 'u', '', '2026-12-22')).not.toBeNull()
    expect(composeProblem('QUESTION', 'who?', 'u', '2026-12-21', '2026-12-22')).not.toBeNull()
    expect(composeProblem('QUESTION', 'who?', 'u', '2026-12-22', '2026-12-22')).toBeNull()
  })

  it('names the types', () => {
    expect(typeLabel('HANDOVER')).toBe('Hand-over')
  })
})
