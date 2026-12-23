import type { FamilyChargesData } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import type { Fact, FactKind } from '../../../shared/visual/logic/showMe'
import { CHARGE_STATE_LABEL, formatMoney, type ChargeState } from './familyMoney'

/** Campus Family's charges as pictures (docs/visual-pages-plan.md, VP1). The state and the balance are the server's; nothing is added up here. */

const STATE: Readonly<Record<ChargeState, MarkState>> = { PAID: 'done', OVERDUE: 'bad', DUE_SOON: 'watch', DUE: 'later' }

export const chargeRowId = (id: string) => `charge-${id}`

const marksOf = (d: Pick<FamilyChargesData, 'charges' | 'currency'>): Mark[] => d.charges.map((c) => ({
  id: c.id, row: chargeRowId(c.id), label: c.title, date: c.dueDate, state: STATE[c.state], stateText: CHARGE_STATE_LABEL[c.state], value: c.amount, valueText: formatMoney(c.amount, d.currency),
}))

export const chargeRailPicture = (d: Pick<FamilyChargesData, 'charges' | 'currency' | 'asOfDate'>): PictureData =>
  ({ kind: 'rail', title: 'Charges and due dates', today: d.asOfDate, marks: marksOf(d) })

export const chargeSplitPicture = (d: Pick<FamilyChargesData, 'charges' | 'currency' | 'balanceDue'>): PictureData =>
  ({ kind: 'split', title: `Paid and due: ${formatMoney(d.balanceDue, d.currency)} still to pay`, marks: marksOf(d) })

const KIND: Readonly<Record<ChargeState, FactKind>> = { PAID: 'done', OVERDUE: 'overdue', DUE_SOON: 'due-soon', DUE: 'next' }

export const chargeFacts = (d: Pick<FamilyChargesData, 'charges'>): Fact[] =>
  d.charges.map((c) => ({ markId: c.id, kind: KIND[c.state], name: c.title, date: c.dueDate }))
