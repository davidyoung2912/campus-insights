/**
 * Title case for the words in a header bar (page headers, dialogs and docked panels), so "Finance workspace" reads "Finance Workspace" wherever the words came from. Short joining words stay
 * small unless they begin or end the title, and a word that already holds a capital (NOI, FP&A, McKinley) is left as it is. Framework-free.
 */
const SMALL = new Set(['a', 'an', 'and', 'as', 'at', 'but', 'by', 'for', 'from', 'in', 'nor', 'of', 'on', 'or', 'per', 'the', 'to', 'vs', 'with'])

export function titleCase(title: string): string {
  const words = title.split(' ')
  return words.map((word, i) => {
    if (/\p{Lu}/u.test(word)) return word
    // A word after a colon starts a new part of the title.
    const starts = i === 0 || i === words.length - 1 || words[i - 1]!.endsWith(':')
    if (!starts && SMALL.has(word)) return word
    return word.replace(/\p{L}/u, (c) => c.toUpperCase())
  }).join(' ')
}
