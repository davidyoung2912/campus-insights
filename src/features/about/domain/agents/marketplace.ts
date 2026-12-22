import { agent, cards, faqs, measures, moments, type AppPlan } from './types'

export const MARKETPLACE_PLAN: AppPlan = {
  headline: 'The right service, honestly described',
  lead: 'Campus Marketplace is proposed. Its intelligence would help residents find and follow services, and help the team keep quality high, without ever pushing a sale.',
  why: [
    'Moving, storage and cleaning are needed at predictable moments and go wrong in predictable ways. Good help shows terms clearly and follows the order until it is done.',
    'Trust is fragile when money and residents meet, so sponsored items say so, suggestions use only preferences people chose, and nothing here ever touches a lease or an essential service.',
  ],
  tailored: cards([['Choice stays with you', 'Suggestions are optional and can be switched off.'], ['Terms before agreement', 'Price, fees and cancellation are shown first.'], ['Minimum shared', 'A provider receives only what fulfilment needs.'], ['Quality over volume', 'Repeated failures outrank commission.']]),
  moments: moments([['Move-out week', 'Searches unknown sites under pressure.', 'Sees approved movers for the date with clear terms.'], ['A missed delivery', 'Explains the problem to two companies.', 'One tracked case with the order history attached.']]),
  agents: [
    agent('finder', 'Service Finder', 'Proposed', 'Helps match a need to an approved listing.', 'Residents and authorised family', 'A search or question.', ['Understands the need', 'Shows active, eligible listings with terms', 'Says when an item is sponsored'], 'A short, clear list.', 'Explains and drafts', 'Buys or books without confirmation.', 'Less searching and fewer surprises.'),
    agent('order', 'Order Follower', 'Proposed', 'Keeps a booking from going quiet.', 'Buyers and providers', 'A status change or silence.', ['Watches agreed response times', 'Drafts an update', 'Opens a case'], 'A status or case.', 'Handles routine steps', 'Issues a refund or moves money.', 'Fewer support contacts.'),
    agent('quality', 'Provider Quality Watch', 'Proposed', 'Sees repeat problems before residents stop trusting.', 'Partner managers', 'A cluster of complaints or an expiring licence.', ['Groups issues', 'Flags credentials', 'Prepares a review'], 'A provider review packet.', 'Prepares for approval', 'Suspends or admits a provider alone.', 'A catalogue worth using.'),
    agent('listing', 'Listing Checker', 'Proposed', 'Makes offers accurate before they appear.', 'Providers and reviewers', 'A listing is added or changed.', ['Checks required terms are present', 'Flags unclear or risky claims', 'Routes for approval'], 'Review notes.', 'Explains and drafts', 'Publishes a listing.', 'Fewer misunderstandings and disputes.'),
  ],
  connects: cards([['With Living', 'Offers appear at the lease moments where they help.'], ['To Insights', 'Aggregate quality and economics only.']]),
  never: ['Store card or bank details or move money', 'Make a purchase a condition of anything', 'Pass resident data beyond fulfilment', 'Hide sponsorship'],
  rollout: cards([['1. Quality controls', 'Listing and provider checks.'], ['2. Order help', 'Tracking and cases.'], ['3. Finding', 'Optional suggestions once the catalogue is trustworthy.']]),
  measures: measures([['Reliable fulfilment', 'On-time rate and cancellations', 'Complaints per order'], ['Worth it', 'Repeat use and net contribution', 'Undisclosed promotion, which must be zero']]),
  faq: faqs([['Will I be targeted?', 'Only with preferences you chose, and you can turn suggestions off.'], ['Is any of this built?', 'No. It is a proposal.']]),
}
