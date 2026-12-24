import { useSearchParams, Navigate } from 'react-router'
import { LinkButton } from '../../../shared/ui/Button'
import { ArrowLeftRight, BadgeCheck, BookOpen, ClipboardCheck, Compass, Eye, History, Inbox, LayoutGrid, MessageSquare, PencilRuler, Radar, Telescope, type LucideIcon } from '../../../shared/ui/icons'
import type { SitePage } from '../domain/content'
import { ABOUT_DRAWERS, DRAWER_NOTE, WORKBENCH_LEAD, type AboutDrawer } from '../domain/workbench'
import { SuiteToolsSections } from '../suite/ui/SuiteTools'
import { Band, Checklist, Hero } from './Blocks'
import { HERO_LOGOS } from './heroLogos'
import { BuildBadge, BuildKey } from './NextPages'
import { Tabs } from './Tabs'
import { AppToolsSections } from './ToolViews'

const ICONS: Readonly<Record<string, LucideIcon>> = { work: Inbox, case: History, watch: Eye, signals: Radar, context: BookOpen, explore: Telescope, compare: ArrowLeftRight, trust: BadgeCheck, brief: ClipboardCheck, collaborate: MessageSquare }
const GROUPS = ['My Work', 'Understand', 'Share'] as const

function Overview() {
  return (
    <>
      <Band id="wk-what" title="Everything beside the page" lead={WORKBENCH_LEAD}>
        <BuildKey />
        <div className="row">
          <LinkButton icon={PencilRuler} to="?view=tools" variant="secondary">Tools</LinkButton>
          <LinkButton icon={Compass} to="/about/assistant" variant="secondary">Winston</LinkButton>
        </div>
      </Band>
      {GROUPS.map((group, i) => (
        <Band key={group} id={'wk-group-' + i} title={group} tone={i % 2 ? undefined : 'warm'}>
          <ul className="mk-grid mk-grid--3">
            {ABOUT_DRAWERS.filter((d) => d.group === group).map((d) => (
              <li key={d.id} className="mk-tile">
                <BuildBadge status={d.status} />
                <h3>{d.question}</h3>
                <p>{d.summary}</p>
                <LinkButton icon={ICONS[d.id]!} to={'?view=' + d.id} variant="secondary">{d.name}</LinkButton>
              </li>
            ))}
          </ul>
        </Band>
      ))}
    </>
  )
}

function Drawer({ d }: { d: AboutDrawer }) {
  return (
    <Band id={'wk-' + d.id} title={d.question} lead={d.summary}>
      <p><BuildBadge status={d.status} /> {DRAWER_NOTE[d.status]}</p>
      <h3>What it shows</h3>
      <Checklist items={d.shows} />
      <h3>Who it helps</h3>
      <p>{d.helps}</p>
    </Band>
  )
}

/** The Workbench page of Campus Insights and of Campus One: an overview, Tools with its own sections, and a short account of each drawer. */
export function WorkbenchPage({ page, suite = false }: { page: SitePage; suite?: boolean }) {
  return (
    <>
      <Hero page={page} pose="calculating" logo={HERO_LOGOS.tools}><p className="mk-hero__lead">Help, tools and the story behind the figures, right when you need them.</p></Hero>
      <Tabs page label="Workbench drawers" tabs={[
        { label: 'Overview', icon: LayoutGrid, content: <Overview /> },
        { label: 'Tools', icon: PencilRuler, content: suite ? <SuiteToolsSections /> : <AppToolsSections id="insights" param="tool" /> },
        ...ABOUT_DRAWERS.map((d) => ({ label: d.name, icon: ICONS[d.id]!, content: <Drawer d={d} /> })),
      ]} />
    </>
  )
}

/** The old Tools address: it lands on the Tools section, keeping the part that was asked for. */
export function ToolsMoved({ to }: { to: string }) {
  const [params] = useSearchParams()
  const next = new URLSearchParams({ view: 'tools' })
  const part = params.get('view')
  if (part) next.set('tool', part)
  return <Navigate to={`${to}?${next.toString()}`} replace />
}
