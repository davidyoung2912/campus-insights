import { createContext, useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useLocation } from 'react-router'
import { useLatest } from '../hooks/useLatest'
import { useWide } from '../hooks/useWide'
import { createToolMemory, type ToolMemory } from './toolMemory'
import { isToolsShortcut } from './toolsShortcut'

export interface ToolsDrawerProps { memory: ToolMemory; onClose: () => void }

/** Draws the drawer of the apps without an Insights workspace. The app root supplies it (a feature cannot be imported by `shared/`), so every frame shares one. */
export const ToolsDrawerContext = createContext<((props: ToolsDrawerProps) => ReactNode) | null>(null)

type Kind = 'tools' | 'help'

/**
 * The one right-hand slot of Campus Living, Family, Crew, Leasing and Connect, shared by Tools and Hudson (opening one replaces the other), with the tools' memory (in memory only,
 * gone when the frame goes) and Alt+T. Tools docked beside the page on wide screens stay open from page to page; as a dialog they close on navigation, and Hudson always does,
 * because his help belongs to the page it was opened on.
 */
export function useToolsSlot() {
  const location = useLocation()
  const wide = useWide()
  const [panel, setPanel] = useState<{ kind: Kind; at: string; topic?: string } | null>(null)
  const [memory] = useState(() => createToolMemory(null))
  const shown: Kind | null = panel && (panel.at === location.key || (wide && panel.kind === 'tools')) ? panel.kind : null
  const toggle = useCallback(() => setPanel(shown === 'tools' ? null : { kind: 'tools', at: location.key }), [shown, location.key])
  const toggleHelp = useCallback(() => setPanel(shown === 'help' ? null : { kind: 'help', at: location.key }), [shown, location.key])
  const close = useCallback(() => setPanel(null), [])
  /** Opens the helper on one of its topics ("Ask about this" on a picture). */
  const openHelp = useCallback((topic: string) => setPanel({ kind: 'help', at: location.key, topic }), [location.key])
  const helpTopic = panel?.topic
  const shortcut = useLatest(toggle)
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      const typing = e.target instanceof HTMLElement && (e.target.isContentEditable || e.target.matches('input, textarea, select'))
      if (!isToolsShortcut(e, typing) || document.querySelector('[aria-modal="true"]')) return
      e.preventDefault()
      shortcut()
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [shortcut])
  return useMemo(() => ({ open: shown === 'tools', helpOpen: shown === 'help', helpTopic, toggle, toggleHelp, openHelp, close, memory }), [shown, helpTopic, toggle, toggleHelp, openHelp, close, memory])
}

export type ToolsSlot = ReturnType<typeof useToolsSlot>
