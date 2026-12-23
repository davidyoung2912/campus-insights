import type { MarketingAudience, MarketingCampaign, MarketingExperiment, MarketingPack, MarketingWorkspace } from '../../../shared/api/types'
import type { Mark, MarkState, PictureData } from '../../../shared/visual/logic/model'
import { money, PACING_WORDS } from './leasingMarketing'

/**
 * The marketing manager's pages as pictures (docs/visual-pages-plan.md, VP9). Every word, date and figure is the server's; a ratio is never worked out here and a value the
 * server does not have is hatched, never 0.
 */

export const versionRowId = (id: string) => `mk-version-${id}`
export const landingRowId = (id: string) => `mk-landing-${id}`
export const feedbackRowId = (id: string) => `mk-feedback-${id}`

const percent = (v: number | null) => (v == null ? 'Not available' : `${v.toFixed(1)}%`)
const forms = (n: number) => `${n} ${n === 1 ? 'form' : 'forms'}`

type Step = [MarkState, string]

/** Draft, review and published for one version; the last step says what became of it. */
function steps(id: string, group: string, row: string, status: string): Mark[] {
  const step = (key: string, label: string, [state, stateText]: Step): Mark => ({ id: `${id}-${key}`, group, row, label, state, stateText })
  const draft: Step = status === 'DRAFT' ? ['current', 'Being written'] : ['done', 'Done']
  const review: Step = status === 'DRAFT' ? ['later', ''] : status === 'IN_REVIEW' ? ['current', 'Waiting'] : ['done', 'Done']
  const published: Step = status === 'PUBLISHED' ? ['done', 'Live'] : status === 'SUPERSEDED' ? ['later', 'Replaced'] : status === 'RETIRED' ? ['later', 'Taken off'] : ['later', '']
  return [step('draft', 'Draft', draft), step('review', 'Review', review), step('published', 'Published', published)]
}

export function versionStepsPicture(versions: MarketingWorkspace['versions']): PictureData {
  return { kind: 'steps', title: 'Where each version of the words is', marks: versions.flatMap((v) => steps(v.id, `${v.propertyName}, version ${v.versionNo}`, versionRowId(v.id), v.status)) }
}

export function landingStepsPicture(pages: MarketingWorkspace['landingPages']): PictureData {
  return { kind: 'steps', title: 'Where each page version is', marks: pages.flatMap((p) => steps(p.id, `${p.campaignCode}, version ${p.versionNo}`, landingRowId(p.id), p.status)) }
}

export function listingTilesPicture(listings: MarketingWorkspace['listings']): PictureData {
  return {
    kind: 'tiles', title: 'What to fix on each listing',
    marks: listings.flatMap((l): Mark[] => {
      const row = `mk-l-${l.propertyId}`
      if (l.issues.length === 0) return [{ id: `${l.propertyId}-ok`, group: l.propertyName, row, label: 'Nothing to fix', state: 'good', stateText: 'Good' }]
      return l.issues.map((i): Mark => ({ id: `${l.propertyId}-${i.code}`, group: l.propertyName, row, label: i.text, state: i.blocks ? 'bad' : 'watch', stateText: i.blocks ? 'Fix first' : 'Look' }))
    }),
  }
}

/** When each listing's words were last checked. One never checked has no date, so it is only in the tiles. */
export function listingRailPicture(listings: MarketingWorkspace['listings'], today: string): PictureData {
  return {
    kind: 'rail', title: 'Words last checked', today,
    marks: listings.flatMap((l): Mark[] => (l.verifiedOn ? [{ id: l.propertyId, label: l.propertyName, date: l.verifiedOn, state: 'neutral', stateText: 'Checked', row: `mk-l-${l.propertyId}` }] : [])),
  }
}

export function coverageBarsPicture(coverage: number | null): PictureData {
  return {
    kind: 'bars', title: 'Forms with a known campaign', limit: 100,
    marks: [{ id: 'coverage', label: 'Known campaign', value: coverage, valueText: percent(coverage), hidden: coverage === null, state: 'neutral' }],
  }
}

export function campaignFormsPicture(campaigns: readonly MarketingCampaign[], title: string): PictureData {
  return {
    kind: 'bars', title,
    marks: campaigns.map((c): Mark => ({ id: c.id, label: c.name, value: c.leads, valueText: forms(c.leads), state: 'neutral', detail: [c.channelLabel, c.propertyName] })),
  }
}

