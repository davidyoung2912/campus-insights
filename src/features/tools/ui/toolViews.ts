import { lazy, type ComponentType, type LazyExoticComponent } from 'react'
import type { ToolContext } from '../../../shared/tools/toolContext'
import type { ToolMemory } from '../../../shared/tools/toolMemory'
import type { Tool } from '../../../shared/tools/toolModel'

export interface ToolViewProps {
  context: ToolContext
  memory: ToolMemory
  tool: Tool
  /** Move to another tool in the drawer. */
  onOpenTool: (code: string) => void
}

const rowTools = lazy(() => import('./RowTools'))
const readingTool = lazy(() => import('./ReadingTool'))

/** One chunk per tool (one for the tools that follow the selection), loaded when it is first opened. */
export const TOOL_VIEWS: Readonly<Record<string, LazyExoticComponent<ComponentType<ToolViewProps>>>> = {
  calc: lazy(() => import('./CalculatorTool')),
  dates: lazy(() => import('./DatesTool')),
  working: lazy(() => import('./WorkingTool')),
  quote: lazy(() => import('./QuoteTool')),
  brief: lazy(() => import('./BriefTool')),
  notes: lazy(() => import('./NotesTool')),
  ...Object.fromEntries(['ds-method', 'ds-arrangement', 'ds-tie-out', 'ds-small-groups', 'ds-pivot', 'pack-freshness'].map((code) => [code, readingTool])),
  ...Object.fromEntries(['row-brief', 'row-history', 'list-summary', 'ticked-rows', 'chase-list', 'sort-day', 'draft-message', 'changed-since', 'question-owner', 'one-pager'].map((code) => [code, rowTools])),
}

/** Every calculating tool is drawn by this one, unless it is given a view of its own above. */
export const CALC_VIEW: LazyExoticComponent<ComponentType<ToolViewProps>> = lazy(() => import('./CalcTool'))
