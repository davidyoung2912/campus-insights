import { http } from '../auth/instance'
import type { Envelope, ServerToolList, ToolResultData, ToolRunRequest } from './types'

/** The tool routes of one app audience; `route` comes from shared/tools/appToolRoute.ts. */
export const listAppTools = (route: string, signal?: AbortSignal) => http.get<Envelope<ServerToolList>>(route, { signal })
export const runAppTool = (route: string, code: string, body: ToolRunRequest, signal?: AbortSignal) =>
  http.post<Envelope<ToolResultData>>(`${route}/${encodeURIComponent(code)}/run`, body, { signal })
