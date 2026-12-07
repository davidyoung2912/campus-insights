/**
 * The calculator (docs/tool-drawer-plan.md, `calc`): our own small parser, never `eval`. It is a person's own arithmetic on figures they type, not a business measure.
 * Grammar: + - * / (also × ÷ −), brackets, unary minus, `%` after a number, `of` ("15% of 200"), `ans` (last result) and `m` (memory).
 * As on a desk calculator, adding or taking away a percentage works on the left side: 200 + 10% is 220.
 */
export type Evaluation = { ok: true; value: number } | { ok: false; error: string }

export const MAX_EXPRESSION = 200

interface Term {
  value: number
  /** A bare percentage such as `10%`, so `+` and `−` can apply it to the left side. */
  percent: boolean
}

class CalcError extends Error {}

const TOKEN = /\s*(?:((?:\d{1,3}(?:,\d{3})+|\d+)(?:\.\d*)?|\.\d+)|(ans|of|m)(?![a-z])|([-+*/()%×÷−]))/iy
const SYMBOLS: Readonly<Record<string, string>> = { '×': '*', '÷': '/', '−': '-' }

function tokenize(text: string): (number | string)[] {
  const tokens: (number | string)[] = []
  const source = text.trimEnd()
  TOKEN.lastIndex = 0
  while (TOKEN.lastIndex < source.length) {
    const at = TOKEN.lastIndex
    const m = TOKEN.exec(source)
    if (!m) throw new CalcError(`"${source.slice(at).trim().slice(0, 1)}" is not something the calculator reads.`)
    if (m[1]) tokens.push(Number(m[1].replace(/,/g, '')))
    else tokens.push(m[2] ? m[2].toLowerCase() : SYMBOLS[m[3]!] ?? m[3]!)
  }
  return tokens
}

export interface Variables {
  ans?: number
  memory?: number
}

export function evaluate(expression: string, variables: Variables = {}): Evaluation {
  if (!expression.trim()) return { ok: false, error: 'Type a sum first.' }
  if (expression.length > MAX_EXPRESSION) return { ok: false, error: 'That sum is too long.' }
  try {
    const tokens = tokenize(expression)
    let i = 0
    const take = (t: string): boolean => (tokens[i] === t ? (i++, true) : false)

    const primary = (): number => {
      const t = tokens[i++]
      if (typeof t === 'number') return t
      if (t === 'ans') {
        if (variables.ans === undefined) throw new CalcError('There is no last result yet.')
        return variables.ans
      }
      if (t === 'm') return variables.memory ?? 0
      if (t === '(') {
        const inner = sum()
        if (!take(')')) throw new CalcError('A bracket is not closed.')
        return inner
      }
      throw new CalcError('The sum is not complete.')
    }
    const unary = (): Term => {
      if (take('-')) { const t = unary(); return { value: -t.value, percent: t.percent } }
      if (take('+')) return unary()
      const value = primary()
      return take('%') ? { value: value / 100, percent: true } : { value, percent: false }
    }
    const product = (): Term => {
      let left = unary()
      for (;;) {
        if (take('*') || take('of')) left = { value: left.value * unary().value, percent: false }
        else if (take('/')) {
          const right = unary().value
          if (right === 0) throw new CalcError('Cannot divide by zero.')
          left = { value: left.value / right, percent: false }
        } else return left
      }
    }
    const sum = (): number => {
      let total = product().value
      for (;;) {
        const sign = take('+') ? 1 : take('-') ? -1 : 0
        if (!sign) return total
        const right = product()
        total = right.percent ? total * (1 + sign * right.value) : total + sign * right.value
      }
    }

    const value = sum()
    if (i < tokens.length) throw new CalcError('Something is left over; check the operators and brackets.')
    if (!Number.isFinite(value)) throw new CalcError('The result is too large.')
    return { ok: true, value: tidy(value) }
  } catch (e) {
    if (e instanceof CalcError) return { ok: false, error: e.message }
    throw e
  }
}

/** Drops floating-point noise (0.1 + 0.2 is 0.3) and negative zero. */
export const tidy = (n: number): number => Number(n.toPrecision(12)) || 0

const NUMBER = new Intl.NumberFormat('en-US', { maximumFractionDigits: 6 })
export const showNumber = (n: number): string => NUMBER.format(n)

const signed = (n: number): string => `${n > 0 ? '+' : n < 0 ? '−' : ''}${NUMBER.format(Math.abs(Number(n.toFixed(2))))}`

/**
 * The change from one figure to another, written out. For two percentages it gives both readings, because "up 2 points" and "up 2%" are different claims.
 */
export function describeChange(fromText: string, toText: string, percentages: boolean): Evaluation & { lines?: string[] } {
  const from = evaluate(fromText.replace(/%\s*$/, ''))
  const to = evaluate(toText.replace(/%\s*$/, ''))
  if (!from.ok || !to.ok) return { ok: false, error: 'Type a number in both boxes.' }
  const difference = tidy(to.value - from.value)
  const unit = percentages ? '%' : ''
  const lines = [percentages ? `${signed(difference)} percentage points (${NUMBER.format(to.value)}% less ${NUMBER.format(from.value)}%).` : `${signed(difference)} (${NUMBER.format(to.value)} less ${NUMBER.format(from.value)}).`]
  lines.push(from.value === 0
    ? 'Percent change is not available: it cannot be measured from zero.'
    : `${signed((difference / Math.abs(from.value)) * 100)}% ${percentages ? 'relative change' : 'change'} (the difference divided by ${NUMBER.format(Math.abs(from.value))}${unit}).`)
  return { ok: true, value: difference, lines }
}

export interface TapeLine {
  id: number
  expression: string
  value: number
}

export const TAPE_LIMIT = 30

export function addToTape(tape: readonly TapeLine[], expression: string, value: number): TapeLine[] {
  return [{ id: (tape[0]?.id ?? 0) + 1, expression: expression.trim(), value }, ...tape].slice(0, TAPE_LIMIT)
}
