import { useState } from 'react'
import type { WidgetLibraryItem } from '../../../shared/api/types'
import { Button } from '../../../shared/ui/Button'
import { ArrowDown, ArrowUp, Plus, X, Columns2, RotateCcw } from '../../../shared/ui/icons'
import { EMPTY_LAYOUT, addWidget, moveWidget, pageOf, removeWidget, setHalf, setWidgetVisible, visibleCodes, whyNot, type BoardLayout, type BoardLimits } from '../logic/board'

interface Props {
  homePage: string
  /** The role's own widgets: these are hidden rather than removed. */
  role: readonly string[]
  /** Everything on the board, hidden ones included, in order. */
  all: readonly string[]
  layout: BoardLayout
  library: readonly WidgetLibraryItem[]
  limits: BoardLimits
  titles: ReadonlyMap<string, string>
  saving: boolean
  failed: boolean
  onChange: (l: BoardLayout) => void
}

/** Show, hide, resize and reorder what is on Home, and add widgets from other pages. Each change is saved at once; Reset returns to the role's own arrangement. */
export function ArrangePanel({ homePage, role, all, layout, library, limits, titles, saving, failed, onChange }: Props) {
  const [adding, setAdding] = useState(false)
  const shown = visibleCodes(all, layout)
  const byCode = new Map(library.map((w) => [w.widgetCode, w]))
  // The role's own page first, as the suggestions; the rest in the library's order.
  const others = library.filter((w) => !all.includes(w.widgetCode)).sort((a, b) => Number(b.pageCode === homePage) - Number(a.pageCode === homePage))
  const pages = [...new Set(others.map((w) => w.pageCode))]
  return (
    <section aria-labelledby="arrange-heading" className="page__section">
      <h2 id="arrange-heading">Arrange my widgets</h2>
      <p className="muted">Only your own view changes.</p>
      <ul className="arrange-list">
        {all.map((code, i) => {
          const entry = byCode.get(code)
          const name = titles.get(code) ?? entry?.title ?? code
          const from = pageOf(code) === homePage ? null : entry?.pageTitle
          const isHidden = layout.hidden.includes(code)
          const mine = !role.includes(code)
          const blocked = isHidden ? whyNot(code, homePage, shown, limits) : null
          const last = !isHidden && shown.length <= 1
          return (
            <li key={code} className="arrange-list__row">
              <label className="arrange-list__label">
                {!mine && <input type="checkbox" checked={!isHidden} disabled={saving || last || blocked !== null} onChange={(e) => onChange(setWidgetVisible(all, layout, code, e.target.checked))} />}
                <span>{name}{from && <span className="muted"> from {from}</span>}</span>
              </label>
              <div className="arrange-list__moves">
                {entry?.sizes.includes('HALF') && (
                  <Button icon={Columns2} variant="secondary" className="btn--small arrange-list__size" aria-pressed={layout.half.includes(code)} disabled={saving} onClick={() => onChange(setHalf(layout, code, !layout.half.includes(code)))}>
                    Half width<span className="visually-hidden">: {name}</span>
                  </Button>
                )}
                <Button variant="secondary" className="btn--icon" icon={ArrowUp} disabled={saving || i === 0} onClick={() => onChange(moveWidget(all, layout, code, -1))}>
                  <span className="visually-hidden">Move {name} earlier</span>
                </Button>
                <Button variant="secondary" className="btn--icon" icon={ArrowDown} disabled={saving || i === all.length - 1} onClick={() => onChange(moveWidget(all, layout, code, 1))}>
                  <span className="visually-hidden">Move {name} later</span>
                </Button>
                {mine && (
                  <Button variant="secondary" className="btn--icon" icon={X} disabled={saving || last} onClick={() => onChange(removeWidget(all, layout, code))}>
                    <span className="visually-hidden">Remove {name}</span>
                  </Button>
                )}
              </div>
            </li>
          )
        })}
      </ul>
      <div className="page__tools">
        {others.length > 0 && <Button variant="secondary" icon={Plus} aria-expanded={adding} onClick={() => setAdding(!adding)}>Add widget</Button>}
        <Button icon={RotateCcw} variant="secondary" disabled={saving} onClick={() => onChange(EMPTY_LAYOUT)}>Reset to my role's arrangement</Button>
      </div>
      {failed && <p role="alert">That was not saved. Try again.</p>}
      {adding && pages.map((page) => {
        const items = others.filter((w) => w.pageCode === page)
        // A page's widgets share one reason: the limit is on the count and on the number of pages.
        const reason = whyNot(items[0]!.widgetCode, homePage, shown, limits)
        return (
          <details key={page} className="arrange-add" open={page === homePage}>
            <summary>{items[0]!.pageTitle}{page === homePage ? ' (suggested)' : ''}</summary>
            {reason && <p className="muted">{reason}</p>}
            <ul className="arrange-list">
              {items.map((w) => (
                <li key={w.widgetCode} className="arrange-list__row">
                  <span className="arrange-list__label"><span>{w.title} <span className="muted">{w.description}</span></span></span>
                  <Button icon={Plus} variant="secondary" className="btn--small" disabled={saving || reason !== null} onClick={() => onChange(addWidget(all, layout, w.widgetCode))}>
                    Add<span className="visually-hidden"> {w.title}</span>
                  </Button>
                </li>
              ))}
            </ul>
          </details>
        )
      })}
    </section>
  )
}
