import { Dialog } from '../../../shared/ui/Dialog'
import { Activity, LayoutGrid, Database, Eye, History, Layers, Pencil, Save, Scale, Target, Users, Workflow } from '../../../shared/ui/icons'
import { RAIL_CARDS, RAIL_GROUPS, type RailCardId } from '../domain/cards'

const ICONS: Record<RailCardId, typeof Eye> = { glance: Eye, changed: History, scope: Layers, freshness: Database, tray: Scale, focus: Target, notes: Pencil, sync: Save, progress: Workflow, live: Activity, people: Users }

/** The card's title bar: the name of the card on show. */
export function CardHead({ card }: { card: RailCardId }) {
  const Icon = ICONS[card]
  return (
    <>
      <Icon aria-hidden="true" />
      <h2 id="rail-card-h">{RAIL_CARDS.find((c) => c.id === card)?.name}</h2>
    </>
  )
}

/** The button at the card's foot that offers the other cards. */
export function CardSwitch({ onClick }: { onClick: () => void }) {
  return (
    <button type="button" className="rail-card__switch" aria-haspopup="dialog" onClick={onClick}>
      <LayoutGrid aria-hidden="true" className="btn__icon" />
      Switch card
    </button>
  )
}

/** The cards to choose from, in a dialog so the card itself does not change size. */
export function CardList({ card, onPick, onClose }: { card: RailCardId; onPick: (card: RailCardId) => void; onClose: () => void }) {
  return (
    <Dialog title="Choose a card" subtext="What the card under the menu shows." icon={LayoutGrid} onClose={onClose} compact>
      <div className="rail-card__cards">
        {RAIL_GROUPS.map((group) => (
          <section key={group}>
            <h3>{group}</h3>
            <ul className="rail-card__list" aria-label={group}>
              {RAIL_CARDS.filter((c) => c.group === group).map((c) => {
                const Icon = ICONS[c.id]
                return (
                  <li key={c.id}>
                    <button type="button" className="rail-card__link rail-card__link--button" aria-pressed={c.id === card} onClick={() => onPick(c.id)}>
                      <Icon aria-hidden="true" className="btn__icon" />
                      <span><strong>{c.name}</strong><br />{c.question}</span>
                    </button>
                  </li>
                )
              })}
            </ul>
          </section>
        ))}
      </div>
    </Dialog>
  )
}
