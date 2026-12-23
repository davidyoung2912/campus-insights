/** What an introduction says about the helper (Winston or Hudson) and the Tools drawer in the apps other than Campus Insights. Say only what they do today (HelperSheet, EverydayToolDrawer). */
export const helperIntro = (appName: string, helper: string): readonly string[] => [
  `Open ${helper} from the top bar on any page to read what that page is for.`,
  `Ask a question in plain words, or pick a suggested one. Answers come from the help written for ${appName}.`,
  `${helper} does not look at your account and changes nothing. For anything about your own situation, ask a person at the property.`,
]

export const toolsIntro: readonly string[] = [
  'Open Tools from the top bar (or press Alt+T) for the calculator, the term clock and tools that work on a list shown on the page.',
  'On a wide screen, Tools stays beside the page while you move around.',
  'They use what is on screen and what you type. They change nothing.',
]
