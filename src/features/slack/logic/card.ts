/** Turns the stored Block Kit JSON into what the simulated screen draws. It shows what would have been sent, and nothing it does not understand. */
export interface CardView {
  header: string
  lines: { label: string; value: string }[]
  notes: string[]
  links: { label: string; to: string }[]
  /** Buttons that change something: pressing one sends it to the receiver. */
  actions: { label: string; actionId: string }[]
}

/** A channel's messages as threads: newest first at the top level, replies under their message in the order they came. A reply whose message is not shown stands alone. */
export function threads<T extends { messageId: string; replyTo?: string | null }>(newestFirst: readonly T[]): { message: T; replies: T[] }[] {
  const shown = new Set(newestFirst.map((m) => m.messageId))
  const under = (m: T): boolean => !!m.replyTo && shown.has(m.replyTo)
  return newestFirst.filter((m) => !under(m)).map((message) => ({ message, replies: newestFirst.filter((r) => r.replyTo === message.messageId).reverse() }))
}

interface Text { text?: unknown }
interface Block { type?: unknown; text?: Text; elements?: (Text & { text?: unknown; url?: unknown; action_id?: unknown })[] }

const unescape = (s: string): string => s.replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&amp;/g, '&')
const textOf = (t: unknown): string => (typeof t === 'string' ? unescape(t) : '')

/** Only a path inside this app is followed; an absolute address keeps its path. */
export function linkPath(url: unknown): string | null {
  if (typeof url !== 'string') return null
  const path = url.replace(/^https?:\/\/[^/]+/i, '')
  return path.startsWith('/') && !path.startsWith('//') ? path : null
}

export function cardView(blocks: string): CardView {
  const view: CardView = { header: '', lines: [], notes: [], links: [], actions: [] }
  let parsed: unknown
  try { parsed = JSON.parse(blocks) } catch { return view }
  if (!Array.isArray(parsed)) return view
  for (const b of parsed as Block[]) {
    if (b.type === 'header') view.header = textOf(b.text?.text)
    else if (b.type === 'section') {
      for (const line of textOf(b.text?.text).split('\n')) {
        const m = /^\*(.+?):\*\s*(.*)$/.exec(line)
        if (line) view.lines.push(m ? { label: m[1]!, value: m[2]! } : { label: '', value: line })
      }
    } else if (b.type === 'context') view.notes.push(...(b.elements ?? []).map((e) => textOf(e.text)).filter(Boolean))
    else if (b.type === 'actions') {
      for (const e of b.elements ?? []) {
        const to = linkPath(e.url)
        const label = textOf((e.text as Text | undefined)?.text)
        if (to) view.links.push({ label, to })
        else if (typeof e.action_id === 'string' && e.url === undefined) view.actions.push({ label, actionId: e.action_id })
      }
    }
  }
  return view
}

export const SEVERITY_CHOICES = [
  { value: 'LOW', label: 'Low and above' },
  { value: 'MEDIUM', label: 'Medium and above' },
  { value: 'HIGH', label: 'High and above' },
  { value: 'CRITICAL', label: 'Critical only' },
]

export const FAULTS = [
  { code: 'RATE_LIMIT', label: 'Rate limit' },
  { code: 'OUTAGE', label: 'Outage' },
  { code: 'TIMEOUT', label: 'No answer' },
  { code: 'REVOKED_TOKEN', label: 'Revoked token' },
  { code: 'DUPLICATE_DELIVERY', label: 'Press delivered twice' },
  { code: 'BAD_SIGNATURE', label: 'Press badly signed' },
  { code: 'OLD_TIMESTAMP', label: 'Press too old' },
]

export const words = (code: string): string => (code.charAt(0) + code.slice(1).toLowerCase()).replace(/_/g, ' ')
