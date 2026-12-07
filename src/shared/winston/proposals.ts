import type { DashboardPage } from '../api/endpoints'
import type { WinstonPageData, WinstonProposalParams, WinstonProposalRequest } from '../api/types'
import { reportModule } from '../widgets/logic/exportModel'

/**
 * The client half of Winston's proposals (Winston everywhere, X2 and X3). The server says which kinds a page offers and checks each one; this module only works out the starting
 * values from the page the person is on. Confirming always calls the existing endpoint with the person's own token. Framework-free, so it is tested in node.
 */
export type ProposalKind = WinstonProposalRequest['kind']

export const KIND_LABEL: Record<ProposalKind, string> = {
  OPEN_VIEW: 'Open a view',
  OPEN_APPROVAL: 'Open the review screen',
  ANNOTATE: 'Add a note',
  CREATE_ACTION: 'Draft an action',
  COMMENT_ACTION: 'Comment on this action',
  UPDATE_EXCEPTION: 'Update this exception',
  ADD_MEETING_ITEM: 'Add this view to a meeting pack',
  SAVE_VIEW: 'Save this view',
  EXPORT_TABLE: 'Download a table',
  CREATE_REPORT_DRAFT: 'Start a report draft',
}

/** The dashboard behind a page that has tables to export and filters to save. */
const PAGE_DASHBOARD: Record<string, DashboardPage> = { performance: 'leasing', finance: 'finance', facilities: 'facilities', marketing: 'marketing', procurement: 'procurement' }

export const isKind = (k: string): k is ProposalKind => Object.hasOwn(KIND_LABEL, k)

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/** The public ids a route carries, matched against the page's own route pattern. Anything that is not a GUID is ignored. */
export function routeIds(pattern: string, pathname: string): Pick<WinstonProposalParams, 'actionId' | 'exceptionId' | 'propertyId'> {
  const p = pattern.split('/').filter(Boolean)
  const q = pathname.split('/').filter(Boolean)
  const ids: Record<string, string> = {}
  if (p.length === q.length) {
    p.forEach((seg, i) => {
      const value = q[i]!
      if ((seg === ':actionId' || seg === ':exceptionId' || seg === ':propertyId') && GUID.test(value)) ids[seg.slice(1)] = value
    })
  }
  return ids
}

/** The starting values for a kind on this page, or null when the page does not carry what the kind needs. Text fields start empty or with the page's own title; the person edits them. */
export function seedFor(kind: ProposalKind, page: Pick<WinstonPageData, 'key' | 'route' | 'title'>, pathname: string): WinstonProposalParams | null {
  const ids = routeIds(page.route, pathname)
  const dashboard = PAGE_DASHBOARD[page.key]
  switch (kind) {
    case 'COMMENT_ACTION':
      return ids.actionId ? { actionId: ids.actionId, text: '' } : null
    case 'UPDATE_EXCEPTION':
      return ids.exceptionId ? { exceptionId: ids.exceptionId, statusCode: 'IN_PROGRESS', text: '' } : null
    case 'ANNOTATE':
      return ids.propertyId ? { propertyId: ids.propertyId, text: '' } : null
    case 'CREATE_ACTION':
      return { ...(ids.exceptionId ? { exceptionId: ids.exceptionId } : {}), ...(ids.propertyId ? { propertyId: ids.propertyId } : {}), title: '' }
    case 'ADD_MEETING_ITEM':
      return page.route.includes(':') ? null : { route: page.route, title: page.title }
    case 'SAVE_VIEW':
      return dashboard ? { title: page.title, moduleCode: reportModule(dashboard) } : null
    case 'EXPORT_TABLE':
      return dashboard ? { dashboard } : null
    case 'CREATE_REPORT_DRAFT':
      return dashboard ? { dashboard, title: `${page.title} report` } : null
    default:
      return null
  }
}

/** Kinds with a title to edit, and kinds that act on one table of the page. */
export const TITLED: readonly ProposalKind[] = ['CREATE_ACTION', 'ADD_MEETING_ITEM', 'SAVE_VIEW', 'CREATE_REPORT_DRAFT']
export const TABLED: readonly ProposalKind[] = ['EXPORT_TABLE', 'CREATE_REPORT_DRAFT']

/** What is still missing before the step can be checked, in words, or null when it can. The server checks again; this only saves a round trip. */
export function missingField(kind: ProposalKind, p: WinstonProposalParams): string | null {
  if ((kind === 'COMMENT_ACTION' || kind === 'ANNOTATE') && !p.text?.trim()) return kind === 'ANNOTATE' ? 'Write the note.' : 'Write the comment.'
  if (TITLED.includes(kind) && !p.title?.trim()) return 'Give it a title.'
  if (TABLED.includes(kind) && !p.widgetKey) return 'Choose a table.'
  return null
}

/** Optional text left blank is not sent. */
export function cleanParams(p: WinstonProposalParams): WinstonProposalParams {
  return Object.fromEntries(Object.entries(p).filter(([, v]) => typeof v !== 'string' || v.trim() !== '').map(([k, v]) => [k, typeof v === 'string' ? v.trim() : v])) as WinstonProposalParams
}
