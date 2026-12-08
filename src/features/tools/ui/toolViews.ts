import { createElement, lazy, type ComponentType, type LazyExoticComponent } from 'react'
import { BadgeCheck, Calculator, CalendarDays, Copy, PencilRuler, Sigma, StickyNote, type LucideIcon } from '../../../shared/ui/icons'
import type { ToolContext } from '../../../shared/tools/toolContext'
import type { ToolMemory } from '../../../shared/tools/toolMemory'

export interface ToolViewProps {
  context: ToolContext
  memory: ToolMemory
}

/** One chunk per tool, loaded when it is first opened. */
export const TOOL_VIEWS: Readonly<Record<string, LazyExoticComponent<ComponentType<ToolViewProps>>>> = {
  calc: lazy(() => import('./CalculatorTool')),
  dates: lazy(() => import('./DatesTool')),
  working: lazy(() => import('./WorkingTool')),
  quote: lazy(() => import('./QuoteTool')),
  brief: lazy(() => import('./BriefTool')),
  notes: lazy(() => import('./NotesTool')),
}

const TOOL_ICONS: Readonly<Record<string, LucideIcon>> = { calc: Calculator, dates: CalendarDays, working: Sigma, quote: BadgeCheck, brief: Copy, notes: StickyNote }

/** The picture beside a tool's name. Decorative: the name says what it is. */
export const ToolIcon = ({ code }: { code: string }) => createElement(TOOL_ICONS[code] ?? PencilRuler, { 'aria-hidden': true })
