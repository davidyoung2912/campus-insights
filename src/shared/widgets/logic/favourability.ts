/** Direction and good-or-bad are different facts: occupancy up is good, cancellations up is bad. Both are shown, in words and a symbol as well as colour. */

export type Trend = 'UP' | 'DOWN' | 'FLAT' | 'UNKNOWN'
export type Favourability = 'FAVORABLE' | 'UNFAVORABLE' | 'NEUTRAL' | 'NOT_APPLICABLE'
export type Tone = 'good' | 'bad' | 'neutral'
export type Arrow = 'up' | 'down' | 'flat' | 'none'

export interface ChangeDisplay {
  arrow: Arrow
  tone: Tone
  /** The spoken form: "Up, favourable". */
  words: string
}

const DIRECTION: Readonly<Record<Trend, { arrow: Arrow; word: string }>> = {
  UP: { arrow: 'up', word: 'Up' },
  DOWN: { arrow: 'down', word: 'Down' },
  FLAT: { arrow: 'flat', word: 'Flat' },
  UNKNOWN: { arrow: 'none', word: 'Direction unknown' },
}

const JUDGEMENT: Readonly<Record<Favourability, { tone: Tone; word: string }>> = {
  FAVORABLE: { tone: 'good', word: 'favourable' },
  UNFAVORABLE: { tone: 'bad', word: 'unfavourable' },
  NEUTRAL: { tone: 'neutral', word: 'neutral' },
  NOT_APPLICABLE: { tone: 'neutral', word: '' },
}

export function changeDisplay(trend?: string, favourability?: string): ChangeDisplay {
  const d = DIRECTION[(trend as Trend) ?? 'UNKNOWN'] ?? DIRECTION.UNKNOWN
  const j = JUDGEMENT[(favourability as Favourability) ?? 'NOT_APPLICABLE'] ?? JUDGEMENT.NOT_APPLICABLE
  return { arrow: d.arrow, tone: j.tone, words: j.word ? `${d.word}, ${j.word}` : d.word }
}

export type Severity = 'NONE' | 'INFO' | 'WARNING' | 'CRITICAL'

/** The card's attention level as a badge: absent for NONE, so a calm card stays calm. */
export function severityDisplay(severity?: string): { tone: 'info' | 'watch' | 'bad'; label: string } | null {
  switch (severity) {
    case 'INFO': return { tone: 'info', label: 'For information' }
    case 'WARNING': return { tone: 'watch', label: 'Needs a look' }
    case 'CRITICAL': return { tone: 'bad', label: 'Needs action' }
    default: return null
  }
}
