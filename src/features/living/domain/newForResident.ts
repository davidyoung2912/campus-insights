/** What the office can now be asked, per lease phase, for the card on Home. The asks themselves come from the server (AskCatalog); the form is on Me. */
export const ASK_LINE: Readonly<Record<string, string>> = {
  PRE_ARRIVAL: 'Confirm you are arriving, share roommate preferences or ask for an accommodation.',
  MOVE_IN: 'Locked out, or a key or fob missing? Tell the office from your phone.',
  DAILY: 'Ask for parking, a pet, storage or a room change, or report a lost fob.',
  COMMUNITY: 'Ask for parking, a pet, storage or a room change.',
  RENEWAL: 'Ask for a room change or an add-on, or raise a change to your lease.',
  MOVE_OUT: 'Report a lost key or fob, or send another request.',
}

export const askLine = (stageCode: string): string => ASK_LINE[stageCode] ?? 'Send the office a request and see where it stands.'
