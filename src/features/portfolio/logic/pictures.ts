import type { PropertyStructureData } from '../../../shared/api/types'
import { dayText, type Mark, type PictureData } from '../../../shared/visual/logic/model'
import { documentTypeText, partyRoleText, stateText } from './structureModel'

/** One property's structure as pictures (docs/visual-pages-plan.md, VI1). "Today" is the as-of date the response carries. */

export function lifecyclePicture(d: PropertyStructureData): PictureData {
  const ordered = [...d.lifecycle].sort((a, b) => a.effectiveStartDate.localeCompare(b.effectiveStartDate))
  const id = (i: number) => `life-${i}`
  return {
    kind: 'river', title: 'Lifecycle through time', today: d.asOfDate,
    marks: ordered.map((l, i): Mark => {
      // An open state is drawn up to the as-of date and said to be open.
      const end = l.effectiveEndDate ?? (l.effectiveStartDate < d.asOfDate ? d.asOfDate : undefined)
      return {
        id: id(i), label: stateText(l.stateCode), date: l.effectiveStartDate, ...(end ? { end } : {}), state: l.inEffect ? 'current' : 'done', stateText: l.inEffect ? 'In effect' : 'Past',
        ...(i + 1 < ordered.length ? { to: [id(i + 1)] } : {}),
        detail: [l.effectiveEndDate ? `Until ${dayText(l.effectiveEndDate)}` : 'No end date', ...(l.note ? [l.note] : [])],
      }
    }),
  }
}

/** The ownership shares in effect. One owner alone says nothing as a picture, so two are needed. */
export function sharesPicture(d: PropertyStructureData): PictureData {
  const held = d.parties.filter((p) => p.inEffect && p.ownershipPercent != null)
  return {
    kind: 'stairs', title: 'Ownership shares in effect',
    marks: held.length < 2 ? [] : held.map((p): Mark => ({
      id: `${p.roleCode}-${p.name}-${p.effectiveStartDate}`, label: p.name, value: p.ownershipPercent!, valueText: `${p.ownershipPercent}%`, detail: [partyRoleText(p.roleCode)],
    })),
  }
}

export function expiryPicture(d: PropertyStructureData): PictureData {
  return {
    kind: 'rail', title: 'Document expiry', today: d.asOfDate,
    marks: d.documents.flatMap((doc): Mark[] => (doc.validToDate ? [{
      id: doc.referenceCode, label: doc.title, date: doc.validToDate, state: doc.expired ? 'bad' : 'neutral', stateText: doc.expired ? 'Expired' : 'Valid',
      detail: [documentTypeText(doc.documentTypeCode), doc.referenceCode],
    }] : [])),
  }
}
