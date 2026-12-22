import { http } from '../auth/instance'
import type { Envelope, SlackBackfill, SlackConnect, SlackConsent, SlackExternal, SlackHealth, SlackLink, SlackPress, SlackPreview, SlackReferences, SlackShareRequest, SlackTargets, SlackViewResult, SlackWorkspace } from './types'

/** The simulated Slack integration (collaboration SL1). Nothing here reaches Slack. */
const id = encodeURIComponent
const admin = '/admin/communications/slack'

export const getSlackHealth = (signal?: AbortSignal) => http.get<Envelope<SlackHealth>>(admin, { signal })
export const setSlackSwitch = (off: boolean) => http.put<Envelope<SlackHealth>>(`${admin}/switch`, { off })
export const setSlackBinding = (bindingId: string, status: string, minSeverity: string | null, allowActions: boolean) =>
  http.put<Envelope<SlackHealth>>(`${admin}/bindings/${id(bindingId)}`, { status, minSeverity, allowActions })
export const setSlackPolicy = (eventCode: string, enabled: boolean, minSeverity: string | null) => http.put<Envelope<SlackHealth>>(`${admin}/policies/${id(eventCode)}`, { enabled, minSeverity })
export const replaySlackMessage = (outboxId: string) => http.post<Envelope<SlackHealth>>(`${admin}/outbox/${id(outboxId)}/replay`, {})
export const setSlackInstalled = (installed: boolean) => http.put<Envelope<SlackHealth>>(`${admin}/installation`, { installed })

export const getSlackWorkspace = (channel: string, asUserId: string, asShareId: string, signal?: AbortSignal) => {
  const q = new URLSearchParams({ ...(channel ? { channel } : {}), ...(asUserId ? { asUserId } : {}), ...(asShareId ? { asShareId } : {}) }).toString()
  return http.get<Envelope<SlackWorkspace>>(`/demo/slack/workspace${q ? `?${q}` : ''}`, { signal })
}
export const saySlack = (channel: string, text: string, asUserId: string | null) => http.post<Envelope<SlackPress>>('/demo/slack/message', { channel, text, asUserId })
export const runSlackCommand = (channel: string, text: string, asUserId: string | null) => http.post<Envelope<SlackPress>>('/demo/slack/command', { channel, text, asUserId })
export const runSlackShortcut = (messageId: string, callbackId: string, asUserId: string | null) =>
  http.post<Envelope<SlackPress>>('/demo/slack/shortcut', { messageId, callbackId, asUserId })
export const submitSlackView = (values: Record<string, string>, asUserId: string | null) => http.post<Envelope<SlackViewResult>>('/demo/slack/view', { values, asUserId })
export const closeSlackView = (asUserId: string | null) => http.delete<Envelope<SlackViewResult>>(`/demo/slack/view${asUserId ? `?asUserId=${id(asUserId)}` : ''}`)
export const openSlackHome = (asUserId: string | null) => http.post<Envelope<SlackPress>>('/demo/slack/home', { asUserId })
export const addSlackTurnChannel = (propertyId: string, expiresOn: string) => http.post<Envelope<SlackHealth>>(`${admin}/turn-channels`, { propertyId, expiresOn })
export const setSlackFault = (code: string, remaining: number | null) => http.put<Envelope<SlackWorkspace>>(`/demo/slack/faults/${id(code)}`, { remaining })
export const clearSlackFaults = () => http.delete<Envelope<SlackWorkspace>>('/demo/slack/faults')
export const backfillSlack = () => http.post<Envelope<SlackBackfill>>('/demo/slack/backfill', {})
export const pressSlackButton = (messageId: string, actionId: string, asUserId: string | null) =>
  http.post<Envelope<SlackPress>>('/demo/slack/press', { messageId, actionId, asUserId })

const external = '/communications/slack/external'
export const getSlackExternal = (signal?: AbortSignal) => http.get<Envelope<SlackExternal>>(external, { signal })
export const proposeSlackExternal = (organisationId: string, scope: string, expiresOn: string) => http.post<Envelope<SlackExternal>>(external, { organisationId, scope, expiresOn })
export const approveSlackExternal = (shareId: string) => http.post<Envelope<SlackExternal>>(`${external}/${id(shareId)}/approve`, {})
export const revokeSlackExternal = (shareId: string) => http.post<Envelope<SlackExternal>>(`${external}/${id(shareId)}/revoke`, {})

const link = '/communications/slack/link'
export const getSlackLink = (signal?: AbortSignal) => http.get<Envelope<SlackLink>>(link, { signal })
export const startSlackLink = () => http.post<Envelope<SlackConnect>>(`${link}/start`, {})
export const consentSlack = (state: string) => http.post<Envelope<SlackConsent>>('/demo/slack/consent', { state })
export const completeSlackLink = (state: string, code: string) => http.post<Envelope<SlackLink>>(`${link}/complete`, { state, code })
export const removeSlackLink = () => http.delete<Envelope<SlackLink>>(link)

const share = '/communications/slack'
const about = (subjectType: string, subjectId: string) => `subjectType=${id(subjectType)}&subjectId=${id(subjectId)}`
export const getSlackTargets = (subjectType: string, subjectId: string, signal?: AbortSignal) => http.get<Envelope<SlackTargets>>(`${share}/targets?${about(subjectType, subjectId)}`, { signal })
export const getSlackReferences = (subjectType: string, subjectId: string, signal?: AbortSignal) => http.get<Envelope<SlackReferences>>(`${share}/references?${about(subjectType, subjectId)}`, { signal })
export const previewSlackShare = (body: SlackShareRequest) => http.post<Envelope<SlackPreview>>(`${share}/share/preview`, body)
export const shareToSlack = (body: SlackShareRequest) => http.post<Envelope<SlackReferences>>(`${share}/share`, body)
export const sendSlackDigests = () => http.post<Envelope<SlackBackfill>>('/demo/slack/digest', {})
