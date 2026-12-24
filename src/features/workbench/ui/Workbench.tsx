import type { ReactNode } from 'react'
import { Dialog } from '../../../shared/ui/Dialog'
import { DockPanel } from '../../../shared/ui/DockPanel'
import { useWide } from '../../../shared/hooks/useWide'
import { Compass, LayoutGrid, PencilRuler } from '../../../shared/ui/icons'
import { DRAWERS, GROUPS, GROUP_TONES, type BenchDrawer } from '../domain/sample'
import { BriefMock } from './BriefMock'
import { CaseMock } from './CaseMock'
import { CollaborateMock } from './CollaborateMock'
import { CompareMock } from './CompareMock'
import { ContextMock } from './ContextMock'
import { ExploreMock } from './ExploreMock'
import { ICONS } from './icons'
import { OutcomesMock } from './OutcomesMock'
import { SignalsMock } from './SignalsMock'
import { Switcher } from './Switcher'
import { TrustMock } from './TrustMock'
import { WatchMock } from './WatchMock'
import { WhatIfMock } from './WhatIfMock'
import { WorkMock } from './WorkMock'
import '../../../styles/workbench.css'

const MOCKS: Record<BenchDrawer, ReactNode> = { work: <WorkMock />, signals: <SignalsMock />, context: <ContextMock />, brief: <BriefMock />, case: <CaseMock />, collaborate: <CollaborateMock />, explore: <ExploreMock />, watch: <WatchMock />, outcomes: <OutcomesMock />, whatif: <WhatIfMock />, compare: <CompareMock />, trust: <TrustMock /> }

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
      <div className={info ? `stack wb wb--${GROUP_TONES[info.group]}` : 'stack wb'}>
        {/* Pinned while the drawer scrolls. */}
        {info && <Switcher info={info} onPick={onPick} />}
        {info ? (
          MOCKS[info.id]
        ) : (
          <>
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
            </ul>
            {/* Winston and Tools are the working features; under the rule are the drawers, by what they are for. */}
            {GROUPS.map((group, i) => (
              <section key={group} className={`wb-section wb--${GROUP_TONES[group]}${i === 0 ? ' wb-section--first' : ''}`}>
                <h3 className="wb-section__title">{group}</h3>
                <ul className="wb-grid">
                  {DRAWERS.filter((d) => d.group === group).map((d) => {
                    const Icon = ICONS[d.id]
                    return (
                      <li key={d.id}>
                        <button type="button" className={`wb-tile wb-tile--${GROUP_TONES[group]}`} onClick={() => onPick(d.id)}>
                          <Icon aria-hidden="true" className="btn__icon" /><strong>{d.name}</strong><span>{d.question}</span><em>{d.teaser}</em>
                        </button>
                      </li>
                    )
                  })}
                </ul>
              </section>
            ))}
          </>
        )}
      </div>
    </Frame>
  )
}
