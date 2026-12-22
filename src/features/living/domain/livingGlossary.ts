/** The words Campus Living uses, in plain English (framework-free). Each says what the word means in this app today; nothing is a legal definition. */
export interface Word { term: string; meaning: string }

export const LIVING_WORDS: readonly Word[] = [
  { term: 'Lease phase', meaning: 'Where you are in your lease: Pre-Arrival, Move-In, Daily Routine, Community, Renewal or Move-Out. It decides which tabs you see.' },
  { term: 'Notice', meaning: 'Something your building tells you. Read it and, if you like, dismiss it.' },
  { term: 'Status update', meaning: 'News about something you are following, such as a repair or a deposit.' },
  { term: 'Request', meaning: 'Something you are asked to do by a date. You can mark it done, say you cannot, or ask once for more time.' },
  { term: 'Confirmation', meaning: 'Exact words you are asked to read and confirm. Opening them confirms nothing: you tick the box yourself.' },
  { term: 'Dispute', meaning: 'Saying you do not agree, with a reason. The item stays open.' },
  { term: 'Quick question', meaning: 'A one-tap rating after something happened. You can skip it.' },
  { term: 'Quiet hours', meaning: 'The hours when push, text message and email wait. Urgent updates ignore them.' },
  { term: 'Simulated', meaning: 'Pretended for the demonstration: nothing is sent, paid, signed or unlocked.' },
  { term: 'Reference code', meaning: 'A short code that stands for a document or a booking. The app keeps the code, not the document.' },
  { term: 'Guarantor', meaning: 'A person who agrees to pay if a resident does not.' },
  { term: 'Fast-pass', meaning: 'The code you show when you arrive on move-in day.' },
  { term: 'Loading zone', meaning: 'The place and time to unload when you move in.' },
  { term: 'Ledger', meaning: 'The list of your charges and what has been paid.' },
  { term: 'Deposit', meaning: 'Money held for the length of your lease and returned after move-out, less any agreed deductions.' },
  { term: 'On hold', meaning: 'A deposit amount that is not agreed yet, because you disputed it or have not answered.' },
  { term: 'Early rate', meaning: 'The renewal price offered until a set date; after it, the standard rate applies.' },
  { term: 'Household', meaning: 'You and the people you share your home with. A roommate is named only if they choose to share their first name.' },
  { term: 'Preview', meaning: 'A page that shows what it will do but does not work yet.' },
  { term: 'Planned', meaning: 'A page or idea that is not built yet.' },
]
