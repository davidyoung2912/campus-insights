import type { CommsBroadcastData, CommsSendResult, CommsTemplateData } from '../../../shared/api/types'

/** Framework-free words and rules for the Resident communications page. Every figure comes from the server; this only says them. */

export const AUDIENCES = [
  { value: 'ACCOUNT', label: 'One account' },
  { value: 'UNIT', label: 'One unit' },
  { value: 'BUILDING', label: 'One building' },
  { value: 'PHASE', label: 'A lease phase' },
  { value: 'PROPERTY', label: 'The whole property' },
] as const

export const PHASES = [
  { value: 'PRE_ARRIVAL', label: 'Before arrival' },
  { value: 'MOVE_IN', label: 'Moving in' },
  { value: 'DAILY', label: 'Daily routine' },
  { value: 'COMMUNITY', label: 'Community' },
  { value: 'RENEWAL', label: 'Renewal' },
  { value: 'MOVE_OUT', label: 'Moving out' },
] as const

export const phaseLabel = (code: string | undefined) => PHASES.find((p) => p.value === code)?.label ?? code ?? 'All phases'

const STATUS: Record<string, string> = {
  CREATED: 'Created', DELIVERED: 'Delivered', SEEN: 'Seen', ACTIONED: 'Done', ACKNOWLEDGED: 'Acknowledged', DISPUTED: 'Disputed', DECLINED: 'Declined',
  ANSWERED: 'Answered', SKIPPED: 'Skipped', CLOSED: 'Closed', EXPIRED: 'Expired', WITHDRAWN: 'Withdrawn',
  PENDING: 'Waiting for a second person', SENT: 'Sent', APPROVED: 'Approved and sent', REJECTED: 'Rejected',
}
export const statusLabel = (code: string) => STATUS[code] ?? code

const KIND: Record<string, string> = { NOTICE: 'Notice', STATUS_UPDATE: 'Status update', REQUEST: 'Request', ACKNOWLEDGEMENT: 'Acknowledgement', PULSE: 'Pulse' }
export const kindLabel = (code: string) => KIND[code] ?? code

export const audienceLabel = (kind: string, code?: string | null) => {
  const base = AUDIENCES.find((a) => a.value === kind)?.label ?? kind
  if (kind === 'PROPERTY' || !code) return base
  return kind === 'PHASE' ? `${base}: ${phaseLabel(code)}` : `${base}: ${code}`
}

/** An audience other than the whole property names an account, unit, building or phase. */
export const needsCode = (kind: string) => kind !== 'PROPERTY'

export interface SendForm { templateCode: string; propertyId: string; audienceKind: string; audienceCode: string; onDate: string }

/** The first thing missing from a send form, in words, or null. The server checks everything again. */
export function sendIssue(form: SendForm, templates: readonly CommsTemplateData[]): string | null {
  if (!form.templateCode) return 'Choose what to send.'
  if (!form.propertyId) return 'Choose a property.'
  if (needsCode(form.audienceKind) && !form.audienceCode.trim()) return form.audienceKind === 'PHASE' ? 'Choose a lease phase.' : 'Say which account, unit or building.'
  const t = templates.find((x) => x.code === form.templateCode)
  if (form.onDate && !t?.takesDate) return 'This template does not take a day.'
  return null
}

export const rateText = (percent: number | null | undefined) => (percent == null ? 'None issued yet' : `${percent.toFixed(1)}%`)
export const answerText = (days: number | null | undefined) => (days == null ? 'No answers yet' : `${days.toFixed(1)} days`)

const people = (n: number) => `${n} ${n === 1 ? 'resident' : 'residents'}`

/** What a send did, or would do, in one sentence. */
export function resultText(r: CommsSendResult): string {
  const left = r.notInPhase > 0 ? ` ${people(r.notInPhase)} in a lease phase this does not apply to ${r.notInPhase === 1 ? 'is' : 'are'} left out.` : ''
  switch (r.status) {
    case 'WOULD_SEND': return `This would go to ${people(r.audience)} at once.${left}`
    case 'WOULD_WAIT': return `This reaches ${people(r.audience)}, more than ${r.approvalThreshold}, so a second person must approve it first.${left}`
    case 'SENT': return `Sent to ${people(r.sent)}.${left}`
    case 'PENDING': return `Not sent yet. It reaches ${people(r.audience)}, so a second person must approve it.${left}`
    case 'APPROVED': return `Approved. Sent to ${people(r.sent)}.${left}`
    case 'REJECTED': return 'Rejected. Nothing was sent.'
    default: return r.status
  }
}

/** A send in the history list, in one line. */
export const broadcastLine = (b: CommsBroadcastData) => `${b.templateTitle} · ${audienceLabel(b.audienceKind, b.audienceCode)} · ${people(b.audienceSize)}`

/** The picker's options: each template with its kind in front, notices first, then requests, then acknowledgements. */
export function templateOptions(templates: readonly CommsTemplateData[]): { value: string; label: string }[] {
  const order = ['NOTICE', 'REQUEST', 'ACKNOWLEDGEMENT']
  return [...templates].sort((a, b) => order.indexOf(a.kind) - order.indexOf(b.kind)).map((t) => ({ value: t.code, label: `${kindLabel(t.kind)}: ${t.title}` }))
}
