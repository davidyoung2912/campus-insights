import type { WinstonDestinationData } from '../api/types'

/**
 * Winston's places (navigation plan): the server lists the pages and sections a person may be sent to, with the route it built. This module only matches typed words against that list and
 * checks a route is a plain in-app path before it is followed. It builds no route of its own. Framework-free.
 */

/** A route the app may follow from a link beside an answer: a plain path with at most one section fragment (#sect-page-section). */
export const isSafeLink = (route: string): boolean => /^\/(?!\/)[A-Za-z0-9/-]*(#sect-[a-z0-9-]+)?$/.test(route)

/** Router state a Winston link carries, so the section it opens can say who pointed there. It holds no data. */
export const ARRIVAL_STATE = { winstonArrival: true } as const

const STOP = new Set(['the', 'my', 'a', 'an', 'page', 'section', 'screen', 'tab', 'me', 'to', 'of', 'on', 'for', 'in'])
/** Starting value, untuned: what fits under an answer without crowding it. */
export const MAX_MATCHES = 3

const words = (text: string): string[] => text.toLowerCase().split(/[^a-z0-9&]+/).filter((w) => w && !STOP.has(w))

/** Phrases that mean "take me there" and nothing else, so they go straight to the place; "show me" or "open" could be asking about a figure and go to Winston as a question. */
const DIRECT = /^(?:(?:please|can you|could you|winston,?) )*(?:go to|take me to|jump to|navigate to|bring me to) /i

const haystack = (d: WinstonDestinationData): string => `${d.label} ${d.keywords.join(' ')}`.toLowerCase()

const rank = (d: WinstonDestinationData, ws: string[]): number => ws.filter((w) => d.title.toLowerCase().includes(w)).length * 2 + ws.filter((w) => d.label.toLowerCase().includes(w)).length

/** Places whose label or keywords hold every word, best first. */
export function matchPlaces(text: string, places: readonly WinstonDestinationData[], max = MAX_MATCHES): WinstonDestinationData[] {
  const ws = words(text)
  if (ws.length === 0 || ws.join('').length < 3) return []
  return places.filter((d) => ws.every((w) => haystack(d).includes(w))).toSorted((a, b) => rank(b, ws) - rank(a, ws)).slice(0, max)
}

/** "Take me to receivables": the places a direct request names; empty when the text is not one. */
export function directDestination(text: string, places: readonly WinstonDestinationData[]): WinstonDestinationData[] {
  const m = DIRECT.exec(text.trim().replace(/[?.!]+$/, ''))
  return m ? matchPlaces(text.trim().slice(m[0].length), places) : []
}

/** The destination a page's section code names, for the section currently in view. */
export const placeInView = (places: readonly WinstonDestinationData[], pageKey: string, anchorPage: string | undefined, sectionId: string | null | undefined): WinstonDestinationData | null =>
  sectionId && anchorPage ? places.find((d) => d.page === pageKey && d.sectionId === sectionId && d.route.includes(`#sect-${anchorPage}-${sectionId}`)) ?? null : null
