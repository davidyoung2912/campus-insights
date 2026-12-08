/**
 * The "what is it worth?" arithmetic on the About site. Every input is the visitor's own assumption; nothing is measured, and the app does not promise any of it.
 * Amounts of different kinds (yearly rent, a one-off recovery, staff time) are never added together. A blank or impossible input gives no value, never zero.
 */

export interface Field { key: FieldKey; label: string; start: number; min: number; max: number; step: number }
export type FieldKey = 'beds' | 'rent' | 'months' | 'points' | 'turned' | 'days' | 'balance' | 'recover' | 'people' | 'hours' | 'cost'
export type Inputs = Record<FieldKey, string>

/** Starting values are made up for the demonstration portfolio and are there to be replaced. */
export const FIELDS: readonly Field[] = [
  { key: 'beds', label: 'Beds', start: 11000, min: 1, max: 1_000_000, step: 100 },
  { key: 'rent', label: 'Monthly rent per bed', start: 850, min: 1, max: 100_000, step: 10 },
  { key: 'months', label: 'Months on a lease', start: 12, min: 1, max: 12, step: 1 },
  { key: 'points', label: 'Occupancy points gained', start: 1, min: 0, max: 100, step: 0.5 },
  { key: 'turned', label: 'Beds turned each year', start: 5000, min: 0, max: 1_000_000, step: 100 },
  { key: 'days', label: 'Days sooner ready', start: 1, min: 0, max: 60, step: 0.5 },
  { key: 'balance', label: 'Past-due balance today', start: 600000, min: 0, max: 1_000_000_000, step: 10000 },
  { key: 'recover', label: 'Share of it recovered (%)', start: 10, min: 0, max: 100, step: 1 },
  { key: 'people', label: 'People who build reports', start: 20, min: 0, max: 100_000, step: 1 },
  { key: 'hours', label: 'Hours saved each, per week', start: 2, min: 0, max: 60, step: 0.5 },
  { key: 'cost', label: 'Cost of an hour', start: 40, min: 0, max: 10_000, step: 1 },
]

export const WORKING_WEEKS = 48

export const startingInputs = (): Inputs => Object.fromEntries(FIELDS.map((f) => [f.key, String(f.start)])) as Inputs

export interface Line { key: string; title: string; value: number | null; working: string; caution: string }

const read = (inputs: Inputs, key: FieldKey): number | null => {
  const f = FIELDS.find((x) => x.key === key)!
  const text = inputs[key].trim()
  const n = Number(text)
  return text !== '' && Number.isFinite(n) && n >= f.min && n <= f.max ? n : null
}

const n0 = (n: number) => n.toLocaleString('en-US', { maximumFractionDigits: 1 })
const money = (n: number) => `$${Math.round(n).toLocaleString('en-US')}`

export function valueLines(inputs: Inputs): Line[] {
  const v = Object.fromEntries(FIELDS.map((f) => [f.key, read(inputs, f.key)])) as Record<FieldKey, number | null>
  const line = (key: string, title: string, needs: FieldKey[], work: (x: Record<FieldKey, number>) => [number, string], caution: string): Line => {
    if (needs.some((k) => v[k] === null)) return { key, title, value: null, working: 'Fill in the figures above to see this.', caution }
    const [value, working] = work(v as Record<FieldKey, number>)
    return { key, title, value, working, caution }
  }
  return [
    line('occupancy', 'Rent from filling more beds', ['beds', 'points', 'rent', 'months'], (x) => {
      const more = (x.beds * x.points) / 100
      return [more * x.rent * x.months, `${n0(more)} more beds × ${money(x.rent)} × ${n0(x.months)} months`]
    }, 'A year’s rent, before concessions and the cost of winning those leases.'),
    line('turns', 'Rent from ready units sooner', ['turned', 'days', 'rent'], (x) => {
      const daily = (x.rent * 12) / 365
      return [x.turned * x.days * daily, `${n0(x.turned)} beds × ${n0(x.days)} days × $${daily.toFixed(2)} a day`]
    }, 'Only real if those days could otherwise have been rented.'),
    line('collections', 'Cash recovered once', ['balance', 'recover'], (x) => [(x.balance * x.recover) / 100, `${money(x.balance)} × ${n0(x.recover)}%`], 'A one-off, not a yearly gain.'),
    line('time', 'Staff time freed each year', ['people', 'hours', 'cost'], (x) => [x.people * x.hours * WORKING_WEEKS * x.cost, `${n0(x.people)} people × ${n0(x.hours)} hours × ${WORKING_WEEKS} weeks × ${money(x.cost)}`], 'Time to spend on other things, not money saved unless it changes what you pay.'),
  ]
}

/**
 * The visitor's figures as the part of a link after the "#", which a browser never sends to a server. Only the known fields are read back, and only as plain numbers
 * or blank (a blank stays blank, so a recipient never sees a figure the sender did not have).
 */
export const figuresToHash = (inputs: Inputs): string => `#${new URLSearchParams(FIELDS.map((f) => [f.key, inputs[f.key].trim()])).toString()}`

export function figuresFromHash(hash: string): Inputs {
  const given = new URLSearchParams(hash.replace(/^#/, ''))
  const inputs = startingInputs()
  for (const f of FIELDS) {
    const v = given.get(f.key)
    if (v !== null && /^(\d{1,10}(\.\d{1,4})?)?$/.test(v)) inputs[f.key] = v
  }
  return inputs
}

export const formatMoney = (value: number | null): string => (value === null ? 'Not available' : money(value))

/** Which parts of the product work on each line. */
export const VALUE_LEVERS: Readonly<Record<string, readonly string[]>> = {
  occupancy: ['Pace against target and last year, early enough to act', 'Floor-plan pricing with a projected sell-out date', 'Funnel and channel views that show where leases are lost'],
  turns: ['A turn board with at-risk units first', 'Warnings for stuck stages and failed inspections', 'A turn capacity tool for crew planning'],
  collections: ['A worklist with promises to pay', 'A warning when promises break or balances age', 'Payment plans worked out beside the account'],
  time: ['One definition per measure, calculated once', 'Scheduled reports, packs and exports built by the server', 'Tools that start from the page instead of a side spreadsheet'],
}
