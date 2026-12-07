import type { FilterContextData } from '../api/types'
import { reconcile, type Comparison, type ContextSelection } from './contextModel'

/** The filters a saved view stores for the context bar's selection: public ids and codes only, nothing empty. */
export function filterFromSelection(selection: ContextSelection): Record<string, string> {
  const filter: Record<string, string> = { termType: selection.termType, comparison: selection.comparison }
  if (selection.regionId) filter.regionId = selection.regionId
  if (selection.propertyId) filter.propertyId = selection.propertyId
  if (selection.academicYearId) filter.academicYearId = selection.academicYearId
  return filter
}

/**
 * The selection a saved view asks for, brought into line with what this user may choose now (a property that has since left their scope, or a year that is gone, is dropped by
 * `reconcile`). Keys the view does not carry keep the current choice.
 */
export function selectionFromFilter(filter: Readonly<Record<string, string>>, current: ContextSelection, data: FilterContextData): ContextSelection {
  const comparison: Comparison = filter.comparison === 'NONE' || filter.comparison === 'PRIOR_YEAR' ? filter.comparison : current.comparison
  return reconcile({ regionId: filter.regionId, propertyId: filter.propertyId, academicYearId: filter.academicYearId ?? current.academicYearId, termType: filter.termType ?? current.termType, comparison }, data)
}

/** Where each saved-view module lives in the app. */
const MODULE_ROUTES: Readonly<Record<string, string>> = {
  LEASING: '/performance', OCCUPANCY: '/performance', FINANCE: '/finance', FACILITIES: '/facilities', MARKETING: '/marketing', PROCUREMENT: '/procurement', DEVELOPMENT: '/development', PARTNERSHIPS: '/partnerships', PORTFOLIO: '/',
}
export const MODULES: readonly { value: string; label: string }[] = [
  { value: 'PORTFOLIO', label: 'Portfolio' }, { value: 'LEASING', label: 'Leasing' }, { value: 'OCCUPANCY', label: 'Occupancy' },
  { value: 'FINANCE', label: 'Finance' }, { value: 'FACILITIES', label: 'Facilities' }, { value: 'MARKETING', label: 'Marketing' }, { value: 'PROCUREMENT', label: 'Procurement' }, { value: 'DEVELOPMENT', label: 'Projects' }, { value: 'PARTNERSHIPS', label: 'Partners' },
]
export const moduleRoute = (moduleCode: string): string => MODULE_ROUTES[moduleCode] ?? '/'
export const moduleLabel = (moduleCode: string): string => MODULES.find((m) => m.value === moduleCode)?.label ?? moduleCode
