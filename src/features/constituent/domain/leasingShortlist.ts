/**
 * Campus Leasing device shortlist (LSG9): framework-free. A visitor keeps places (with a label and a note) and floor plans to compare without leaving any details; it stays on this device
 * until they choose to add the places to a verified account. Only public property ids, names and the person's own words are kept.
 */

export const MAX_PLACES = 5
export const MAX_COMPARE = 3
export const LABEL_MAX = 40
export const NOTE_MAX = 300

export interface ShortPlace { propertyId: string; name: string; label: string; note: string }
export interface ShortPlan { propertyId: string; planCode: string }
export interface Shortlist { places: readonly ShortPlace[]; plans: readonly ShortPlan[] }

export const EMPTY_SHORTLIST: Shortlist = { places: [], plans: [] }

const isText = (x: unknown): x is string => typeof x === 'string'

/** Reads what was stored. Anything unexpected is dropped rather than trusted. */
export function parseShortlist(raw: string | null): Shortlist {
  if (!raw) return EMPTY_SHORTLIST
  try {
    const v = JSON.parse(raw) as { places?: unknown; plans?: unknown }
    const places = (Array.isArray(v.places) ? v.places : [])
      .filter((p): p is ShortPlace => !!p && isText(p.propertyId) && isText(p.name) && isText(p.label) && isText(p.note))
      .slice(0, MAX_PLACES)
    const plans = (Array.isArray(v.plans) ? v.plans : [])
      .filter((p): p is ShortPlan => !!p && isText(p.propertyId) && isText(p.planCode))
      .slice(0, MAX_COMPARE)
    return { places, plans }
  } catch {
    return EMPTY_SHORTLIST
  }
}

export const hasPlace = (s: Shortlist, propertyId: string): boolean => s.places.some((p) => p.propertyId === propertyId)
export const hasPlan = (s: Shortlist, plan: ShortPlan): boolean => s.plans.some((p) => p.propertyId === plan.propertyId && p.planCode === plan.planCode)

/** Keeps or drops a place. A full list is left as it is. */
export function togglePlace(s: Shortlist, propertyId: string, name: string): Shortlist {
  if (hasPlace(s, propertyId)) return { ...s, places: s.places.filter((p) => p.propertyId !== propertyId) }
  if (s.places.length >= MAX_PLACES) return s
  return { ...s, places: [...s.places, { propertyId, name, label: '', note: '' }] }
}

export const setPlaceText = (s: Shortlist, propertyId: string, label: string, note: string): Shortlist =>
  ({ ...s, places: s.places.map((p) => (p.propertyId === propertyId ? { ...p, label: label.slice(0, LABEL_MAX), note: note.slice(0, NOTE_MAX) } : p)) })

/** Adds or removes a floor plan from the comparison. A full comparison is left as it is. */
export function togglePlan(s: Shortlist, plan: ShortPlan): Shortlist {
  if (hasPlan(s, plan)) return { ...s, plans: s.plans.filter((p) => !(p.propertyId === plan.propertyId && p.planCode === plan.planCode)) }
  if (s.plans.length >= MAX_COMPARE) return s
  return { ...s, plans: [...s.plans, plan] }
}
