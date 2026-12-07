import { useCallback, type ReactNode } from 'react'
import { Link } from 'react-router'
import { contextSummary } from '../../../shared/context/contextModel'
import { House } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import type { DashboardData } from '../../../shared/api/types'
import { arrangeWidgets, canDo, isStandalone, type HomeDashboard } from '../logic/home'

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
  const keys = workspace?.homeWidgets
  const arrange = useCallback((d: DashboardData) => arrangeWidgets(d, keys), [keys])
  const subtext = selection && filters ? contextSummary(selection, filters) : 'Your briefing'
  return (
    <>
      <PageHeader title={workspace?.workspaceTitle ?? 'Home'} subtext={subtext} icon={House} />
      <div className="page">
        <DashboardBody result={result} label={LABEL[page]} arrange={arrange} />
        <nav aria-label="Go further" className="subnav">
          {DETAIL[page]}
          {canDo(workspace, 'action.update') && <Link to="/work" className="subnav__link">Exceptions and actions</Link>}
        </nav>
      </div>
    </>
  )
}
