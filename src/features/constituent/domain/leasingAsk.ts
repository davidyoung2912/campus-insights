import { z } from 'zod'
import type { LeasingAnswerData } from '../../../shared/api/types'
import { phoneOk } from './leasingBrowse'

/**
 * Campus Leasing questions (LSG3): framework-free. The answers are fixed text from the server (LeasingAnswerRules.cs); this only filters them by topic and words, turns the page a
 * answer points to into a route, and gives the hand-off form the checks the server repeats (LeasingAnswerRules.Check).
 */

export interface AnswerFilter { topic: string; text: string }
export const EMPTY_ANSWER_FILTER: AnswerFilter = { topic: '', text: '' }

/** Answers in the chosen topic whose question or text holds every typed word. No ranking and no guessing: a word either appears or does not. */
export function filterAnswers(list: readonly LeasingAnswerData[], f: AnswerFilter): LeasingAnswerData[] {
  const words = f.text.toLowerCase().split(/\s+/).filter(Boolean)
  return list.filter((a) => (f.topic === '' || a.topic === f.topic) && words.every((w) => (a.question + ' ' + a.answer).toLowerCase().includes(w)))
}

/** The route a page name stands for. The server sends a name, never a route. */
export function nextPageRoute(page: string | null | undefined): string | null {
  switch (page) {
    case 'search': return '/leasing'
    case 'property': return '/leasing/property'
    case 'tour': return '/leasing/tour'
    case 'apply': return '/leasing/apply'
    default: return null
  }
}

export const nextPageLabel = (page: string | null | undefined): string =>
  page === 'search' ? 'Find a place' : page === 'property' ? 'See a property' : page === 'tour' ? 'Book a tour' : page === 'apply' ? 'See about applying' : ''

/** "3 answers", "1 answer", or what to do when none match. */
export function answerCount(shown: number): string {
  return shown === 0 ? 'No approved answer matches. Ask a person below.' : `${shown} ${shown === 1 ? 'answer' : 'answers'}`
}

export const NOTE_MAX = 300

export const questionSchema = z.object({
  topic: z.string().min(1, 'Choose what your question is about.'),
  propertyId: z.string(),
  note: z.string().max(NOTE_MAX, `Use at most ${NOTE_MAX} characters.`).refine((v) => !/[^@\s]+@[^@\s]+\.[^@\s]{2,}/.test(v), 'Leave contact details out of the note. Use the email field.'),
  givenName: z.string().trim().min(1, 'Enter your first name.').max(80, 'Use at most 80 characters.'),
  email: z.string().trim().email('Enter a valid email address.').max(254, 'Use at most 254 characters.'),
  phone: z.string().trim(),
  followUp: z.enum(['EMAIL', 'PHONE', 'NONE'], { message: 'Choose how you would like us to follow up.' }),
  consent: z.boolean().refine((v) => v, 'Tick the box to say we may use your details to reply.'),
}).superRefine((v, ctx) => {
  if (v.phone !== '' && !phoneOk(v.phone)) ctx.addIssue({ code: 'custom', path: ['phone'], message: 'Enter a phone number with seven to fifteen digits, or leave it empty.' })
  else if (v.followUp === 'PHONE' && v.phone === '') ctx.addIssue({ code: 'custom', path: ['phone'], message: 'Enter a phone number we can call, or choose email.' })
})

export type QuestionValues = z.infer<typeof questionSchema>

export const EMPTY_QUESTION: QuestionValues = { topic: '', propertyId: '', note: '', givenName: '', email: '', phone: '', followUp: 'EMAIL', consent: false }

/** "12 of 300", for the note's counter. */
export const noteCounter = (note: string): string => `${note.length} of ${NOTE_MAX}`

/** The server's per-field messages for this form, first message per field. */
export function serverQuestionErrors(fieldErrors: Readonly<Record<string, readonly string[]>> | undefined): Partial<Record<keyof QuestionValues | 'challenge', string>> {
  const out: Partial<Record<keyof QuestionValues | 'challenge', string>> = {}
  if (!fieldErrors) return out
  for (const key of ['topic', 'note', 'givenName', 'email', 'phone', 'followUp', 'consent', 'challenge'] as const) {
    const m = fieldErrors[key]?.[0] ?? fieldErrors[key.toLowerCase()]?.[0]
    if (m) out[key] = m
  }
  return out
}

/** The pages of the Ask tab that draw real data. */
export const ASK_LIVE_PAGES: readonly string[] = ['leasing/ask/questions', 'leasing/ask/person']
