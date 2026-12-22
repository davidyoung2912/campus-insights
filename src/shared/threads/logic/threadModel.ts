import type { ThreadMessage } from '../../api/types'

export const MESSAGE_MAX = 2000
export const STANDS_MAX = 500

export const MESSAGE_TYPES = [
  { value: 'COMMENT', label: 'Comment' },
  { value: 'QUESTION', label: 'Question' },
  { value: 'UPDATE', label: 'Update' },
  { value: 'CONCERN', label: 'Concern' },
  { value: 'DECISION', label: 'Decision' },
  { value: 'HANDOVER', label: 'Hand-over' },
] as const

export const REACTIONS = [
  { code: 'SEEN', label: 'Seen' },
  { code: 'ON_IT', label: 'On it' },
  { code: 'DONE', label: 'Done' },
  { code: 'AGREE', label: 'Agree' },
  { code: 'DISAGREE', label: 'Disagree' },
] as const

export const typeLabel = (type: string): string => MESSAGE_TYPES.find((t) => t.value === type)?.label ?? type

export interface ThreadGroup { message: ThreadMessage; replies: ThreadMessage[] }

/** Replies sit under their message, in order. A reply whose message is older than the page shown stands on its own. */
export function groupThread(messages: readonly ThreadMessage[]): ThreadGroup[] {
  const groups = new Map<string, ThreadGroup>()
  const out: ThreadGroup[] = []
  for (const message of messages) {
    const parent = message.replyToId ? groups.get(message.replyToId) : undefined
    if (parent) { parent.replies.push(message); continue }
    const group = { message, replies: [] }
    groups.set(message.messageId, group)
    out.push(group)
  }
  return out
}

/** What stops a message being sent, or null. The server checks again. */
export function composeProblem(type: string, text: string, askedOf: string, due: string, today: string): string | null {
  if (!text.trim()) return 'Write something first.'
  if (text.trim().length > MESSAGE_MAX) return `Keep it to ${MESSAGE_MAX} characters.`
  if (type !== 'QUESTION') return null
  if (!askedOf) return 'Say who the question is for.'
  if (!due) return 'Give the date you need an answer by.'
  return due < today ? 'That date has passed.' : null
}