export function experimentBarsPicture(e: MarketingExperiment): PictureData {
  const bar = (id: string, title: string | null, views: number, leads: number): Mark => ({
    id, label: `${id}: ${title ?? 'No published page'}`, value: views, valueText: `${views} views, ${forms(leads)}`, target: e.minimumViews, targetText: `${e.minimumViews} needed`, state: 'neutral',
  })
  return { kind: 'bars', title: 'Views of each title', marks: [bar('A', e.currentTitle, e.viewsA, e.leadsA), bar('B', e.variantTitle, e.viewsB, e.leadsB)] }
}

export function campaignSpanPicture(campaigns: readonly MarketingCampaign[], today: string): PictureData {
  return {
    kind: 'span', title: 'Campaigns over time', today,
    marks: [...campaigns].sort((a, b) => a.startDate.localeCompare(b.startDate)).map((c): Mark => ({
      id: c.id, label: c.name, date: c.startDate, end: c.endDate, row: `mk-c-${c.id}`,
      state: c.warnings.length > 0 ? 'watch' : c.endDate < today ? 'done' : 'neutral',
      stateText: c.warnings.length > 0 ? 'Look' : c.endDate < today ? 'Ended' : 'Nothing to flag', detail: [c.propertyName, ...c.warnings],
    })),
  }
}

/** Spent against what was planned to date, on one money scale. */
export function spendBarsPicture(campaigns: readonly MarketingCampaign[]): PictureData {
  return {
    kind: 'bars', title: 'Spent against plan to date',
    marks: campaigns.map((c): Mark => {
      const none = c.pacing === 'NO_DATA'
      const word = PACING_WORDS[c.pacing] ?? c.pacing
      return {
        id: c.id, label: c.name, value: none ? null : c.spent, hidden: none, valueText: none ? word : money(c.spent),
        target: c.plannedToDate, targetText: `planned ${money(c.plannedToDate)}`, state: c.pacing === 'ON' ? 'good' : none ? 'neutral' : 'watch', stateText: word,
        detail: [`Budget ${money(c.budget)}`, c.propertyName],
      }
    }),
  }
}

export function packBarsPicture(pack: MarketingPack): PictureData {
  return {
    kind: 'bars', title: 'Spend to applications',
    marks: pack.content.rows.map((r, i): Mark => ({
      id: String(i), label: r.campaignCode, value: r.spent, valueText: `${money(r.spent)}, ${forms(r.leads)}, ${r.toured} toured, ${r.applied} applied`, state: 'neutral', detail: [r.propertyName, r.channel],
    })),
  }
}

/** One picture for each step, so sources can be compared. */
export function qualityBarsPictures(rows: MarketingWorkspace['quality']): PictureData[] {
  return ([
    ['Contacted, by source', 'reached', 'reachedPercent'], ['Toured, by source', 'toured', 'touredPercent'], ['Applied, by source', 'applied', 'appliedPercent'],
  ] as const).map(([title, count, share]): PictureData => ({
    kind: 'bars', title, limit: 100,
    marks: rows.map((q): Mark => ({
      id: q.source, label: q.source, value: q[share], hidden: q[share] === null, valueText: `${percent(q[share])}, ${q[count]} of ${forms(q.leads)}`,
      state: q.tooFew ? 'watch' : 'neutral', stateText: q.tooFew ? 'Too few to compare' : '',
    })),
  }))
}

export function themeBarsPicture(themes: MarketingWorkspace['themes']): PictureData {
  return {
    kind: 'bars', title: 'Comments by theme',
    marks: themes.map((t): Mark => ({ id: t.theme, label: t.label, value: t.count, valueText: `${t.count}, ${t.lowRatings} rated 2 or less`, state: t.lowRatings > 0 ? 'watch' : 'neutral' })),
  }
}

export function ratingDotsPicture(feedback: MarketingWorkspace['feedback']): PictureData {
  return {
    kind: 'dots', title: 'Ratings by date, out of 5', limit: 5,
    marks: [...feedback].sort((a, b) => a.receivedOn.localeCompare(b.receivedOn)).map((f): Mark => ({
      id: f.id, label: f.themeLabel, date: f.receivedOn, value: f.rating, valueText: `${f.rating} of 5`, state: f.rating <= 2 ? 'watch' : 'good', stateText: f.propertyName, row: feedbackRowId(f.id),
    })),
  }
}

/** The server's three groups, which together are the people with a form. */
export function audienceSplitPicture(a: MarketingAudience): PictureData {
  const part = (id: string, label: string, value: number, state: MarkState): Mark => ({ id, label, value, valueText: String(value), state, stateText: label })
  return { kind: 'split', title: 'Who can be sent to', marks: [part('eligible', 'Can be sent', a.eligible, 'good'), part('consent', 'No marketing consent', a.noConsent, 'later'), part('limit', 'At the limit', a.atLimit, 'watch')] }
}
