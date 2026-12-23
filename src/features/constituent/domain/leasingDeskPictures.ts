import type { DeskActivity, DeskEscalationList, DeskLeadCard, DeskLeadSummary, DeskQualityData, DeskShareCard, DeskTourBoard } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { measureText } from './leasingDesk'
import { usd } from './leasingSupport'

/**
 * The leasing consultant's pages as pictures (docs/visual-pages-plan.md, VP8). Every word, date and figure is the server's; the parts of a split bar and the tiles are one for
 * each item, so nothing is counted here.
 */

export const leadRowId = (id: string) => `desk-lead-${id}`
export const deskTourRowId = (id: string) => `desk-tour-${id}`
export const escalationRowId = (id: string) => `desk-escalation-${id}`
export const contactRowId = (n: number) => `desk-contact-${n}`
export const savedRowId = (n: number) => `desk-saved-${n}`
export const measureRowId = (code: string) => `desk-measure-${code}`

const dayOf = (utc: string) => utc.slice(0, 10)
const ownerText = (l: DeskLeadSummary) => (l.mine ? 'You' : l.owner ?? 'No owner')
const replyText = (l: DeskLeadSummary) => (l.contacted ? 'Replied' : 'Not replied')
/** No owner first, then yours, then colleagues by name. */
const byOwner = (leads: readonly DeskLeadSummary[]) => {
  const rank = (l: DeskLeadSummary) => (l.mine ? 1 : l.owner === null ? 0 : 2)
  return [...leads].sort((a, b) => rank(a) - rank(b) || ownerText(a).localeCompare(ownerText(b)) || Number(a.contacted) - Number(b.contacted))
}

export function inboxSplitPicture(leads: readonly DeskLeadSummary[]): PictureData {
  return {
    kind: 'split', title: 'Leads by owner and reply',
    marks: byOwner(leads).map((l): Mark => ({
      id: l.id, label: l.givenName, value: 1, valueText: `${ownerText(l)}, ${replyText(l).toLowerCase()}`, state: l.contacted ? 'good' : 'watch', stateText: replyText(l), row: leadRowId(l.id), detail: [l.propertyName],
    })),
  }
}

export function ownerTilesPicture(leads: readonly DeskLeadSummary[]): PictureData {
  return {
    kind: 'tiles', title: 'Leads by owner',
    marks: byOwner(leads).map((l): Mark => ({ id: l.id, label: l.givenName, group: ownerText(l), state: l.owner === null ? 'watch' : 'neutral', stateText: l.propertyName })),
  }
}

export function contactTilesPicture(card: DeskLeadCard): PictureData {
  return {
    kind: 'tiles', title: 'Allowed contact and facts',
    marks: [
      ...card.channels.map((c): Mark => {
        const may = card.allowedChannels.includes(c.code)
        return { id: `channel-${c.code}`, group: 'Ways to contact', label: c.label, state: may ? 'good' : 'later', stateText: may ? 'Allowed' : 'Not allowed' }
      }),
      ...card.facts.map((f, i): Mark => ({ id: `fact-${i}`, group: 'What is known', label: `${f.label}: ${f.value}`, state: f.verified ? 'done' : 'neutral', stateText: f.verified ? 'Recorded' : 'Stated by them' })),
    ],
  }
}

/** When each queued lead first got in touch. How long that is, and whether it is too long, is the server's reason on the card. */
export function queueTimelinePicture(queue: readonly DeskLeadSummary[]): PictureData {
  return {
    kind: 'timeline', title: 'Waiting since first contact',
    marks: queue.map((l): Mark => ({ id: l.id, label: l.givenName, date: dayOf(l.firstAtUtc), state: 'neutral', stateText: l.queueReason ?? '', row: leadRowId(l.id), detail: [l.propertyName] })),
  }
}

export function contactTimelinePicture(card: DeskLeadCard): PictureData {
  return {
    kind: 'timeline', title: 'Every contact by date',
    marks: card.timeline.map((t, i): Mark => ({ id: String(i), label: t.title, date: dayOf(t.atUtc), state: 'done', stateText: t.source, row: contactRowId(i), detail: t.detail ? [t.detail] : [] })),
  }
}

