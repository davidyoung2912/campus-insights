import { http } from '../auth/instance'
import type { AutomationDryRunData, AutomationList, AutomationRequest, AutomationUsedData, Envelope } from './types'

const id = encodeURIComponent

export const getAutomations = (signal?: AbortSignal) => http.get<Envelope<AutomationList>>('/automations', { signal })
export const createAutomation = (body: AutomationRequest) => http.post<Envelope<AutomationList>>('/automations', body)
export const dryRunAutomation = (body: AutomationRequest) => http.post<Envelope<AutomationDryRunData>>('/automations/dry-run', body)
export const switchAutomation = (automationId: string, on: boolean) => http.put<Envelope<AutomationList>>(`/automations/${id(automationId)}/state`, { on })
export const useAutomationDraft = (draftId: string) => http.post<Envelope<AutomationUsedData>>(`/automations/drafts/${id(draftId)}/use`, {})
export const dismissAutomationDraft = (draftId: string) => http.post<Envelope<AutomationList>>(`/automations/drafts/${id(draftId)}/dismiss`, {})
