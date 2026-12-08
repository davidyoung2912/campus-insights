import type { FilterContextData, WinstonPageData } from '../api/types'
import { scopeLabel, termLabel, type ContextSelection } from '../context/contextModel'
import { pageFor, routeParam } from '../pages/pageFor'
import type { PageSubject } from './pageSubject'

/** What a tool starts from: the page, the scope and the selected record. Every id is a public id. Framework-free. */
export interface ToolContext {
  pageKey?: string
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
}

/** The property in the address wins over the context bar, because it is what the person is looking at. */
export function toolContext({ pathname, pages, selection, filters, subject }: ToolContextInput): ToolContext {
  const page = pageFor(pathname, pages)
  const fromRoute = page ? routeParam(page.route, pathname, 'propertyId') : undefined
  const routeProperty = fromRoute && GUID.test(fromRoute) ? fromRoute : undefined
  const scoped = selection && routeProperty ? { ...selection, regionId: undefined, propertyId: routeProperty } : selection
  const scope = scoped && filters ? `${scopeLabel(scoped, filters)} · ${termLabel(scoped, filters)}` : page?.title ?? 'This page'
  // The reviews share one page entry; a tool names the one it belongs to.
  const review = page?.key === 'review' ? routeParam(page.route, pathname, 'reviewCode') : undefined
  return {
    pageKey: review ? `review-${review}` : page?.key,
    pageTitle: page?.title,
    propertyId: routeProperty ?? selection?.propertyId,
    regionId: routeProperty ? undefined : selection?.regionId,
    academicYearId: selection?.academicYearId,
    termType: selection?.termType,
    subject: subject ?? undefined,
    line: subject?.label ? `${scope} · ${subject.label}` : scope,
  }
}
