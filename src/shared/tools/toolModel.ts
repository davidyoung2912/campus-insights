/**
 * The tool drawer's registry and selectors (docs/tool-drawer-plan.md, T0). Framework-free. Permissions decide whether a tool is offered; personas and pages only decide where it is
 * listed, and are not a security control. The registry here holds the page instruments that run in the browser; the calculating tools are listed by the server.
 */
import type { ServerTool, ToolInputSpec } from '../api/types'
import type { SubjectType } from './pageSubject'
import { TOOL_KIND_WORDS, categoryOf } from './toolCategory'


/** PAGE rearranges what is already on screen; CALC applies a business rule on the server. */
export type ToolKind = 'PAGE' | 'CALC'

export type ToolNeed = 'property' | 'academicYear' | 'subject'

export interface Tool {
  code: string
  title: string
  summary: string
  kind: ToolKind
  /** Every one is required. */
  permissions: readonly string[]
  /** Persona codes that see it under "For your role"; 'any' is an everyday tool. */
  personas: readonly string[] | 'any'
  /** Page catalogue keys that list it under "On this page"; `page:tab` for one tab of a page. */
  pages: readonly string[]
  /** Kinds of selected record it works on; a picker key in `choices` counts too. It is listed first while one is selected. */
  subjects?: readonly SubjectType[]
  /** What it cannot work without. A missing need is asked for, never guessed. */
  needs: readonly ToolNeed[]
  /** Calculating tools only: what the form asks for, and how many properties are to be chosen. */
  inputs?: readonly ToolInputSpec[]
  minProperties?: number
  maxProperties?: number
  /** The pickers it offers, by key; a page selection of the same kind starts one. */
  choices?: readonly string[]
}

/** A server tool in the drawer's own shape. It asks for whatever it lacks itself, so it has no needs here. */
export const calcTools = (listed: readonly ServerTool[]): Tool[] => listed.map((t) => ({ ...t, kind: 'CALC' as const, needs: [] }))

export const PAGE_TOOLS: readonly Tool[] = [
  { code: 'calc', title: 'Calculator', summary: 'Sums, percent of, percent change and points, with a memory and a tape.', kind: 'PAGE', permissions: [], personas: 'any', pages: [], needs: [] },
  { code: 'dates', title: 'Term clock', summary: 'Days and weeks to term start and move-in, and date arithmetic.', kind: 'PAGE', permissions: [], personas: 'any', pages: [], needs: [] },
  { code: 'working', title: 'Show the working', summary: 'What is behind a headline figure: its sums, target, definition and standing.', kind: 'PAGE', permissions: [], personas: 'any', pages: [], needs: [] },
  { code: 'quote', title: 'Can I quote this?', summary: 'Anything stale, missing or not certified on this page.', kind: 'PAGE', permissions: [], personas: 'any', pages: [], needs: [] },
  { code: 'brief', title: 'Copy a briefing', summary: 'This page’s headline figures as plain text for a message or an agenda.', kind: 'PAGE', permissions: [], personas: 'any', pages: [], needs: [] },
  { code: 'notes', title: 'Notes here', summary: 'Read and add notes on the property in view.', kind: 'PAGE', permissions: ['PORTFOLIO.READ'], personas: 'any', pages: [], needs: ['property'] },
]

/** The tools the apps with no Insights workspace offer (Living, Family, Crew, Leasing, Connect): the Everyday tools that need no page figures or permissions. */
export const APP_TOOL_CODES: readonly string[] = ['calc', 'dates']
export const appTools = (): Tool[] => PAGE_TOOLS.filter((t) => APP_TOOL_CODES.includes(t.code))

export const offeredTools = (tools: readonly Tool[], permissions: readonly string[]): Tool[] => tools.filter((t) => t.permissions.every((p) => permissions.includes(p)))

export type ToolGroupKey = 'subject' | 'page' | 'pinned' | 'recent' | 'role' | 'everyday' | 'other'

export interface ToolGroup {
  key: ToolGroupKey
  title: string
  tools: Tool[]
}

/** In the order the drawer shows them. */
const GROUP_TITLES: Readonly<Record<ToolGroupKey, string>> = { subject: 'For this row', page: 'On this page', pinned: 'Pinned', recent: 'Recent', role: 'For your role', everyday: 'Everyday', other: 'All other tools' }

/** Groups that start folded. */
export const FOLDED_AT_FIRST: readonly ToolGroupKey[] = ['other']

/** A group lists this many before "Show all". */
export const GROUP_SHOWS = 5

export interface GroupOptions {
  pageKey?: string
  pageTab?: string
  persona: string | null
  pinned?: readonly string[]
  recent?: readonly string[]
  /** The kind of record selected on the page. */
  subject?: SubjectType
}

/** Sorts offered tools into the drawer's groups. A tool is listed once, in the first group that claims it; empty groups are left out. */
export function groupTools(tools: readonly Tool[], { pageKey, pageTab, persona, pinned = [], recent = [], subject }: GroupOptions): ToolGroup[] {
  const here = pageKey ? [pageKey, ...(pageTab ? [`${pageKey}:${pageTab}`] : [])] : []
  const groupOf = (t: Tool): ToolGroupKey => {
    if (subject && (t.subjects?.includes(subject) || t.choices?.includes(subject))) return 'subject'
    if (t.pages.some((p) => here.includes(p))) return 'page'
    if (pinned.includes(t.code)) return 'pinned'
    if (recent.includes(t.code)) return 'recent'
    if (t.personas === 'any') return 'everyday'
    return persona && t.personas.includes(persona) ? 'role' : 'other'
  }
  return (Object.keys(GROUP_TITLES) as ToolGroupKey[])
    .map((key) => ({ key, title: GROUP_TITLES[key], tools: tools.filter((t) => groupOf(t) === key) }))
    .filter((g) => g.tools.length > 0)
}

/** The filter box: every typed word must appear in the title, the summary or the words for what the tool does. */
export function filterTools(tools: readonly Tool[], text: string): Tool[] {
  const words = text.toLowerCase().split(/\s+/).filter(Boolean)
  return tools.filter((t) => words.every((w) => `${t.title} ${t.summary} ${TOOL_KIND_WORDS[categoryOf(t.code)]}`.toLowerCase().includes(w)))
}

const NEED_PROMPTS: Readonly<Record<ToolNeed, string>> = {
  property: 'Pick a property to use this tool.',
  academicYear: 'Pick an academic year to use this tool.',
  subject: 'Open or select a record on the page to use this tool.',
}

/** What to ask for before the tool can start, if anything. */
export function missingNeed(tool: Tool, has: Readonly<Partial<Record<ToolNeed, unknown>>>): string | null {
  const need = tool.needs.find((n) => !has[n])
  return need ? NEED_PROMPTS[need] : null
}
