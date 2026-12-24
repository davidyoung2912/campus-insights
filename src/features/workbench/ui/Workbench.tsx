import type { ReactNode } from 'react'
import { Dialog } from '../../../shared/ui/Dialog'
import { DockPanel } from '../../../shared/ui/DockPanel'
import { useWide } from '../../../shared/hooks/useWide'
import { BookOpen, ClipboardCheck, Compass, History, Inbox, LayoutGrid, MapPin, MessageSquare, PencilRuler, Radar, Telescope, type LucideIcon } from '../../../shared/ui/icons'
import { DRAWERS, type BenchDrawer } from '../domain/sample'
import { BriefMock } from './BriefMock'
import { CaseMock } from './CaseMock'
import { CollaborateMock } from './CollaborateMock'
import { ContextMock } from './ContextMock'
import { ExploreMock } from './ExploreMock'
import { SignalsMock } from './SignalsMock'
import { WorkMock } from './WorkMock'
import '../../../styles/workbench.css'

const ICONS: Record<BenchDrawer, LucideIcon> = { work: Inbox, signals: Radar, context: BookOpen, brief: ClipboardCheck, case: History, collaborate: MessageSquare, explore: Telescope }
const MOCKS: Record<BenchDrawer, ReactNode> = { work: <WorkMock />, signals: <SignalsMock />, context: <ContextMock />, brief: <BriefMock />, case: <CaseMock />, collaborate: <CollaborateMock />, explore: <ExploreMock /> }

/** Each drawer remounts the switch strip at its start, so the open drawer's chip is brought back into view. */
const reveal = (chip: HTMLButtonElement | null) => chip?.scrollIntoView?.({ block: 'nearest', inline: 'nearest' })

interface Props {
  /** The open mock, or null for the picker. */
  drawer: BenchDrawer | null
  onPick: (drawer: BenchDrawer | null) => void
  /** Opens the real Tools drawer. */
  onTools: () => void
  /** Opens the real Winston drawer; left out on a page that has none. */
  onWinston?: () => void
  onClose: () => void
}

/** The Workbench: a picker of drawers, and the static mock of the one picked. Tools and Winston are the real ones, which replace it in the right-hand slot. */
export default function Workbench({ drawer, onPick, onTools, onWinston, onClose }: Props) {
  const Frame = useWide() ? DockPanel : Dialog
  const info = DRAWERS.find((d) => d.id === drawer)
  return (
    // Keyed, so each drawer starts at its top with the keyboard focus inside it.
    <Frame key={drawer ?? 'picker'} title={info?.name ?? 'Workbench'} icon={info ? ICONS[info.id] : LayoutGrid} compact onClose={onClose}>
      <div className={info ? `stack wb wb--${info.tone}` : 'stack wb'}>
        {info && (
          // Pinned while the drawer scrolls: the switcher, and what the drawer's figures relate to.
          <div className="wb-top">
            <nav className="wb-switch" aria-label="Drawers">
              <button type="button" className="chip" onClick={() => onPick(null)}><LayoutGrid aria-hidden="true" className="btn__icon" />All</button>
              {DRAWERS.map((d) => {
                const Icon = ICONS[d.id]
                return <button key={d.id} ref={d.id === info.id ? reveal : undefined} type="button" className="chip" aria-pressed={d.id === info.id} onClick={() => onPick(d.id)}><Icon aria-hidden="true" className="btn__icon" />{d.name}</button>
              })}
            </nav>
            <p className="wb-scope"><MapPin aria-hidden="true" />{info.scope}</p>
          </div>
        )}
        {info ? (
          MOCKS[info.id]
        ) : (
          <ul className="wb-grid">
            {onWinston && (
              <li>
                <button type="button" className="wb-tile wb-tile--teal" onClick={onWinston}>
                  <Compass aria-hidden="true" className="btn__icon" /><strong>Winston</strong><span>Help me understand</span><em>Ask about this page</em>
                </button>
              </li>
            )}
            <li>
              <button type="button" className="wb-tile wb-tile--sky" onClick={onTools}>
                <PencilRuler aria-hidden="true" className="btn__icon" /><strong>Tools</strong><span>What can I do here?</span><em>For this page</em>
              </button>
            </li>
            {/* Winston and Tools are the working features; what follows the rule are the drawers. */}
            <li className="wb-grid__rule" aria-hidden="true" />
            {DRAWERS.map((d) => {
              const Icon = ICONS[d.id]
              return (
                <li key={d.id}>
                  <button type="button" className={`wb-tile wb-tile--${d.tone}`} onClick={() => onPick(d.id)}>
                    <Icon aria-hidden="true" className="btn__icon" /><strong>{d.name}</strong><span>{d.question}</span><em>{d.teaser}</em>
                  </button>
                </li>
              )
            })}
          </ul>
        )}
      </div>
    </Frame>
  )
}
