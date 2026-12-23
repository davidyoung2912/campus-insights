import type { FilterContextData, WinstonPageData } from '../api/types'
import { scopeLabel, termLabel, type ContextSelection } from '../context/contextModel'
import { pageFor, routeParams } from '../pages/pageFor'
import { productForPath, type ProductId } from '../product/product'
import type { PageSubject, SubjectType } from './pageSubject'

/** What a tool starts from: the page, the scope and the selected record. Every id is a public id. Framework-free. */
export interface ToolContext {
  app?: ProductId
  persona?: string
  pageKey?: string
  /** The tab of a page that has tabs; a tool may be listed for one with `page:tab`. */
  pageTab?: string
  /** What the address names, by its route parameter (metricCode, recordId, findingId and the rest). */
  params?: Readonly<Record<string, string>>
  pageTitle?: string
  propertyId?: string
  regionId?: string
  academicYearId?: string
  termType?: string
  subject?: PageSubject
  /** The scope in words, for the drawer's header. */
  line: string
}

const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

export interface ToolContextInput {
  pathname: string
  pages: readonly WinstonPageData[]
  /** Null for a role with no context bar. */
  selection: ContextSelection | null
  filters: FilterContextData | undefined
  subject: PageSubject | null
  /** The address's query, which says which tab is open. */
  search?: string
  persona?: string | null
}

/** Pages whose tabs are separate places to the drawer, and how each reads its tab from the query (as the screen itself does). */
export const PAGE_TABS: Readonly<Record<string, { tabs: readonly string[]; open: (query: URLSearchParams) => string }>> = {
  work: { tabs: ['inbox', 'cases', 'actions', 'exceptions', 'notifications'], open: (q) => q.get('tab') ?? (q.has('view') ? 'actions' : 'inbox') },
}

/** Route parameters that name the record on the page. A property is scope, not a subject. */
const ROUTE_SUBJECTS: Readonly<Record<string, SubjectType>> = {
  actionId: 'action', exceptionId: 'exception', caseId: 'case', requestId: 'decision', incidentId: 'incident', cycleId: 'cycle', rollOutId: 'rollOut',
  announcementId: 'announcement', placeKey: 'place', threadId: 'thread', findingId: 'finding', metricCode: 'metric', recordId: 'record',
}

/** The server takes no longer choice value. */
const MAX_ID = 64

const routeSubject = (params: Readonly<Record<string, string>>): PageSubject | undefined => {
  const found = Object.entries(params).find(([name, value]) => ROUTE_SUBJECTS[name] && value.length <= MAX_ID)
  // A record page also needs to say which kind of record it is.
  return found && { type: ROUTE_SUBJECTS[found[0]]!, id: found[1], label: '', ...(found[0] === 'recordId' && params.kind ? { choices: { kind: params.kind } } : {}) }
}

/** The property in the address wins over the context bar, because it is what the person is looking at. */
export function toolContext({ pathname, pages, selection, filters, subject, search, persona }: ToolContextInput): ToolContext {
  const page = pageFor(pathname, pages)
  const params = page ? routeParams(page.route, pathname) : {}
  const fromRoute = params.propertyId
  const routeProperty = fromRoute && GUID.test(fromRoute) ? fromRoute : undefined
  const scoped = selection && routeProperty ? { ...selection, regionId: undefined, propertyId: routeProperty } : selection
  const scope = scoped && filters ? `${scopeLabel(scoped, filters)} · ${termLabel(scoped, filters)}` : page?.title ?? 'This page'
  // The reviews share one page entry; a tool names the one it belongs to.
  const review = page?.key === 'review' ? params.reviewCode : undefined
  // What the screen selected is closer to what the person means than what the address names.
  const selected = subject ?? routeSubject(params)
  return {
    app: productForPath(pathname),
    persona: persona ?? undefined,
    params,
    pageTab: page && PAGE_TABS[page.key]?.open(new URLSearchParams(search)),
    pageKey: review ? `review-${review}` : page?.key,
    pageTitle: page?.title,
    propertyId: routeProperty ?? selection?.propertyId,
    regionId: routeProperty ? undefined : selection?.regionId,
    academicYearId: selection?.academicYearId,
    termType: selection?.termType,
    subject: selected,
    line: selected?.label ? `${scope} · ${selected.label}` : scope,
  }
}
