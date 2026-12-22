import type { AppId } from '../../shared/product/product'
import type { CompanionPose } from '../../shared/ui/companionPoses'

/** The shape of an app drawn by the constituent frame: tabs, pages and profiles. Kept here so the apps and their About sites can both read the app data. */

/** Preview: the page shape is shown but nothing behind it works. Planned: not in the first version at all. */
export type PageStatus = 'Preview' | 'Planned'

/** The colour area of a tab (the same set Campus Living uses). */
export type TabArea = 'blue' | 'gold' | 'teal' | 'pink' | 'plum'

export interface PageDef {
  key: string
  label: string
  /** One sentence on what the page is for. */
  intro: string
  /** What the page will let a person do, from the proposal. */
  willDo: readonly string[]
  status: PageStatus
  /** The build phase of the plan that delivers it, for example FAM2. */
  phase: string
  /** The section of docs/Campus_Ecosystem_Constituent_Audience_Expansion_Proposal.md it comes from. */
  source: string
  pose: CompanionPose
}

export interface TabDef {
  key: string
  label: string
  area: TabArea
  /** The first page is the tab's landing page (at the tab's own address). */
  pages: readonly PageDef[]
  /** One sentence for the tab card on Home. */
  blurb: string
}

export interface ProfileDef {
  code: string
  name: string
  /** One line on who this is, shown on the sign-in button. */
  story: string
  /** The tab keys this relationship reaches. Home and Me are always reachable. */
  tabs: readonly string[]
  /** Where a tab shows only some of its pages: tab key to page keys. */
  pageAccess?: Readonly<Record<string, readonly string[]>>
  /** The first-visit introduction for this relationship: who they are here, and the first three things to do. */
  welcome: { intro: string; firstSteps: readonly string[] }
  /** What this person is trying to achieve, shown on the introduction. */
  goals?: readonly string[]
  includes: readonly string[]
  excludes: readonly string[]
  /** What a tab this profile cannot reach says. */
  lockedNote: string
}

export interface AppDef {
  id: AppId | 'living'
  /** Where the app is mounted when it is not at /<id> (a preview persona: /<id>/preview). */
  base?: string
  /** What Home says under the heading. */
  homeIntro: string
  /** What the Me page calls the relationship card. */
  relationshipHeading: string
  /** True for an app that opens without signing in (Campus Leasing): its first profile is the default. */
  publicEntry: boolean
  /** Words for the Learn More page: what the app will do, in a few lines. */
  summary: readonly string[]
  /** What is true of the app today. */
  today: string
  tabs: readonly TabDef[]
  profiles: readonly ProfileDef[]
}

/** The address an app is mounted at. */
export const appBase = (app: AppDef): string => app.base ?? `/${app.id}`

export const page = (key: string, label: string, intro: string, willDo: readonly string[], phase: string, source: string, pose: CompanionPose, status: PageStatus = 'Preview'): PageDef =>
  ({ key, label, intro, willDo, status, phase, source, pose })

