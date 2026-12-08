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

/** One chunk per tool, loaded when it is first opened. */
export const TOOL_VIEWS: Readonly<Record<string, LazyExoticComponent<ComponentType<ToolViewProps>>>> = {
  calc: lazy(() => import('./CalculatorTool')),
  dates: lazy(() => import('./DatesTool')),
  working: lazy(() => import('./WorkingTool')),
  quote: lazy(() => import('./QuoteTool')),
  brief: lazy(() => import('./BriefTool')),
  notes: lazy(() => import('./NotesTool')),
}

/** Every calculating tool is drawn by this one, unless it is given a view of its own above. */
export const CALC_VIEW: LazyExoticComponent<ComponentType<ToolViewProps>> = lazy(() => import('./CalcTool'))
