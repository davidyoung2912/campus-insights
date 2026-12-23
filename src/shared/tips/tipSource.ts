// The tip words are a separate download for each family of pages, fetched the first time a page of that family is shown (docs/bundle-size-plan.md, BS1).
import { tipIdForPath } from './tipRules'

export type TipKind = 'insights' | 'living' | 'apps'

export interface TipSource {
  /** The tip id for an address, or null when the page has no tips. */
  idFor: (pathname: string) => string | null
  find: (id: string) => readonly string[] | undefined
}

const LOADERS: Readonly<Record<TipKind, () => Promise<TipSource>>> = {
  insights: () => import('./tipCatalogue').then((m) => ({ idFor: tipIdForPath, find: (id) => m.TIP_CATALOGUE[id] })),
  living: () => import('./livingTips').then((m) => ({ idFor: m.livingTipId, find: (id) => m.LIVING_TIP_CATALOGUE[id] })),
  // The constituent apps' pages name their own tip, so there is no address to look up.
  apps: () => import('./apps').then((m) => ({ idFor: () => null, find: m.appTips })),
}

const loaded: Partial<Record<TipKind, TipSource>> = {}
const listeners = new Set<() => void>()

export const loadedTips = (kind: TipKind): TipSource | undefined => loaded[kind]

export async function loadTips(kind: TipKind): Promise<void> {
  if (loaded[kind]) return
  loaded[kind] = await LOADERS[kind]()
  listeners.forEach((l) => l())
}

export function subscribeTipSources(listener: () => void): () => void {
  listeners.add(listener)
  return () => { listeners.delete(listener) }
}
