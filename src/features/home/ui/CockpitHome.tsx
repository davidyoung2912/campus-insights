import { useId, useState } from 'react'
import type { DashboardData } from '../../../shared/api/types'
import { asOfText, contextSummary, propertyOptions } from '../../../shared/context/contextModel'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { House, Check, SlidersHorizontal } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { ScenarioSwitcher } from '../../../shared/ui/ScenarioSwitcher'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { applyComparison } from '../../../shared/widgets/logic/dashboardQuery'
import { DashboardBody } from '../../../shared/widgets/ui/DashboardBody'
import { TrustBadge } from '../../../shared/widgets/ui/TrustBadge'
import { WidgetBoard, type BoardCell } from '../../../shared/widgets/ui/WidgetBoard'
import { WinstonBriefing } from '../../../shared/winston/WinstonBriefing'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useBorrowedPages } from '../hooks/useHomeBoard'
import { useHomeLayout } from '../hooks/useHomeLayout'
import { keyOf, orderedCodes, pageOf, sourcesOf, visibleCodes, widgetCode, widgetFrom } from '../logic/board'
import { isStandalone, type HomeDashboard } from '../logic/home'
import { ArrangePanel } from './ArrangePanel'
import { RankingSkyline } from '../../../shared/widgets/ui/RankingSkyline'
import { MyWeek } from './MyWeek'
import { NewForYou } from './NewForYou'
import { QuickTasks } from './QuickTasks'
import { SectionedPage } from '../../../shared/sections/SectionedPage'

const LABEL: Readonly<Record<HomeDashboard, string>> = { executive: 'the executive cockpit', operations: 'the operations cockpit', finance: 'the finance briefing', asset: 'the asset briefing', facilities: 'the facilities briefing', marketing: 'the marketing briefing', procurement: 'the procurement briefing', development: 'the capital projects briefing', partnerships: 'the partnerships briefing', investor: 'the ownership briefing', legal: 'the legal obligations briefing', regional: 'the regional cockpit', leasing: 'the leasing cockpit', property: 'the property cockpit', platform: 'the platform briefing' }

/**
 * Home for a persona whose workspace configuration names a cockpit: its page's call, plus one for each other page the person borrowed a widget from. Everything shown is the
 * server's. Above the figures: what needs the person, then their quick tasks.
 */
export function CockpitHome({ page }: { page: HomeDashboard }) {
  const { workspace, filters, selection } = useWorkspace()
  const { layout, library, limits, save, canSave } = useHomeLayout(page)
  const [editing, setEditing] = useState(false)
  const [picked, setPicked] = useState<string>()
  const pickerId = useId()

  // A widget about one property uses the context bar's, else the one picked here, else the first in scope.
  const properties = filters ? propertyOptions(filters, selection?.regionId) : []
  const propertyId = selection?.propertyId ?? properties.find((p) => p.value === picked)?.value ?? properties[0]?.value

  const result = useDashboard(page, page !== 'property' ? {} : propertyId ? { propertyId } : null, isStandalone(page))
  const configured = workspace?.homeWidgets?.length ? workspace.homeWidgets : (result.query.data?.data.widgets.map((w) => w.key) ?? [])
  const role = configured.map((k) => widgetCode(page, k))
  const all = orderedCodes(role, layout, new Set(library.map((w) => w.widgetCode)))
  const shown = visibleCodes(all, layout)
  const sources = sourcesOf(page, shown)
  const borrowed = useBorrowedPages(sources.slice(1), propertyId)

  const cellsFor = (home: DashboardData): BoardCell[] => shown.flatMap((code): BoardCell[] => {
    const from = pageOf(code)
    const half = layout.half.includes(code)
    const source = from === page ? undefined : borrowed.get(from)
    const query = source?.query ?? result.query
    const data = source ? (source.query.data && selection ? applyComparison(source.query.data.data, selection) : source.query.data?.data) : home
    const widget = data && widgetFrom(from, keyOf(code), data)
    // The role's page may leave a configured widget out (nothing to say); a borrowed one says so, so it does not just vanish.
    if (!widget && !source) return []
    const meta = query.data?.meta
    const entry = library.find((w) => w.widgetCode === code)
    return [{
      id: code, widget, half, scorecard: !source,
      fetch: source && !source.query.data ? (source.query.isError ? 'error' : 'pending') : 'success',
      errorCode: source?.errorCode, reference: source?.reference,
      dataStatus: meta?.dataStatus, warnings: meta?.warnings, asOfUtc: meta?.asOfUtc, now: query.dataUpdatedAt,
      onReload: () => void query.refetch(), reloading: query.isFetching,
      caption: source && (
        <p className="widgets__source">
          <strong>{entry?.title}</strong> <span className="muted">from {entry?.pageTitle}{meta && asOfText(meta.asOfUtc) ? `, as of ${asOfText(meta.asOfUtc)}` : ''}</span> {meta && <TrustBadge status={meta.dataStatus} />}
        </p>
      ),
    }]
  })

  const titles = new Map(library.map((w) => [w.widgetCode, w.title]))
  for (const w of result.query.data?.data.widgets ?? []) titles.set(widgetCode(page, w.key), w.title)
  const subtext = selection && filters ? contextSummary(selection, filters) : 'Your briefing'
  const needsProperty = sources.includes('property')
  const noProperty = page === 'property' && !!filters && properties.length === 0

  return (
    <>
      <PageHeader title={workspace?.workspaceTitle ?? 'Home'} subtext={subtext} icon={House} />
      <div className="page">
        <SectionedPage page="home" scope={page} items={[
          { id: 'today', title: 'Needs you today', icon: 'queue', node: <><WinstonBriefing /><MyWeek asOfUtc={result.query.data?.meta?.asOfUtc} /><QuickTasks /><NewForYou /></> },
          { id: 'board', title: 'My widgets', icon: 'overview', node: (
            <>
        {canSave && all.length > 0 && (
          <div className="page__tools">
            <Button icon={editing ? Check : SlidersHorizontal} variant="secondary" aria-expanded={editing} onClick={() => setEditing(!editing)}>{editing ? 'Done arranging' : 'Arrange my widgets'}</Button>
          </div>
        )}
        {editing && <ArrangePanel homePage={page} role={role} all={all} layout={layout} library={library} limits={limits} titles={titles} saving={save.isPending} failed={save.isError} onChange={(l) => save.mutate(l)} />}
        {needsProperty && !selection?.propertyId && properties.length > 1 && (
          <div className="field">
            <label htmlFor={pickerId}>Property shown</label>
            <select id={pickerId} value={propertyId ?? ''} onChange={(e) => setPicked(e.target.value)}>
              {properties.map((p) => <option key={p.value} value={p.value}>{p.label}</option>)}
            </select>
          </div>
        )}
        {noProperty
          ? <Card info><p>No property is in your scope for this view.</p></Card>
          : <DashboardBody result={result} label={LABEL[page]} render={(d) => <><RankingSkyline id="home-skyline" data={d} asOfUtc={result.query.data?.meta?.asOfUtc} /><WidgetBoard cells={cellsFor(d)} /></>} />}
            </>
          ) },
          ...(!isStandalone(page) ? [{ id: 'scenarios', title: 'Scenarios to try', icon: 'scenarios' as const, node: <ScenarioSwitcher area="home" /> }] : []),
        ]} />
      </div>
    </>
  )
}
