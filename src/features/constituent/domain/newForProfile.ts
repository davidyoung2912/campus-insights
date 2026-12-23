/** What a relationship can newly do, for the card on its Home. Only profiles that gained something are listed. `path` is under the app's base. */
export interface NewForProfile { text: string; path: string; link: string }

export const NEW_FOR_PROFILE: Readonly<Record<string, NewForProfile>> = {
  'crew:technician': { text: 'Record a treatment, part or door repair on a unit, and run a condition check while you are on site.', path: 'jobs', link: 'Open Jobs' },
  'leasing:consultant': { text: 'On the desk, record why a lead did not go ahead.', path: 'desk', link: 'Open the desk' },
  'leasing:leasing_manager': { text: 'Openings running late, with the signed beds affected, sit with your recovery plans.', path: 'recovery', link: 'Open Recovery' },
  'leasing:visitor': { text: 'Each property page lists the monthly fees charged on every lease, beside the rent.', path: '', link: 'Browse' },
  'leasing:verified': { text: 'Ask about a group or summer stay for several beds, and see lease fees beside the rent.', path: 'me', link: 'Go to Me' },
  'leasing:applicant': { text: 'Ask about a group or summer stay for several beds, and see lease fees beside the rent.', path: 'me', link: 'Go to Me' },
}

export const newForProfile = (appId: string, profileCode: string): NewForProfile | undefined => NEW_FOR_PROFILE[`${appId}:${profileCode}`]
