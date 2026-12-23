import { cards, faqs, moments } from '../agents/types'
import { links, next, theme, walk, way, type CollabPlan } from './types'

export const FAMILY_COLLAB: CollabPlan = {
  headline: 'Help from family, exactly as far as the relationship allows',
  lead: 'Family members help most when they know what is asked of them and nothing that is not theirs. Campus Family makes the tasks, notices and questions clear, and keeps the student in charge of what a supporter sees.',
  why: [
    'A guarantor who does not know a signature is due delays a move-in.',
    'A family that sees too much erodes a student’s independence.',
    'Questions about payment and documents bounce between offices.',
    'Move-day help often depends on one person’s memory.',
  ],
  principles: cards([
    ['The relationship is the permission', 'Guarantor, payer and emergency contact each get a smaller, different view.'],
    ['The student decides', 'Supporter and delegate roles are given by the resident, for what and how long they choose.'],
    ['Plain status', 'Every task says what, by when and where that came from.'],
    ['Nothing on your behalf', 'No action is taken for you, and none as the resident.'],
    ['Emergencies cannot be turned off', 'And they are the only thing an emergency contact gets.'],
  ]),
  moments: moments([
    ['A signature is due', 'The family hears when it is late.', 'It is on their task list with a date, and overdue says so.'],
    ['A question about a guaranty', 'An email that goes nowhere.', 'A question tied to the guaranty that staff can answer.'],
    ['Move-in day', 'A chain of texts.', 'A delegate has the appointment, tasks and a way to report a delay.'],
    ['A building notice', 'Passed on second hand.', 'It reaches those the relationship covers, within consent.'],
  ]),
  themes: [
    theme('resident', 'With your student', 'On their terms.', [
      way('Family supporter', 'Built', 'The resident chooses what you see about the move, for how long.', ['Move progress, tasks they give, property guides and building notices', 'Choices, questions and approved answers', 'No money, documents, maintenance or messages']),
      way('Move-in delegate', 'Built', 'Help with arrival day only.', ['Appointment and a text pass', 'A simulated pickup by task code at the front desk', 'Report a delay and keep contact details']),
      way('Shared status', 'Built', 'See how the move is going.', ['Only what was chosen', 'No key or door access', 'It ends when the resident ends it']),
    ]),
    theme('office', 'With the property team', 'Clear tasks, clear answers.', [
      way('Task centre', 'Built', 'Documents to sign and proof to send, with deadlines.', ['Overdue and due soon first', 'Why you cannot act, when you cannot', 'Updates list shows where each stands']),
      way('Questions on your guaranty and payments', 'Built', 'Ask a question tied to the thing it is about.', ['Staff see the context without you repeating it', 'Answers stay with the record', 'No legal advice is given']),
      way('Invitations', 'Built', 'A person on the property team invites you for one relationship.', ['The link carries nothing about the resident', 'It can be revoked until you activate', 'You set your own sign-in']),
    ]),
    theme('notices', 'Staying informed', 'The right news, not everything.', [
      way('Move-in and property notices', 'Built', 'A checklist and notices in plain words.', ['Choose which you receive', 'Family copies only for whole-property notices', 'Nothing is actually sent']),
      way('Emergency notices', 'Built', 'For an emergency contact, the only thing shown.', ['Cannot be turned off', 'No location tracking', 'Follow emergency services first']),
      way('A plain-status Updates list', 'Built', 'Where your own tasks have got to.', ['No staff names', 'Only your own records', 'Short and dated']),
    ]),
  ],
  walkthroughs: [
    walk('A guarantor before move-in', 'From invitation to done.', [
      ['Invited', 'By the property team, by link.'],
      ['Activate', 'And see only your relationship.'],
      ['Do the tasks', 'Sign and send proof, both simulated.'],
      ['Ask if unsure', 'A question tied to the guaranty.'],
    ]),
    walk('A delegate on arrival day', 'When the student cannot do it all.', [
      ['The student gives the role', 'For arrival only.'],
      ['See the appointment', 'And the tasks given.'],
      ['Report a delay', 'The property team sees it.'],
      ['It ends', 'With the arrival, or when the student ends it.'],
    ]),
  ],
  links: links([
    ['Your student (Campus Living)', 'What they share and delegate', 'Roles they grant and revoke', 'Maintenance, messages, community life'],
    ['Property team', 'Tasks, questions, delay reports, notices', 'Task centre and notices', 'Internal staff talk'],
    ['Campus Leasing', 'A family’s interest as visitors', 'Public pages', 'No lead history in Family'],
    ['Campus Insights', 'Counts of overdue guarantor tasks', 'A property channel, counts only', 'Your name or documents'],
  ]),
  people: cards([
    ['Guarantors', 'What to do, by when, and a place to ask.'],
    ['Authorized payers', 'Only the charges they are named for, and a question about them.'],
    ['Emergency contacts', 'Only what is urgent.'],
    ['Students', 'Help without losing control.'],
  ]),
  safeguards: [
    'The server enforces the relationship, not the screen.',
    'No staff account reaches Family and no family account reaches staff screens.',
    'Proof is a reference code; documents are never stored.',
    'Sharing more is the resident’s choice, and nothing is shared by default.',
  ],
  next: next([
    ['Staff review of proof', 'Proposed', 'Accepting or returning what you send is not built.'],
    ['Booking an appointment', 'Proposed', 'Not built.'],
    ['Real delivery of notices', 'Partly built', 'Choices and a log exist; nothing is sent.'],
  ]),
  faq: faqs([
    ['Can I see my student’s messages?', 'No.'],
    ['Can my student take a role back?', 'Yes, supporter and delegate roles are theirs to give and end.'],
    ['Is a notice actually sent?', 'No. The demonstration shows what would have been.'],
  ]),
}
