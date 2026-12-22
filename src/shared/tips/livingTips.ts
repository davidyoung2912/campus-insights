/**
 * The tips for each Campus Living page, six each, shown one at a time like the Campus Insights tips (`TipCard`). Describe only what the page does today: the
 * preview pages say what they will do and that they are not working yet. A page not listed here shows no tip card.
 * An id is `home`, `me`, `settings`, `sections`, or a tab key (`<phase>-<tab>`) for the tab pages that have a preview.
 */
export const LIVING_TIP_CATALOGUE: Readonly<Record<string, readonly string[]>> = {
  updates: [
    'Updates is everything the building has said to you or asked of you. The ones that need you are at the top.',
    'Needs you, All and Done change which updates are listed. The number in brackets is how many there are in each.',
    'A request asks you to do something by a date. A thing to confirm asks you to read some exact words and agree, or say you do not.',
    'The bell at the top of every page shows how many updates you have not opened yet.',
    'Opening an update only marks it as opened. It never confirms anything for you.',
    'How you are told, at the bottom of this page, lets you choose how updates reach you and when.',
  ],
  'update-detail': [
    'This page shows one update in full. Opening it marks it as opened and nothing else.',
    'To confirm something, read the words, tick the box and press Confirm. The exact wording and its version are kept with your answer.',
    'If you do not agree, say why. Your dispute keeps the update open until the building replies.',
    'On a request you can mark it as done, say you cannot, or ask for more time. More time is given once, for seven days.',
    'A quick question takes one tap. You can skip it.',
    'What has happened, at the bottom, lists every step with its time, including what the building did.',
  ],
  notifications: [
    'Here you choose how each kind of update reaches you: in the app, by push, by text message or by email.',
    'Urgent updates and everything in the app are always on, so you cannot miss something important. A padlock marks them.',
    'Quiet hours hold push, text message and email until they end. Urgent updates ignore them.',
    'Push, text message and email are simulated in this demonstration. Nothing is sent anywhere.',
    'What would be sent shows, for each update, what would have happened under your current choices.',
    'Offers are off until you turn them on, and at most one a week would reach you.',
  ],
  home: [
    'Home shows where you are in your lease and what that phase has for you. When you move on, the tabs along the bottom change with you.',
    'The card at the top says which phase you are in and counts the days to the date that matters most right now.',
    'Each card under "In this phase" opens one of the tabs for the phase you are in.',
    'Pages that are not working yet say so. Nothing on a preview page is saved or sent.',
    'Looking for something from earlier or later in your lease? Me, then All sections, lists every page.',
    'The Help button at the top of every page says what the page you are on is for.',
  ],
  me: [
    'Me holds your details, your display settings and the way out. Your name and home come from your lease record.',
    'Your lease dates are shown here exactly as the building holds them.',
    'Display settings change the text size, colours and motion on this device only.',
    'All sections lists every page you can open, including the ones that are not built yet.',
    'Sign out when you share a device. Nothing from your account is kept in the browser afterwards.',
    'On a demonstration account, the Demonstration card moves you to the next phase so you can see how the app changes.',
  ],
  settings: [
    'Text size makes everything bigger or smaller. Extra large suits a phone held at arm length.',
    'Theme can follow your device, or stay light or dark.',
    'High contrast makes text and edges stronger for easier reading.',
    'Reduce motion stops the small animations. Your device\'s own setting always applies too.',
    'These choices are kept on this device only. Another device has its own.',
    'Reset tips brings back every tip you have dismissed with Got It!.',
  ],
  words: [
    'Words we use explains the words you meet around the app, in plain English.',
    'The words are listed in alphabetical order.',
    'Search, at the top of every page or with Ctrl+K, finds this page when you type one of the words.',
    'A confirmation is never given by opening something. You always tick the box yourself.',
    'Simulated means pretended for the demonstration: nothing is sent, paid, signed or unlocked.',
    'These are everyday explanations, not the terms of your lease.',
  ],
  records: [
    'My records brings together your lease, what you were asked to confirm, your move-in record and your repairs.',
    'Each item under "Things you were asked to confirm" opens the update with its exact wording.',
    'A disputed item stays marked as disputed. It is never counted as agreed.',
    'Print makes a paper or PDF copy of this page.',
    'The move-in record is what you entered when you moved in. It is useful to keep until your deposit is settled.',
    'For a copy of everything held about you, open Privacy and my data.',
  ],
  privacy: [
    'This page says what is kept about you and who can see it.',
    'Download my data gives you a CSV file, which opens in any spreadsheet.',
    'Pickup, fast-pass and guest pass codes are left out of the file, because they open things.',
    'Nothing about another resident is in your file.',
    'The file is saved on this device. Delete it if the device is shared.',
    'Everyone and everything in this demonstration is fictional.',
  ],
  family: [
    'Nothing about you is shared until you invite someone and tick what they may see.',
    'Being family gives no access by itself.',
    'Every access has an end: a date, or for a move-in delegate the end of move-in day.',
    'Stop access signs the person out at once.',
    'Who has looked shows when someone opened what you shared.',
    'Nothing is emailed. You pass the invitation link on yourself.',
  ],
  sections: [
    'This page lists everything you can open in Campus Living, grouped by where it lives.',
    'A page marked Preview shows what it will do, with your own dates. It does not work yet.',
    'A page marked Planned is listed so you can see where it will be. It opens a short note.',
    'The groups follow your current phase. When your phase changes, so does this list.',
    'Home is always one tap away from the first tab at the bottom or the left.',
    'Use Back at the top of a page to return to where you were.',
  ],
  'pre-arrival-get-ready': [
    'Get Ready will hold everything to finish before you move in. Today this page is a preview.',
    'The move-in date and the days left come from your lease record.',
    'Documents and signatures and Insurance and guarantor are listed under this tab. They are planned.',
    'Nothing here is saved or sent yet, so there is nothing to lose by looking around.',
    'Your phase changes by itself when your move-in date arrives.',
    'The Help button explains what this page will be for.',
  ],
  'move-in-inspect': [
    'Inspect will walk you through your home on day one. Today this page is a preview.',
    'A written and photographed record of the day you arrive protects you when you leave.',
    'Your move-in date is shown from your lease record.',
    'Nothing here is saved or sent yet.',
    'Your phase moves on after your first week in the building.',
    'The Help button explains what this page will be for.',
  ],
  'daily-pay': [
    'Pay will show what you owe and hand you over to pay. Today this page is a preview.',
    'Campus Living will never take your card details. Payment happens with the building\'s payment provider.',
    'Your home is shown from your lease record.',
    'Nothing here is saved or sent yet, and no amount is shown until it is real.',
    'Fix and Building, the other tabs for this phase, are planned.',
    'The Help button explains what this page will be for.',
  ],
  'community-events': [
    'Events will list what is on near you and let you answer with one tap. Today this page is a preview.',
    'Roommates and Neighbours, the other tabs for this phase, are planned.',
    'Your home is shown from your lease record.',
    'Nothing here is saved or sent yet.',
    'You will be able to collect the events you said yes to in one place.',
    'The Help button explains what this page will be for.',
  ],
  'renewal-offer': [
    'Your offer shows the new rents, the early date and the day it closes.',
    'Answer early to stay at the lower rate.',
    'Your answer records what you intend. It does not sign or end a lease.',
    'You can change your answer until the offer closes.',
    'Group shows who in your household has answered, never what they said.',
    'Compare sets staying, transferring, upgrading and moving out side by side.',
  ],
  'move-out-checklist': [
    'Tick each thing as you finish it. The amounts are estimates of a charge, not a quote.',
    'Your list saves as you go.',
    'Book the move-out inspection and your key return in the last days of your lease.',
    'A time shown as full is taken; pick another.',
    'Booking your key return marks that request done in Updates.',
    'Deposit shows what has been deducted and why.',
  ],
  'move-out-deposit': [
    'The steps show where your deposit has got to.',
    'Each deduction shows its reason, an evidence reference and what you recorded at move-in.',
    'Confirm or dispute a deduction on its update. Opening it is never agreement.',
    'An amount you have not agreed to is on hold, not taken as agreed.',
    'Forwarding address is where your statement and last post would go.',
    'Nothing here moves money.',
  ],
  'move-out-wrap-up': [
    'Donation drop-off lists where to take what you are not keeping.',
    'Never leave the furniture that came with the room.',
    'Final bills is a list of accounts to close for your lease end date.',
    'Ticking a bill only records that you did it. Nothing is cancelled for you.',
    'Farewell has a short check-in after your keys are returned.',
    'Nothing here is sent outside the demonstration.',
  ],
}

const FIXED: Readonly<Record<string, string>> = { '/living': 'home', '/living/me': 'me', '/living/me/settings': 'settings', '/living/me/sections': 'sections', '/living/me/words': 'words', '/living/me/records': 'records', '/living/me/privacy': 'privacy', '/living/me/family': 'family', '/living/me/notifications': 'notifications', '/living/updates': 'updates' }

/** The tip id for a Campus Living address, or null when the page has no tips. */
export function livingTipId(pathname: string): string | null {
  const p = pathname.length > 1 ? pathname.replace(/\/+$/, '') : pathname
  const fixed = FIXED[p]
  if (fixed) return fixed
  if (/^\/living\/updates\/[0-9a-f-]{36}$/i.test(p)) return 'update-detail'
  const m = /^\/living\/([a-z-]+)\/([a-z-]+)$/.exec(p)
  const id = m ? `${m[1]}-${m[2]}` : null
  return id && id in LIVING_TIP_CATALOGUE ? id : null
}
