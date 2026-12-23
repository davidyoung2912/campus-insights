import { cards, faqs, moments } from '../agents/types'
import { links, next, theme, walk, way, type CollabPlan } from './types'

/** Proposed: none of this is built, and nothing is sent or received. It waits for the app to have accounts of its own. */
export const MARKETPLACE_COLLAB: CollabPlan = {
  headline: 'Residents, providers and the team, each with a clear part',
  lead: 'Services around a community work when a late or faulty one is owned. Campus Marketplace is proposed to keep orders, questions and problems with a named provider and a team member.',
  why: ['A late item holds up move-in and nobody is told.', 'Problems go to whoever the resident finds first.', 'A recall or withdrawal has to reach every affected property.', 'Providers need a fair channel without seeing residents’ private lives.'],
  principles: cards([
    ['Always optional', 'Never a condition of a lease.'],
    ['One owner per problem', 'With a response time.'],
    ['Minimum data', 'A provider learns what the order needs.'],
    ['Staff talk stays inside', 'Providers read their own thread.'],
    ['Honest status', 'Simulated or not, the app says which.'],
  ]),
  moments: moments([
    ['A late delivery', 'Resident calls the desk.', 'It shows on the work it holds up and the desk is told.'],
    ['A recall', 'Emails and hope.', 'Said once to every property that has it, with confirmation.'],
    ['A dispute', 'Forwarded around.', 'A case with one timeline and outcome.'],
    ['A new provider', 'Onboarded by mail.', 'A checklist with owners and documents.'],
  ]),
  themes: [
    theme('order', 'Orders', 'Everyone knows what happens next.', [
      way('Order thread', 'Proposed', 'Resident and provider questions on the order.', ['Apart from staff talk', 'Kept on record', 'Limits on content']),
      way('Late item warnings', 'Proposed', 'A delay would reach the work it affects.', ['Move-in and turn links', 'Worded as may affect', 'Owner named']),
      way('Updates for residents', 'Proposed', 'Plain status in their own app.', ['No staff names', 'Dated', 'Their own orders only']),
    ]),
    theme('fix', 'Problems', 'Expected, so tracked.', [
      way('Problem cases', 'Proposed', 'One lead, stages and an outcome.', ['Visible repeats', 'Money at stake with basis', 'Closed with a reason']),
      way('Recalls and withdrawals', 'Proposed', 'Announced once, confirmed by property.', ['Coverage by property', 'Questions answered once', 'Reminders to outstanding']),
      way('Provider accountability', 'Proposed', 'Response times both ways.', ['Our late replies show too', 'Aggregate measures', 'No ranking of people']),
    ]),
    theme('run', 'Running it', 'Inside the team.', [
      way('Listing approval', 'Proposed', 'A second person approves offers and prices.', ['Effective dates', 'Withdrawal logged', 'No pressure selling']),
      way('Provider onboarding', 'Proposed', 'A checklist with documents and owners.', ['State worked out from dates', 'Expiry warnings', 'Suspension visible']),
    ]),
  ],
  walkthroughs: [
    walk('A late move-in kit', 'Illustrative.', [
    ['Provider flags it', 'On the order.'],
    ['The desk is told', 'And sees the resident.'],
    ['An alternative is agreed', 'In the thread.'],
    ]),
    walk('A recall', 'Illustrative.', [
    ['Declared', 'With properties.'],
    ['Confirmed', 'By each.'],
    ['Closed', 'With an outcome.'],
    ]),
  ],
  links: links([
    ['Campus Living', 'Orders and updates', 'The resident’s own app', 'Provider data beyond the order'],
    ['Campus Crew', 'Delivery and installation work', 'Jobs and threads', 'Resident details beyond the job'],
    ['Campus Insights', 'Aggregate service quality', 'Reviews', 'Personal purchases'],
  ]),
  people: cards([
    ['Residents', 'Status and a place to report.'],
    ['Providers', 'Clear expectations and one channel.'],
    ['Community teams', 'Problems with owners.'],
  ]),
  safeguards: ['No card details in the app.', 'Purchases never used to judge a resident.', 'Audiences kept apart.'],
  next: next([
    ['Server, accounts and provider audience', 'Proposed', 'Needed first.'],
    ['Order and recall events', 'Proposed', 'Reserved, not used yet.'],
    ['Problem cases', 'Proposed', 'Would reuse cases built for staff.'],
  ]),
  faq: faqs([
    ['Is any of this built?', 'No. It is a proposal, and the app is a front-end preview with no accounts or server of its own.'],
    ['Would residents have to use it?', 'No.'],
    ['What would a provider learn about me?', 'Only what the order needs.'],
  ]),
}
