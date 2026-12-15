import type { HelpTopic } from '../../../shared/helper/helpModel'
import type { HudsonHelp } from '../../../shared/helper/HudsonSheet'
import { pagesFor, tabForPath, tabRoute, tabsFor, type AppDef, type PageDef, type ProfileDef, type TabDef } from './apps'
import { isLivePage } from './familyTasks'

const lowerFirst = (s: string) => (s ? s.charAt(0).toLowerCase() + s.slice(1) : s)

function pageTopic(app: AppDef, tab: TabDef, p: PageDef): HelpTopic {
  const state = isLivePage(app.id, tab.key, p.key) ? '' : ` This page is a ${p.status.toLowerCase()} and does not work yet.`
  return { id: `${tab.key}/${p.key}`, title: p.label, text: `${p.intro} It is meant to ${p.willDo.map(lowerFirst).join(', ')}.${state}`, route: tabRoute(app, tab, p.key), keywords: [tab.label] }
}

/**
 * What Hudson knows in Campus Family, Crew, Leasing and Connect, from the app's own page data: one topic for each page the relationship reaches, what the relationship includes and
 * does not, how to find the pages, and the demonstration note. Fixed text only.
 */
export function constituentHelp(app: AppDef, profile: ProfileDef, pathname: string, appName: string): HudsonHelp {
  const tabs = tabsFor(app, profile)
  const pages = tabs.flatMap((t) => pagesFor(profile, t).map((p) => pageTopic(app, t, p)))
  const topics: HelpTopic[] = [
    { id: 'relationship', title: `What ${profile.name} includes`, text: `${profile.story}. This includes: ${profile.includes.join('; ')}. It does not include: ${profile.excludes.join('; ')}.`, keywords: ['relationship', 'allowed', 'see', 'access', 'permission'] },
    { id: 'navigation', title: 'Finding your way', text: `Your pages are: ${tabs.map((t) => t.label).join(', ')}. Me, then All sections, lists every page you can open, and says which are not working yet.`, route: `/${app.id}/me/sections`, keywords: ['menu', 'tab', 'pages', 'where'] },
    { id: 'app', title: `What ${appName} is for`, text: app.summary.join(' '), keywords: ['about', 'purpose'] },
    { id: 'demo', title: 'About this demonstration', text: `${appName} is a standalone demonstration. Every person, company, property and figure is fictional, and every connection to another system is simulated. ${app.today}`, keywords: ['real', 'fake', 'fictional', 'demo'] },
    ...pages,
  ]
  const tab = tabForPath(app, pathname)
  const key = pathname.split('/').filter(Boolean)[2]
  const here = tab && (pages.find((t) => t.id === `${tab.key}/${key}`) ?? pages.find((t) => t.id.startsWith(`${tab.key}/`)))
  const pageTitle = here?.title ?? tab?.label ?? 'this page'
  return {
    pageTitle,
    pageText: here?.text ?? app.homeIntro,
    topics,
    starters: [
      ...(here ? [{ label: `What is ${here.title} for?`, topicId: here.id }] : []),
      { label: 'What does my relationship include?', topicId: 'relationship' },
      { label: 'How do I find a page?', topicId: 'navigation' },
      { label: 'Is any of this real?', topicId: 'demo' },
    ],
  }
}
