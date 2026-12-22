/** Turns the stored Block Kit JSON into what the simulated screen draws. It shows what would have been sent, and nothing it does not understand. */
export interface CardLink { label: string; to: string }

export interface CardView {
  header: string
  /** A line of a section; `links` are the `<address|words>` ones in it, inside this app only. */
  lines: { label: string; value: string; links?: CardLink[] }[]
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
      for (const line of (typeof b.text?.text === 'string' ? b.text.text : '').split('\n').map(unescape)) {
        if (!line) continue
        const links: CardLink[] = []
        const words = line.replace(/<([^<>|]+)\|([^<>]+)>/g, (_, url: string, label: string) => {
          const to = linkPath(url)
          if (to) links.push({ label, to })
          return ''
        }).trim()
        const m = /^\*(.+?):\*\s*(.*)$/.exec(words)
        view.lines.push({ ...(m ? { label: m[1]!, value: m[2]! } : { label: '', value: words }), ...(links.length ? { links } : {}) })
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

export interface ModalField {
  id: string
  label: string
  kind: 'select' | 'text' | 'date'
  options: { value: string; label: string }[]
  multiline: boolean
  maxLength?: number
  initial: string
  optional: boolean
}

export interface ModalView {
  title: string
  /** Null for a view with only words and Close. */
  submit: string | null
  close: string
  fields: ModalField[]
  notes: CardView['lines']
}

interface Element { type?: unknown; options?: { text?: Text; value?: unknown }[]; multiline?: unknown; max_length?: unknown; initial_value?: unknown }
interface ViewJson { title?: Text; submit?: Text; close?: Text; blocks?: (Block & { block_id?: unknown; label?: Text; element?: Element; optional?: unknown })[] }

const parse = (json: string): unknown => {
  try { return JSON.parse(json) } catch { return null }
}

/** A stored modal as a form. Null when it is not one. */
export function modalView(json: string): ModalView | null {
  const view = parse(json) as ViewJson | null
  if (!view || !Array.isArray(view.blocks)) return null
  const fields: ModalField[] = []
  const notes: CardView['lines'] = []
  for (const b of view.blocks) {
    if (b.type === 'input' && typeof b.block_id === 'string' && b.element) {
      const e = b.element
      fields.push({
        id: b.block_id,
        label: textOf(b.label?.text),
        kind: e.type === 'static_select' ? 'select' : e.type === 'datepicker' ? 'date' : 'text',
        options: (e.options ?? []).map((o) => ({ value: typeof o.value === 'string' ? o.value : '', label: textOf(o.text?.text) })),
        multiline: e.multiline === true,
        ...(typeof e.max_length === 'number' ? { maxLength: e.max_length } : {}),
        initial: typeof e.initial_value === 'string' ? e.initial_value : '',
        optional: b.optional === true,
      })
    } else notes.push(...cardView(JSON.stringify([b])).lines)
  }
  return { title: textOf(view.title?.text), submit: view.submit ? textOf(view.submit.text) : null, close: textOf(view.close?.text) || 'Close', fields, notes }
}

/** App Home is a list of blocks, drawn like a card. */
export function homeView(json: string): CardView {
  const view = parse(json) as { blocks?: unknown } | null
  return cardView(JSON.stringify(view?.blocks ?? []))
}

/** The words shown under the links of a message, from what chat.unfurl was given. */
export function previewLines(json: string): string[] {
  const unfurls = parse(json) as Record<string, { blocks?: unknown }> | null
  if (!unfurls || typeof unfurls !== 'object') return []
  return Object.values(unfurls).flatMap((u) => cardView(JSON.stringify(u.blocks ?? [])).lines.map((l) => l.value))
}

export const SHORTCUTS = [
  { id: 'add_to_campus_one', label: 'Add to Campus One' },
  { id: 'make_follow_up', label: 'Make a follow-up' },
  { id: 'raise_heads_up', label: 'Raise a heads-up' },
]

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
