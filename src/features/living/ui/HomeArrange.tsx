import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { ArrowDown, ArrowUp, Eye, EyeOff, Pin, PinOff, RotateCcw, SlidersHorizontal } from '../../../shared/ui/icons'
import { HOME_BLOCKS, MAX_PINS, moveBlock, toggleHidden, togglePagePin, type HomeLayout } from '../domain/homeLayout'

/** Order, show or hide the blocks of Home and pin pages to it. Every change is kept at once, on this device. */
export function HomeArrange({ layout, pages, onChange, onReset, onClose }: { layout: HomeLayout; pages: readonly { route: string; label: string }[]; onChange: (next: HomeLayout) => void; onReset: () => void; onClose: () => void }) {
  const full = layout.pins.filter((p) => pages.some((x) => x.route === p)).length >= MAX_PINS
  return (
    <Dialog title="Arrange Home" subtext="Kept on this device only" icon={SlidersHorizontal} onClose={onClose}>
      <div className="stack">
        <h3>Blocks</h3>
        <ul className="living-sections">
          {layout.order.map((id, i) => {
            const block = HOME_BLOCKS.find((b) => b.id === id)!
            const hidden = layout.hidden.includes(id)
            return (
              <li key={id}>
                <span>{block.label}{hidden ? ' (hidden)' : ''}{block.canHide ? '' : ' (always shown)'}</span>
                <span className="row">
                  <Button icon={ArrowUp} variant="secondary" aria-label={`Move ${block.label} up`} disabled={i === 0} onClick={() => onChange(moveBlock(layout, id, -1))}>Up</Button>
                  <Button icon={ArrowDown} variant="secondary" aria-label={`Move ${block.label} down`} disabled={i === layout.order.length - 1} onClick={() => onChange(moveBlock(layout, id, 1))}>Down</Button>
                  {block.canHide && <Button icon={hidden ? Eye : EyeOff} variant="secondary" aria-label={`${hidden ? 'Show' : 'Hide'} ${block.label}`} onClick={() => onChange(toggleHidden(layout, id))}>{hidden ? 'Show' : 'Hide'}</Button>}
                </span>
              </li>
            )
          })}
        </ul>
        <h3>Pinned pages</h3>
        <p className="muted">Up to {MAX_PINS} pages you use often.</p>
        <ul className="living-sections">
          {pages.map((p) => {
            const pinned = layout.pins.includes(p.route)
            return (
              <li key={p.route}>
                <span>{p.label}</span>
                <Button icon={pinned ? PinOff : Pin} variant="secondary" aria-label={`${pinned ? 'Unpin' : 'Pin'} ${p.label}`} disabled={!pinned && full} onClick={() => onChange(togglePagePin(layout, p.route))}>{pinned ? 'Unpin' : 'Pin'}</Button>
              </li>
            )
          })}
        </ul>
        <p className="row"><Button icon={RotateCcw} variant="secondary" onClick={onReset}>Reset Home</Button></p>
      </div>
    </Dialog>
  )
}
