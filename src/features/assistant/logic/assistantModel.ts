import type { ApiErrorCode } from '../../../shared/api/errors'
import type { AiAnswerData, AiSegment, AiSourceReference } from '../../../shared/api/types'

/** Mirrors `AiLimits.MaxQuestionChars` on the server, which is what enforces it. */
export const MAX_QUESTION_CHARS = 500

/** Questions kept on screen for one visit. They live in memory only: nothing is stored on the device or the server. */
export const MAX_TRANSCRIPT = 20

export function questionProblem(text: string): string | null {
  const t = text.trim()
  if (t.length === 0) return 'Ask a question first.'
  if (t.length > MAX_QUESTION_CHARS) return `Keep the question under ${MAX_QUESTION_CHARS} characters.`
  return null
}

export type SegmentKind = AiSegment['kind']

const LABELS: Record<SegmentKind, { label: string; tone: 'good' | 'watch' | 'info'; hint: string }> = {
  FACT_SUMMARY: { label: 'Fact', tone: 'good', hint: 'Calculated by the system from approved metrics.' },
  INTERPRETATION: { label: 'Interpretation', tone: 'watch', hint: 'The assistant’s reading of the facts. Check it before relying on it.' },
  SUGGESTED_ACTION: { label: 'Suggestion', tone: 'info', hint: 'Something you could do. You decide.' },
}

export const segmentLabel = (kind: SegmentKind) => LABELS[kind]

/** A source opens only an in-app route: a path starting with one slash. Anything else is shown as text, never linked. */
export const safeRoute = (route: string): string | null => (/^\/(?!\/)[\w\-/]*$/.test(route) ? route : null)

export function sourceKey(s: AiSourceReference): string {
  return `${s.sourceType}|${s.label}|${s.periodLabel ?? ''}`
}

/** The line under an answer: who it is about, when, and how fresh. Always shown (AI-003). */
export function groundingLine(a: AiAnswerData): string {
  const parts = [a.scopeLabel]
  if (a.asOfDate) parts.push(`as of ${a.asOfDate}`)
  parts.push(`data status ${a.dataStatus.toLowerCase()}`)
  return parts.join(' · ')
}

/** Words for a data status that should make the reader slow down. Null when the data is current. */
export function statusWarning(status: string): string | null {
  switch (status) {
    case 'CURRENT': return null
    case 'STALE': return 'The data behind this answer is out of date. Treat it as history, not as today.'
    case 'PARTIAL': return 'Some sources behind this answer are missing. The figures may be incomplete.'
    case 'UNAVAILABLE': return 'The data behind this answer is not available right now.'
    default: return 'These figures are illustrative or not yet certified. Do not treat them as final.'
  }
}

export interface Turn {
  id: string
  question: string
  answer?: AiAnswerData
  error?: string
}

/** Adds a turn and keeps only the latest few. */
export const pushTurn = (turns: readonly Turn[], turn: Turn): Turn[] => [...turns, turn].slice(-MAX_TRANSCRIPT)

export const replaceTurn = (turns: readonly Turn[], id: string, patch: Partial<Turn>): Turn[] => turns.map((t) => (t.id === id ? { ...t, ...patch } : t))

/** A plain message for a failed question, by error code. A rate limit is the assistant budget, so it uses the server's wording and says the dashboards still work. */
export function askErrorMessage(code: ApiErrorCode | undefined, message?: string): string {
  switch (code) {
    case 'rateLimited': return message && message.length > 0 ? message : 'The assistant is busy. The dashboards still work; try again shortly.'
    case 'invalid': return message && message.length > 0 ? message : 'That question is not allowed.'
    case 'forbidden': return 'Your role cannot use the assistant.'
    case 'offline': return 'You are offline. The assistant needs a connection.'
    default: return 'The assistant could not answer. The dashboards still work.'
  }
}
