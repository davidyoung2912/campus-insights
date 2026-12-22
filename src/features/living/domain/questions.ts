import { answerFor, questionProblem, type HelpTopic } from '../../../shared/helper/helpModel'

/**
 * The guided question finder (LVP2): a short list of approved answers, each leading to a page of the app or to a person. It is not an assistant: it matches words and writes nothing.
 * A page the resident's lease stage does not have is not linked, and the answer says who to ask.
 */
interface Question { id: string; question: string; answer: string; page?: string; person: string }

export const QUESTIONS: readonly Question[] = [
  { id: 'q-repair', question: 'Something in my home is broken', answer: 'Report it with where it is and how urgent it is.', page: 'report', person: 'the front desk' },
  { id: 'q-track', question: 'Where is my repair?', answer: 'Each request shows its stage, messages and when it last changed.', page: 'track', person: 'the front desk' },
  { id: 'q-lock', question: 'I am locked out or my key does not work', answer: 'Go to the front desk with your photo card. This app cannot unlock a door.', page: 'keys', person: 'the front desk' },
  { id: 'q-parcel', question: 'My parcel is missing or damaged', answer: 'Open your packages and report the problem on the parcel.', page: 'packages', person: 'the front desk' },
  { id: 'q-book', question: 'How do I book a study room or the gym?', answer: 'Pick a time under amenity booking. A full time has a waitlist.', page: 'amenities', person: 'the front desk' },
  { id: 'q-guest', question: 'Can a friend stay over?', answer: 'Make a guest pass with their first name and the nights.', page: 'guests', person: 'the property office' },
  { id: 'q-pay', question: 'What do I owe and when?', answer: 'Your balance lists each charge and its due date. Paying happens in the property portal.', page: 'balance', person: 'the property office' },
  { id: 'q-events', question: 'What is happening in the building?', answer: 'Events shows what is on and lets you take a place.', page: 'events', person: 'the community team' },
]

export function questionTopics(pages: readonly { key: string; route: string }[]): HelpTopic[] {
  return QUESTIONS.map((q) => {
    const route = pages.find((p) => p.key === q.page)?.route
    return { id: q.id, title: q.question, text: route ? q.answer : `${q.answer} Ask ${q.person}.`, route }
  })
}

/** With nothing typed, the first few questions; otherwise the ones that match. */
export function findQuestions(query: string, pages: readonly { key: string; route: string }[], max = 4): readonly HelpTopic[] {
  const topics = questionTopics(pages)
  if (query.trim() === '') return topics.slice(0, max)
  return questionProblem(query) ? [] : answerFor(query, topics, max).matches
}
