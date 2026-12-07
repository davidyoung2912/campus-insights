import { lazy, type ComponentType, type LazyExoticComponent } from 'react'
import type { ToolContext } from '../../../shared/tools/toolContext'
import type { ToolMemory } from '../../../shared/tools/toolMemory'

export interface ToolViewProps {
  context: ToolContext
  memory: ToolMemory
}

/** One chunk per tool, loaded when it is first opened. */
export const TOOL_VIEWS: Readonly<Record<string, LazyExoticComponent<ComponentType<ToolViewProps>>>> = {
  calc: lazy(() => import('./CalculatorTool')),
}
