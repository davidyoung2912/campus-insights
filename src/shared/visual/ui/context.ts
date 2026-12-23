import { createContext, useContext, useState, type KeyboardEvent } from 'react'
import { markText, STATE_GLYPHS, type Mark, type PictureData } from '../logic/model'
import { linkKey } from '../logic/select'

/** Linked highlighting: pictures on one page share the key of the item being pointed at or chosen. */
export interface VisualLink { key: string | null; setKey: (key: string | null) => void }
export const VisualLinkContext = createContext<VisualLink | null>(null)

/** The page's shared highlight, or this picture's own when no provider is around it. */
export function useVisualLink(): VisualLink {
  const shared = useContext(VisualLinkContext)
  const [key, setKey] = useState<string | null>(null)
  return shared ?? { key, setKey }
}

/** What a renderer needs to make a mark explorable. Every renderer spreads `props(mark)` on the element that stands for a mark. */
export interface MarkContext {
  data: PictureData
  props: (mark: Mark, extraClass?: string) => {
    'data-mark': string
    'aria-label': string
    'aria-pressed': boolean
    tabIndex: number
    className: string
    onClick: () => void
    onKeyDown: (e: KeyboardEvent<Element>) => void
    onFocus: () => void
    onPointerEnter: () => void
    onPointerLeave: () => void
  }
  showTarget: boolean
  showToday: boolean
}

export interface RenderProps { ctx: MarkContext }

export const glyph = (m: Mark): string => (m.state ? STATE_GLYPHS[m.state] : '')

export const stateClass = (m: Mark): string =>
  [`vis-tone--${m.state ?? 'neutral'}`, m.hidden ? 'is-hidden' : '', m.projected ? 'is-projected' : ''].filter(Boolean).join(' ')

export const sameKey = (m: Mark, key: string | null): boolean => key !== null && linkKey(m) === key

export const spoken = markText