export function nextStepCalendarPicture(card: DeskLeadCard): PictureData {
  const l = card.lead
  return {
    kind: 'calendar', title: 'Next step and latest date', today: card.today,
    marks: [
      ...(l.nextStep && l.nextDueOn ? [{ id: 'step', label: l.nextStep, date: l.nextDueOn, state: l.nextDueOn < card.today ? 'bad' : 'next', stateText: l.nextDueOn < card.today ? 'Overdue' : 'Due' } satisfies Mark] : []),
      { id: 'latest', label: 'Latest date for a step', date: card.latestDueOn, state: 'later', stateText: 'Latest' },
    ],
  }
}

/** One equal part for each item: overdue first, then waiting, then handled. */
export function escalationSplitPicture(list: DeskEscalationList): PictureData {
  const of = (i: DeskEscalationList['items'][number]): [number, MarkState, string] => (i.handled ? [2, 'done', 'Handled'] : i.overdue ? [0, 'bad', 'Overdue'] : [1, 'watch', 'Waiting'])
  return {
    kind: 'split', title: 'Handled, waiting and overdue',
    marks: [...list.items].sort((a, b) => of(a)[0] - of(b)[0]).map((i): Mark => {
      const [, state, text] = of(i)
      return { id: i.id, label: i.from, value: 1, valueText: text, state, stateText: text, row: escalationRowId(i.id), detail: [i.topicLabel, i.propertyName] }
    }),
  }
}

/** The card's own figures, one tile each. A rate and a bed count have no common scale, so they are not bars. */
export function shareTilesPicture(card: DeskShareCard): PictureData {
  return {
    kind: 'tiles', title: 'What the card says',
    marks: [
      { id: 'rate', label: 'Rate per bed a month', state: card.monthlyRatePerBed == null ? 'later' : 'neutral', stateText: card.monthlyRatePerBed == null ? 'No published rate' : usd(card.monthlyRatePerBed) },
      { id: 'availability', label: card.termLabel, state: 'neutral', stateText: card.availabilityLabel },
      ...(card.openBeds == null ? [] : [{ id: 'beds', label: 'Open beds', state: 'neutral', stateText: String(card.openBeds) } satisfies Mark]),
    ],
  }
}

export function tourCalendarPicture(board: DeskTourBoard): PictureData {
  return {
    kind: 'calendar', title: 'Tours ahead',
    marks: board.tours.map((t): Mark => ({
      id: t.id, label: `${t.givenName}, ${t.propertyName}`, date: t.slotDate, time: t.timeLabel, state: t.status === 'BOOKED' ? 'next' : 'later', stateText: t.statusLabel, row: deskTourRowId(t.id),
    })),
  }
}

export function stageTilesPicture(applying: readonly DeskLeadSummary[]): PictureData {
  return {
    kind: 'tiles', title: 'Leads by application stage',
    marks: applying.map((l): Mark => ({ id: l.id, label: l.givenName, group: l.applicationStageLabel ?? '', state: 'neutral', stateText: l.propertyName, row: leadRowId(l.id) })),
  }
}

export function activityTimelinePicture(activity: DeskActivity): PictureData {
  return {
    kind: 'timeline', title: 'What you saved, by day',
    marks: activity.items.map((a, i): Mark => ({ id: String(i), label: `${a.what}, ${a.leadName}`, date: dayOf(a.atUtc), state: 'done', stateText: a.state, row: savedRowId(i), detail: [a.propertyName] })),
  }
}

/** The server's percentages on a 0 to 100 scale; a measure with no value is hatched, never 0. */
export function measureBarsPicture(quality: DeskQualityData): PictureData {
  return {
    kind: 'bars', title: 'Your measures', limit: 100,
    marks: quality.measures.map((m): Mark => ({ id: m.code, label: m.title, value: m.value, valueText: measureText(m), hidden: m.value === null, state: 'neutral', row: measureRowId(m.code), detail: [m.basis] })),
  }
}
