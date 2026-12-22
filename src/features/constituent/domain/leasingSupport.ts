import { z } from 'zod'

/**
 * Campus Leasing family sharing and supporter pages (LSG12): framework-free slugs, the fixed family answers, the guarantor preview and form checks. What a supporter may see, how long a share lasts and
 * what an estimate adds up are the server's decisions (LeasingSupportRules.cs); nothing here decides them.
 */
export const SUPPORT_SLUGS = {
  tour: 'family-friendly-tour-mode',
  shortlist: 'shared-property-shortlist',
  costs: 'housing-cost-and-fee-guide',
  faq: 'family-leasing-faq',
  party: 'coordinated-tour-party-and-logistics',
  notes: 'tour-notes-and-prospect-controlled-sharing',
  guarantor: 'guarantor-process-preview',
  moveIn: 'move-in-travel-and-logistics-guide',
  privacy: 'prospect-privacy-and-share-controls',
  contact: 'leasing-team-contact-and-callback-request',
  notifications: 'family-notification-preferences',
  family: 'verified-handoff-to-campus-family',
} as const

export const SHARED_TAB_SLUGS = ['tour', 'shortlist', 'party', 'notes', 'privacy'] as const

export const FAMILY_FAQ_VERSION = 'LSG-FAMILY-FAQ-1'

export interface FamilyAnswer { topic: string; question: string; answer: string }

/** Fixed public answers. A question about one student's application or lease is answered by the student's own account, not here. */
export const FAMILY_FAQ: readonly FamilyAnswer[] = [
  { topic: 'Visiting', question: 'Can I come on a tour?', answer: 'Yes. The student books the tour and says how many people are coming. If they share it with you, you see where and when it is.' },
  { topic: 'Parking', question: 'Is there parking?', answer: 'It differs by property. The cost guide shows each property’s published parking fee, or says there is none on site.' },
  { topic: 'Utilities', question: 'Which utilities are included?', answer: 'It differs by property. The published facts say what is included and what is billed separately by use.' },
  { topic: 'Safety', question: 'What safety features are there?', answer: 'Ask the leasing team about a property’s entry and lighting arrangements. This app gives no safety score or ranking.' },
  { topic: 'Moving in', question: 'What happens on move-in day?', answer: 'The move-in guide shows arrival, parking and unloading. The student’s own times appear only in their account unless they share them.' },
  { topic: 'Guarantor', question: 'Will I be asked to be a guarantor?', answer: 'Not by looking here. A guarantor is invited from the student’s application, and only a signed agreement creates any responsibility.' },
  { topic: 'Contact', question: 'How do I reach the leasing team?', answer: 'Ask for a callback from the contact page. The team does not discuss a student’s application with you.' },
  { topic: 'Privacy', question: 'Can I see the student’s application or lease?', answer: 'No. The student, or a verified signer, must use their own account.' },
]

export const GUARANTOR_STEPS: readonly { title: string; detail: string }[] = [
  { title: 'The student applies', detail: 'A guarantor is only asked for from inside a real application.' },
  { title: 'An invitation', detail: 'The student invites the person, who makes their own account.' },
  { title: 'Identity and income', detail: 'An identity check and proof of income are typical.' },
  { title: 'Read and sign', detail: 'Responsibility arises only from the signed agreement, not from this page.' },
]

export const MAX_NOTES = 500

export const shareSchema = z.object({
  supporterEmail: z.email('Enter the supporter’s email address.'),
  days: z.coerce.number().int().min(1, 'Choose from 1 to 60 days.').max(60, 'Choose from 1 to 60 days.'),
  includeNotes: z.boolean(),
  includePlanLinks: z.boolean(),
  allowCallbackLink: z.boolean(),
  tourReference: z.string(),
  tourNotes: z.string().max(MAX_NOTES, `Use at most ${MAX_NOTES} characters.`),
})
export type ShareValues = z.input<typeof shareSchema>

export const callbackSchema = z
  .object({
    propertyId: z.string().min(1, 'Choose a property.'),
    topic: z.string().min(1, 'Choose what it is about.'),
    note: z.string().max(300, 'Use at most 300 characters.').refine((v) => !v.includes('@'), 'Leave email addresses out of the note.'),
    preference: z.enum(['EMAIL', 'PHONE']),
    phone: z.string(),
    linkShareId: z.string(),
  })
  .refine((v) => v.preference !== 'PHONE' || v.phone.replace(/\D/g, '').length >= 7, { path: ['phone'], message: 'Enter a phone number.' })
export type CallbackValues = z.infer<typeof callbackSchema>

export const usd = (amount: number): string => new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 2 }).format(amount)
