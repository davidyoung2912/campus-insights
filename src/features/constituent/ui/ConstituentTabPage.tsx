import { useParams } from 'react-router'
import { Banner } from '../../../shared/ui/Banner'
import { LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import { House, LogIn } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { canReachTab, findTab, pagesFor, type TabDef } from '../domain/apps'
import { useConstituent } from '../hooks/constituentContext'
import { constituentTabIcon } from '../shell/constituentIcons'
import ConstituentHome from './ConstituentHome'
import { PagePlan } from './PagePlan'
import { SubNav } from './SubNav'

/** A tab a relationship does not include: says so and why, which is the point of showing it. For a visitor it offers to verify instead. */
function Locked({ tab }: { tab: TabDef }) {
  const { app, profile } = useConstituent()
  return (
    <>
      <PageHeader title={tab.label} subtext="Not part of your relationship" icon={constituentTabIcon(app.id, tab.key)} back />
      <div className="page">
        <Banner kind="warning" title="Not available to you"><p>{profile.lockedNote || 'This is not part of your relationship.'}</p></Banner>
        <Card>
          <div className="constituent-hello">
            <Companion pose="sorry" size={96} />
            <p>Which pages you see follows your relationship, and the server will enforce the same rule when real accounts arrive. Hiding a button is never the control.</p>
          </div>
          <p className="row">
            <LinkButton icon={House} to={`/${app.id}`} variant="secondary">Back to Home</LinkButton>
            {app.publicEntry && <LinkButton icon={LogIn} to={`/${app.id}/sign-in`}>Verify to continue</LinkButton>}
          </p>
        </Card>
      </div>
    </>
  )
}

/** Any page below the app's own address: /app/<tab> and /app/<tab>/<page>, or a page of the Home tab (/app/<page>). */
export default function ConstituentTabPage() {
  const { app, profile } = useConstituent()
  const { tab: tabParam, page: pageParam } = useParams()
  const home = app.tabs.find((t) => t.key === 'home')!
  // A page of the Home tab other than its first lives at /app/<page>.
  if (!pageParam && home.pages.some((p, i) => i > 0 && p.key === tabParam)) return <ConstituentHome pageKey={tabParam} />
  const tab = findTab(app, tabParam)
  if (!tab || tab.key === 'home' || tab.key === 'me') return <NotFound />
  if (!canReachTab(profile, tab.key)) return <Locked tab={tab} />
  const pages = pagesFor(profile, tab)
  const page = pageParam ? pages.find((p) => p.key === pageParam) : pages[0]
  if (!page) return pageParam && tab.pages.some((p) => p.key === pageParam) ? <Locked tab={tab} /> : <NotFound />
  const landing = page.key === pages[0]?.key
  return (
    <>
      <PageHeader title={landing ? tab.label : page.label} subtext={tab.blurb} icon={constituentTabIcon(app.id, tab.key)} back={!landing} />
      <div className="page">
        <SubNav app={app} tab={tab} pages={pages} current={page.key} />
        <PagePlan page={page} />
      </div>
    </>
  )
}
