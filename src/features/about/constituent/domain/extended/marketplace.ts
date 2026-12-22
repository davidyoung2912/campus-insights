import { later, list, proposed, steps, table, tiles, v, type ExtendedAbout } from './define'

export const MARKETPLACE_ABOUT: ExtendedAbout = {
  technical: {
    audienceNote: 'Marketplace would scope each provider to its own organization, listings and orders, and give it only the details fulfilment needs.',
    trust: ['Price, fees, cancellation terms and who is selling are shown before you agree.', 'No card or bank details are entered or stored in this app.', 'A sponsored listing says it is sponsored.'],
  },
  overview: {
    summary: 'Approved services and local offers for residents and the people they authorise, with accountable providers and clear terms.',
    intro: 'Campus Marketplace is proposed as a trusted, optional layer of services around a community: moving, storage, furniture, cleaning, laundry, local merchants, transport, meals and tech help. It is never a condition of a lease.',
    points: [
      { title: 'Discover', text: 'Approved providers only, targeted by property, dates and eligibility.' },
      { title: 'Book', text: 'A clear price and next step, then a status you can follow.' },
      { title: 'Enjoy', text: 'Tracked support when it goes wrong, and quality that decides who stays.' },
    ],
    items: [
      v('Curated catalog', 'Listings with provider, terms, eligibility and availability.'),
      v('Provider onboarding', 'Identity, insurance, licences and an approval with evidence.'),
      v('Booking, status and support', 'A traceable order and a tracked case.'),
      v('Partner reporting', 'Fulfilment, cancellations, complaints and settlement.'),
      later('Open marketplace and resident resale', 'Only after fraud, safety, moderation and liability controls are designed.'),
      later('Subscriptions, bundles and a wallet', 'After unit economics are proven.'),
    ],
    limits: ['Campus One is not the payment processor and stores no card data.', 'Buying nothing never affects a lease or an essential service.', 'A provider gets only what fulfilment needs.', 'Commercial, tax and merchant-of-record questions are settled before any money moves.'],
    faq: [
      { q: 'Who am I buying from?', a: 'The listing names the provider, who fulfils it, who takes payment and who refunds you.' },
      { q: 'Can a parent pay for me?', a: 'Only for what you delegate, and you can take it back.' },
      { q: 'Is any of it working yet?', a: 'No. It is a preview of personas and pages.' },
    ],
  },
  pages: [
    { path: 'catalog', label: 'Discover and book', title: 'Useful services, honestly described', summary: 'A curated catalog with clear terms.', kicker: 'Discover and book', pose: 'idea', bands: [
      tiles('find', 'Finding something', 'Proposed.', [v('Approved listings', 'Active, paused, expired, rejected or withdrawn, so stale offers disappear.'), v('Targeting', 'By property, place, date and eligibility.'), v('Disclosure', 'Price, fees, cancellation terms and any Campus One relationship.'), later('Personal suggestions', 'From preferences you choose, with a switch to turn them off.')]),
      list('ideas', 'Where we would start', 'A narrow pilot: two or three categories at a few properties.', ['Moving and storage around move-in and move-out, when the need is real.', 'Cleaning and laundry, where quality is easy to measure.', 'Local offers from community partners, with no personal data passed on.'], 'warm'),
    ] },
    { path: 'orders', label: 'Orders and payment', title: 'Know what happens next', summary: 'Bookings, redemptions, payments and refunds.', kicker: 'Orders and payment', pose: 'checklist', bands: [
      steps('life', 'The life of an order', 'Whatever the model: purchase, booking, request, redemption or referral.', [['Request', 'A unique reference, price terms and time.'], ['Confirmed', 'The provider accepts and the next step is stated.'], ['Fulfilled', 'Completed with evidence or your confirmation.'], ['Closed', 'Feedback, or a case if something was wrong.']]),
      list('money', 'Money rules', 'The requirements, in plain words.', ['An approved payment provider handles cards.', 'Payment, refund, dispute and settlement states reconcile against that provider.', 'Refunds need authority, a reason and approval where configured.', 'Commission and payouts follow versioned terms and are reconciled first.'], 'warm'),
    ] },
    { path: 'providers', label: 'For providers', title: 'A controlled channel with fair expectations', summary: 'Onboarding, listings, fulfilment and settlement for merchants.', kicker: 'For providers', pose: 'wave', bands: [
      tiles('onboard', 'Getting listed', 'Proposed.', [v('Verified provider', 'Legal identity, contacts, coverage and settlement details.'), v('Credentials that expire', 'Insurance and licences tracked and reviewed.'), v('Scoped access', 'Own listings and assigned orders only.'), v('Suspension', 'New sales stop at once; records stay.')]),
      table('roles', 'Who does what', 'A starting point to agree with owners.', 'Marketplace roles', ['Role', 'Owns'], [['Provider owner', 'Listings, credentials, settlement view'], ['Fulfilment worker', 'Assigned orders only'], ['Partner manager', 'Admission, terms and quality'], ['Support specialist', 'Orders, refunds and complaints'], ['Finance analyst', 'Commission, reconciliation, economics'], ['Community partner', 'Offers and aggregate results']], 'warm'),
    ] },
    { path: 'support', label: 'Support and quality', title: 'Problems are expected, so they are tracked', summary: 'Cases, repeat failures and measures that decide who stays.', kicker: 'Support and quality', pose: 'thumbs-up', bands: [
      tiles('cases', 'When it goes wrong', 'Proposed.', [v('A tracked case', 'One owner, only the relevant context.'), v('Outcomes recorded', 'Category, resolution, refund or credit and your response.'), v('Repeat detection', 'Recurring failures reach the partner manager.'), later('Loyalty and bundles', 'Only when the economics hold up.')]),
      list('measure', 'How we would know it works', 'Including the costs, not only the sales.', ['Active and repeat users, and listing-to-order conversion.', 'On-time fulfilment, cancellation, refund and complaint rates.', 'Support contacts per order and resident satisfaction.', 'Net contribution after support and operating costs.'], 'warm'),
    ] },
  ],
  next: {
    summary: 'A proposal for a small, well-run services pilot before anything that looks like a marketplace.',
    principle: 'Prove quality, economics and the support burden in a few categories, with the merchant and liability model decided first.',
    horizons: [
      { id: 'now', title: 'First: decide the model', lead: 'Before a single transaction.', items: [
        proposed('Merchant-of-record and liability model', 'Who sells, who refunds, who is liable and how tax is handled.'),
        proposed('Curated catalog and provider approval', 'A short list of vetted providers.'),
      ] },
      { id: 'next', title: 'Next: a pilot', lead: 'A few categories, a few properties.', items: [
        proposed('Booking or referral', 'Confirmation, status and reminders.'),
        proposed('Support cases', 'Tracked, with refunds under authority.'),
        proposed('Provider scorecards', 'Fulfilment, complaints and cancellations.'),
      ] },
      { id: 'later', title: 'Further ahead', lead: 'Only with the pilot’s evidence.', items: [
        proposed('Community partner offers', 'With eligibility and redemption limits.'),
        proposed('Bundles for move-in', 'Storage, furniture and cleaning together.'),
        proposed('Resident resale', 'Only with fraud, safety and moderation controls in place.'),
      ] },
    ],
    boundaries: ['Never a condition of a lease or essential service.', 'Never stores card credentials.', 'Never passes resident data to a provider beyond what fulfilment needs.'],
  },
}
