import type { ExtensionId } from '../../../../../shared/product/product'
import { later, tiles } from './define'
import type { Band } from './types'

/**
 * How each proposed app would take part in working together (collaboration C4). Illustrative: none of it is built, nothing is sent or received, and it waits for the app to
 * have accounts of its own. The event names are reserved on the server (`CommCatalog.Reserved`).
 */
const ITEMS: Readonly<Record<ExtensionId, readonly (readonly [string, string])[]>> = {
  capital: [['A decision with one owner', 'A request for a decision would reach one named person with a date.'], ['Packs announced once', 'A published pack would tell the people entitled to it, inside the app.'], ['A partner conversation', 'A question from a partner would be answered in one place, apart from staff talk.']],
  projects: [['A gate that waits on someone', 'A stage gate would name who it is waiting on and tell them.'], ['A slip raised early', 'A milestone moving would reach the property team it affects.'], ['A project page', 'Titled conversations would sit on the project and close with it.']],
  talent: [['Cover that is seen', 'A vacant duty would show on the day board of the property.'], ['Training that is asked for', 'A due course would be asked for and confirmed, with coverage by property.'], ['A hand-over', 'A person leaving a role would pass their open work to the next.']],
  marketplace: [['A late order', 'A late item would show on the work it holds up.'], ['A recall said once', 'A recalled item would reach every property that has it, with confirmation.'], ['A supplier conversation', 'Questions would stay with the order, apart from staff talk.']],
  safety: [['A report with an owner', 'A report would have one owner and a response time.'], ['A missed check', 'A check not done would show on the day board.'], ['Never emergency dispatch', 'The app would coordinate follow-up only; emergencies go to emergency services.']],
}

export const coordinationBand = (id: ExtensionId): Band =>
  tiles('together', 'How this would coordinate', 'Planned and illustrative: nothing here is built, sent or received.', ITEMS[id].map(([title, text]) => later(title, text)))
