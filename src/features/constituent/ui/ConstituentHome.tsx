import { Link } from 'react-router'
import { LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Compass, Lock, Sparkles } from '../../../shared/ui/icons'
import { tipKey } from '../../../domain/constituentApps/tipKey'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { newForProfile } from '../domain/newForProfile'
import { appBase, canReachTab, homeTab, pagesFor, tabRoute } from '../domain/apps'
import { useConstituent } from '../hooks/constituentContext'
import { constituentTabIcon } from '../shell/constituentIcons'
import { isLivePage } from '../domain/familyTasks'
import { ConnectFlowPicture } from './ConnectFlowPicture'
import { PagePlan } from './PagePlan'
import { SubNav } from './SubNav'
import TeamInbox from './TeamInbox'
import { Visual } from './Visual'
import { tabPathFlow } from '../domain/homePictures'
import { EXTENSION_IDS } from '../../../shared/product/product'
import ConstituentUpdates from './ConstituentUpdates'
import { pagesOf } from '../../../shared/ui/onDemand'

const leasingBrowse = pagesOf(() => import('./LeasingBrowse'))
const LeasingPropertyPage = leasingBrowse('LeasingPropertyPage')
const LeasingSearchPage = leasingBrowse('LeasingSearchPage')

const leasingCompare = pagesOf(() => import('./LeasingCompare'))
const LeasingComparePage = leasingCompare('LeasingComparePage')
const LeasingPricingPage = leasingCompare('LeasingPricingPage')

// Nothing while they load: some relationships have no Home picture, and a loading card that then vanished would be noise.
const homePictures = pagesOf(() => import('./HomePictures'), null)
const HomePictures = homePictures('HomePictures')

function BrowsePage({ page }: { page: string }) {
  if (page === 'property') return <LeasingPropertyPage />
  if (page === 'pricing') return <LeasingPricingPage />
  if (page === 'compare') return <LeasingComparePage />
  return <LeasingSearchPage />
}

/** The team personas with datasets of their own to explore (DataScope DS10); the server decides access. */
const EXPLORERS: ReadonlySet<string> = new Set(['leasing_manager', 'marketing_manager', 'community_manager'])
/** Outside accounts with their own data to explore (DS11), as app:profile. */
const OUTSIDE_EXPLORERS: ReadonlySet<string> = new Set(['crew:admin', 'crew:dispatcher', 'connect:director'])

/**
 * Home: the person's relationship, then one card for every tab (a tab the relationship does not include is shown locked, so the difference between relationships is
 * visible). When the app's Home has more than one page (Campus Leasing's Browse, Campus Connect's Overview) its sub-navigation and the current page's plan follow.
 */
export default function ConstituentHome({ pageKey }: { pageKey?: string }) {
  const { app, profile, me, signedIn } = useConstituent()
  // The two staff apps drawn by this frame: Campus Living's team and Campus Leasing's team.
  const team = !signedIn ? null : app.base === '/living/team' ? 'living' : app.id === 'leasing' && profile.team ? 'leasing' : null
  const home = homeTab(app, profile)
  const fresh = newForProfile(app.id, profile.code)
  const pages = pagesFor(profile, home)
  const current = pages.find((p) => p.key === pageKey) ?? pages[0]
  const showPlan = home.pages.length > 1 && current
  const others = app.tabs.filter((t) => t.key !== 'home' && t.key !== 'me' && (!profile.lockedCards || canReachTab(profile, t.key) || profile.lockedCards.includes(t.key)))
  return (
    <>
      <PageHeader title={home.label} subtext={profile.homeIntro ?? app.homeIntro} icon={constituentTabIcon(app.id, 'home')} tipId={current && tipKey(app, profile.code, 'home', current.key)} />
      <div className="page">
        {team ? <TeamInbox app={team} explore={EXPLORERS.has(profile.code)} /> : <ConstituentUpdates />}
        {signedIn && OUTSIDE_EXPLORERS.has(`${app.id}:${profile.code}`) && <p className="row"><LinkButton icon={Compass} variant="secondary" to={`/${app.id}/explore`}>Explore your data</LinkButton></p>}
        <HomePictures />
        {(EXTENSION_IDS as readonly string[]).includes(app.id) && <Visual id={`${app.id}-home-path`} data={tabPathFlow(app, profile)} />}
        <Card labelledBy="cs-rel-h">
          <h2 id="cs-rel-h">{profile.name}</h2>
          <p>{profile.story}</p>
          <h3>Included</h3>
          <ul>{profile.includes.map((x) => <li key={x}>{x}</li>)}</ul>
          <h3>Not included</h3>
          <ul>{profile.excludes.map((x) => <li key={x}>{x}</li>)}</ul>
        </Card>
        {fresh && (
          <Card labelledBy="cs-new-h">
            <h2 id="cs-new-h">New for you</h2>
            <p>{fresh.text}</p>
            <p className="row"><LinkButton icon={Sparkles} variant="secondary" to={fresh.path ? `${appBase(app)}/${fresh.path}` : appBase(app)}>{fresh.link}</LinkButton></p>
          </Card>
        )}
        {me && me.assignedProperties.length > 0 && (
          <Card labelledBy="cs-props-h">
            <h2 id="cs-props-h">Your properties</h2>
            <ul>{me.assignedProperties.map((x) => <li key={x}>{x}</li>)}</ul>
          </Card>
        )}
        <ul className="constituent-cards" aria-label="Sections">
          {others.map((t) => {
            const Icon = constituentTabIcon(app.id, t.key)
            return canReachTab(profile, t.key) ? (
              <li key={t.key}>
                <Link className="constituent-card" to={tabRoute(app, t)}>
                  <Icon aria-hidden="true" />
                  <span className="constituent-card__name">{t.label}</span>
                  <span className="constituent-card__blurb">{t.blurb}</span>
                </Link>
              </li>
            ) : (
              <li key={t.key}>
                <div className="constituent-card constituent-card--locked">
                  <Lock aria-hidden="true" />
                  <span className="constituent-card__name">{t.label}</span>
                  <span className="constituent-card__blurb">Not part of your relationship.</span>
                </div>
              </li>
            )
          })}
        </ul>
        {showPlan && (
          <>
            <SubNav app={app} tab={home} pages={pages} current={current.key} />
            {app.id === 'connect' && <ConnectFlowPicture page={current.key} />}
            {isLivePage(app.id, 'home', current.key) ? <BrowsePage page={current.key} /> : <PagePlan app={app.id} page={current} />}
          </>
        )}
      </div>
    </>
  )
}
