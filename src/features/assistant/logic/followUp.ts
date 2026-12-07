/**
 * Follow-up questions: the browser keeps only the last standalone question and the property it was about, and sends them with the next one. The server decides whether the new question
 * follows on. A property named in words is matched here against the list the person can already see, so no name is looked up anywhere else. Framework-free.
 */
export interface Subject { question: string; propertyId?: string }

type Property = { propertyId: string; propertyName: string; propertyCode?: string }

const words = (s: string) => ` ${s.toLowerCase().replace(/[^a-z0-9-]+/g, ' ').trim()} `

/** The one property the text names, by code, full name or an unshared first word of its name; undefined when none or more than one. */
export function propertyNamed(text: string, properties: readonly Property[]): string | undefined {
  const said = words(text)
  const has = (s: string) => said.includes(words(s))
  const exact = properties.filter((p) => has(p.propertyName) || (!!p.propertyCode && has(p.propertyCode)))
  if (exact.length) return exact.length === 1 ? exact[0]!.propertyId : undefined
  const first = (p: Property) => p.propertyName.split(' ')[0]!
  const loose = properties.filter((p) => first(p).length >= 5 && has(first(p)) && properties.filter((o) => first(o) === first(p)).length === 1)
  return loose.length === 1 ? loose[0]!.propertyId : undefined
}

/** What goes with the next question: the last subject, with a newly named property in place of the old one. */
export const previousFor = (last: Subject | null, named: string | undefined): Subject | undefined => {
  if (!last) return undefined
  const propertyId = named ?? last.propertyId
  return { question: last.question, ...(propertyId ? { propertyId } : {}) }
}

/** The subject after an answer: a follow-up keeps the standalone question it followed, and takes the property the answer was about. */
export const subjectAfter = (last: Subject | null, asked: string, answer: { isFollowUp?: boolean; propertyId?: string }): Subject => ({
  question: answer.isFollowUp && last ? last.question : asked,
  ...(answer.propertyId ? { propertyId: answer.propertyId } : {}),
})
