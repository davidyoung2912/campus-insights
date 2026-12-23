import type { LivingProfileData, LivingStageData, MoveOutData } from '../../../shared/api/types'
import { dayText, type Mark, type PictureData } from '../../../shared/visual/logic/model'
import type { Point } from '../../../shared/visual/logic/showMe'
import { money } from './daily'
import { STAGE_LABELS } from './livingCopy'

/** Campus Living's responses as pictures (docs/visual-pages-plan.md, VP1). Every date, amount and state is the server's; nothing is worked out here. */

const leaseWords = (p: Pick<LivingProfileData, 'leaseStart' | 'leaseEnd'>) => `Lease ${dayText(p.leaseStart)} to ${dayText(p.leaseEnd)}`

export function journeyPicture(stage: Pick<LivingStageData, 'code'>, p: Pick<LivingProfileData, 'leaseStart' | 'leaseEnd'>, today: string): PictureData {
  const codes = Object.keys(STAGE_LABELS)
  const at = codes.indexOf(stage.code)
  return {
    kind: 'journey', title: 'Your lease year', today,
    marks: codes.map((code, i): Mark => ({
      id: code, label: STAGE_LABELS[code]!,
      state: at < 0 ? 'later' : i < at ? 'done' : i === at ? 'current' : i === at + 1 ? 'next' : 'later',
      ...(i === at ? { detail: [leaseWords(p)] } : {}),
    })),
  }
}

export function journeyPoints(data: PictureData): Point[] {
  return data.marks.flatMap((m) => {
    if (m.state === 'current') return [{ markId: m.id, text: `You are here: ${m.label}.${m.detail?.[0] ? ` ${m.detail[0]}.` : ''}` }]
    if (m.state === 'next') return [{ markId: m.id, text: `Next: ${m.label}.` }]
    return []
  })
}

export function leaseSpanPicture(p: Pick<LivingProfileData, 'leaseStart' | 'leaseEnd'>, today: string): PictureData {
  return { kind: 'span', title: 'Your lease term', today, marks: [{ id: 'lease', label: 'Lease', date: p.leaseStart, end: p.leaseEnd, state: 'current', stateText: '' }] }
}

export function depositSplitPicture(deposit: NonNullable<MoveOutData['deposit']>, refunded: boolean): PictureData {
  const part = (id: string, label: string, value: number, state: Mark['state']): Mark => ({ id, label, value, valueText: money(value), state, stateText: '' })
  return {
    kind: 'split', title: `Where your ${money(deposit.held)} deposit is`,
    marks: [
      part('return', refunded ? 'Returned to you' : 'Coming back to you', deposit.toReturn, 'good'),
      part('agreed', 'Agreed deductions', deposit.agreed, 'neutral'),
      part('hold', 'On hold', deposit.onHold, 'watch'),
    ],
  }
}

export function depositStepsPicture(steps: MoveOutData['steps']): PictureData {
  const now = steps.findIndex((s) => !s.done)
  return {
    kind: 'steps', title: 'Where it has got to',
    marks: steps.map((s, i): Mark => ({ id: s.code, label: s.label, state: s.done ? 'done' : i === now ? 'next' : 'later', stateText: s.done ? 'Done' : 'Not yet' })),
  }
}

export function depositPoints(data: PictureData): Point[] {
  const next = data.marks.find((m) => m.state === 'next')
  if (next) return [{ markId: next.id, text: `Next: ${next.label}.` }]
  const last = data.marks.at(-1)
  return last ? [{ markId: last.id, text: `${last.label} is done.` }] : []
}
