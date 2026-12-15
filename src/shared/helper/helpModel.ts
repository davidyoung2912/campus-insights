/**
 * Hudson's help (Campus Living, Family, Crew, Leasing and Connect). Framework-free. Hudson answers a typed question from the fixed help text of the app the person is in: it picks the
 * topics whose words best match the question and shows their own text. Nothing is sent anywhere, no account data is read and nothing is generated, so an answer can only say what the
 * help already says. Where nothing matches, it says so and points to the topics it does have.
 */
export interface HelpTopic {
  id: string
  title: string
  text: string
  /** Where to go for it, a route inside the app. */
  route?: string
  /** Extra words that should find this topic. */
  keywords?: readonly string[]
}

export interface HelpAnswer {
  matches: readonly HelpTopic[]
}

export const MAX_QUESTION_CHARS = 200
export const MAX_MATCHES = 3

const STOP = new Set(['the', 'and', 'for', 'with', 'what', 'where', 'when', 'how', 'who', 'why', 'can', 'does', 'did', 'are', 'was', 'this', 'that', 'there', 'about', 'from', 'into', 'you', 'your', 'have', 'has', 'get', 'out', 'any', 'not', 'but', 'its', 'it', 'is', 'to', 'of', 'in', 'on', 'my', 'me', 'do', 'i', 'a', 'an', 'or', 'be', 'at', 'as', 'we', 'our', 'please', 'tell', 'show', 'need', 'want', 'know', 'find', 'see'])

/** Lower-case words without common endings, so "payments" finds "payment". */
export function words(text: string): string[] {
  return text.toLowerCase().split(/[^a-z0-9]+/).filter((w) => w.length > 1 && !STOP.has(w)).map((w) => (w.length > 4 && w.endsWith('s') && !w.endsWith('ss') ? w.slice(0, -1) : w))
}

export function questionProblem(question: string): string | null {
  const q = question.trim()
  if (!q) return 'Type a question first.'
  if (q.length > MAX_QUESTION_CHARS) return `Keep the question under ${MAX_QUESTION_CHARS} characters.`
  return null
}

/** The topics that best match, best first; none when no word of the question is in any topic. A title or keyword match counts double. */
export function answerFor(question: string, topics: readonly HelpTopic[], max = MAX_MATCHES): HelpAnswer {
  const asked = [...new Set(words(question))]
  if (asked.length === 0) return { matches: [] }
  const scored = topics.map((t, order) => {
    const head = new Set(words(`${t.title} ${(t.keywords ?? []).join(' ')}`))
    const body = new Set(words(t.text))
    const score = asked.reduce((n, w) => n + (head.has(w) ? 2 : 0) + (body.has(w) ? 1 : 0), 0)
    return { t, score, order }
  }).filter((s) => s.score > 0)
  scored.sort((a, b) => b.score - a.score || a.order - b.order)
  return { matches: scored.slice(0, max).map((s) => s.t) }
}
