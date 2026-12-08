import { useCallback, useState, type ReactNode } from 'react'
import { Link } from 'react-router'
import { contextSummary } from '../../../shared/context/contextModel'
import { ArrowDown, ArrowUp, House } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import type { DashboardData } from '../../../shared/api/types'
import { useHomeLayout } from '../hooks/useHomeLayout'
import { EMPTY_LAYOUT, applyLayout, arrangeWidgets, canDo, isStandalone, moveWidget, orderedKeys, setWidgetVisible, type HomeDashboard, type HomeLayout } from '../logic/home'
import { Button } from '../../../shared/ui/Button'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'
import { WinstonBriefing } from '../../../shared/winston/WinstonBriefing'

const LABEL: Readonly<Record<HomeDashboard, string>> = { executive: 'the executive cockpit', operations: 'the operations cockpit', finance: 'the finance briefing', asset: 'the asset briefing', facilities: 'the facilities briefing', marketing: 'the marketing briefing', procurement: 'the procurement briefing', development: 'the capital projects briefing', partnerships: 'the partnerships briefing', investor: 'the ownership briefing', legal: 'the legal obligations briefing' }

const DETAIL: Readonly<Record<HomeDashboard, ReactNode>> = {
  executive: <Link to="/performance" className="subnav__link">Performance detail</Link>,
  operations: <Link to="/performance" className="subnav__link">Performance detail</Link>,
  finance: <Link to="/finance" className="subnav__link">Finance workspace</Link>,
  asset: <Link to="/asset" className="subnav__link">Asset workspace</Link>,
  facilities: <Link to="/facilities" className="subnav__link">Facilities workspace</Link>,
  marketing: <Link to="/marketing" className="subnav__link">Marketing workspace</Link>,
  procurement: <Link to="/procurement" className="subnav__link">Procurement workspace</Link>,
  partnerships: <Link to="/partnerships" className="subnav__link">Partnership obligations</Link>,
  investor: <Link to="/investor" className="subnav__link">Ownership reporting</Link>,
  legal: <Link to="/legal" className="subnav__link">Obligation register</Link>,
  development: <Link to="/development" className="subnav__link">Capital projects</Link>,
}

/**
 * Home for a persona whose workspace configuration names a cockpit: one composite call, then the widgets the configuration lists, in its order. Everything shown is the
 * server's; the links at the end follow the configured permitted actions.
 */
export function CockpitHome({ page }: { page: HomeDashboard }) {
  const { workspace, filters, selection } = useWorkspace()
  const result = useDashboard(page, {}, isStandalone(page))
  const { layout, save, canSave } = useHomeLayout()
  const [editing, setEditing] = useState(false)
  const offered = workspace?.homeWidgets && workspace.homeWidgets.length > 0 ? workspace.homeWidgets : (result.query.data?.data.widgets.map((w) => w.key) ?? [])
  const keys = offered.length > 0 ? applyLayout(offered, layout) : workspace?.homeWidgets
  const keysId = keys?.join('|') ?? ''
  // eslint-disable-next-line react-hooks/exhaustive-deps -- the joined list is the stable identity of the key array
  const arrange = useCallback((d: DashboardData) => arrangeWidgets(d, keys), [keysId])
  const titles = new Map((result.query.data?.data.widgets ?? []).map((w) => [w.key, w.title]))
  const subtext = selection && filters ? contextSummary(selection, filters) : 'Your briefing'
  return (
    <>
      <PageHeader title={workspace?.workspaceTitle ?? 'Home'} subtext={subtext} icon={House} />
      <div className="page">
        {canSave && offered.length > 1 && (
          <div className="page__tools">
            <Button variant="secondary" aria-expanded={editing} onClick={() => setEditing(!editing)}>{editing ? 'Done arranging' : 'Arrange my widgets'}</Button>
          </div>
        )}
        <WinstonBriefing />
        {editing && <ArrangePanel offered={offered} titles={titles} layout={layout} saving={save.isPending} failed={save.isError} onChange={(l) => save.mutate(l)} />}
        <DashboardBody result={result} label={LABEL[page]} arrange={arrange} scorecard />
        {!isStandalone(page) && <ScenarioSwitcher area="home" />}
        <nav aria-label="Go further" className="subnav">
          {DETAIL[page]}
          {canDo(workspace, 'action.update') && <Link to="/work" className="subnav__link">Exceptions and actions</Link>}
        </nav>
      </div>
    </>
  )
}

/** Show or hide each widget the role offers and move them earlier or later. Each change is saved at once; Reset returns to the role's own arrangement. */
function ArrangePanel({ offered, titles, layout, saving, failed, onChange }: { offered: string[]; titles: Map<string, string>; layout: HomeLayout; saving: boolean; failed: boolean; onChange: (l: HomeLayout) => void }) {
  const all = orderedKeys(offered, layout)
  const hidden = new Set(layout.hidden)
  const visibleCount = all.filter((k) => !hidden.has(k)).length
  return (
    <section aria-labelledby="arrange-heading" className="page__section">
      <h2 id="arrange-heading">Arrange my widgets</h2>
      <p className="muted">Only your own view changes. You can hide or reorder the widgets your role offers, not add others.</p>
      <ul className="arrange-list">
        {all.map((k, i) => {
          const name = titles.get(k) ?? k
          const isHidden = hidden.has(k)
          return (
            <li key={k} className="arrange-list__row">
              <label className="arrange-list__label">
                <input type="checkbox" checked={!isHidden} disabled={saving || (!isHidden && visibleCount <= 1)} onChange={(e) => onChange(setWidgetVisible(offered, layout, k, e.target.checked))} />
                <span>{name}</span>
              </label>
              <div className="arrange-list__moves">
                <Button variant="secondary" className="btn--icon" icon={ArrowUp} disabled={saving || i === 0} onClick={() => onChange(moveWidget(offered, layout, k, -1))}>
                  <span className="visually-hidden">Move {name} earlier</span>
                </Button>
                <Button variant="secondary" className="btn--icon" icon={ArrowDown} disabled={saving || i === all.length - 1} onClick={() => onChange(moveWidget(offered, layout, k, 1))}>
                  <span className="visually-hidden">Move {name} later</span>
                </Button>
              </div>
            </li>
          )
        })}
      </ul>
      <Button variant="secondary" disabled={saving} onClick={() => onChange(EMPTY_LAYOUT)}>Reset to my role's arrangement</Button>
      {failed && <p role="alert">That was not saved. Try again.</p>}
    </section>
  )
}
