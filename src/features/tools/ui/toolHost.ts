import { createContext, useContext, type ComponentType } from 'react'
import type { Envelope, FilterContextData, ToolResultData, ToolRunRequest } from '../../../shared/api/types'
import type { KeyOwner } from '../../../shared/api/queryKeys'
import type { ToolContext } from '../../../shared/tools/toolContext'
import type { Tool } from '../../../shared/tools/toolModel'

export interface NextStepsProps {
  tool: Tool
  context: ToolContext
  request: ToolRunRequest
  data: ToolResultData
  asOf: string | null
  onOpenTool: (code: string) => void
}

/** What a calculating tool needs from the drawer it is in: who runs it, how, and what can follow a result. Each drawer supplies its own. */
export interface ToolHost {
  owner: KeyOwner
  /** The context bar's lists, for a tool that asks for properties. */
  filters?: FilterContextData
  run: (code: string, body: ToolRunRequest, signal?: AbortSignal) => Promise<Envelope<ToolResultData>>
  Next: ComponentType<NextStepsProps>
}

export const ToolHostContext = createContext<ToolHost | null>(null)

export function useToolHost(): ToolHost {
  const host = useContext(ToolHostContext)
  if (!host) throw new Error('useToolHost outside a tools drawer')
  return host
}
