// Name-binding lint for db/seed/01-synthetic-seed.sql: `npm run db:check`. No SQL Server is needed.
// It is a stand-in for the errors SQL Server reports at compile time ("Invalid column name", "multi-part identifier could not be bound").
// For every statement it finds the aliases in scope and flags `alias.column` references where
//   - the alias is not defined in that statement (a typo, or a column alias used as a table alias), or
//   - the alias is a real table and the column does not exist on it, or
//   - the alias is a CTE or derived table whose select list is explicit and does not output that column.
// It is a heuristic, not a parser: anything it cannot resolve (SELECT *, nested derived tables) is skipped, never guessed.
import { readdirSync } from 'node:fs'
import { parseSchema, read, splitTop, stripComments } from './db-sql.mjs'

const tables = new Map(parseSchema(read('db/01-schema.sql')).map((t) => [t.full.toLowerCase(), new Set([...t.columns.keys()].map((c) => c.toLowerCase()))]))
// Columns added later with ALTER TABLE .. ADD are not in the CREATE TABLE.
for (const m of stripComments(read('db/01-schema.sql')).matchAll(/ALTER TABLE\s+(\w+\.\w+)\s+ADD\s+(?!CONSTRAINT\b)([^;\n]*)/gi)) {
  for (const part of splitTop(m[2])) {
    const col = /^\s*(\w+)/.exec(part)
    if (col && col[1].toUpperCase() !== 'CONSTRAINT') tables.get(m[1].toLowerCase())?.add(col[1].toLowerCase())
  }
}
const seed = readdirSync(new URL('../db/seed', import.meta.url)).filter((f) => f.endsWith('.sql')).sort((a, b) => a.localeCompare(b, 'en', { numeric: true })).map((f) => stripComments(read(`db/seed/${f}`))).join('\n;\n')
const SCHEMAS = new Set(['dw', 'ref', 'sys', 'app', 'ops', 'stg', 'audit', 'sem', 'mycroft', 'cdcsim', 'comm', 'inserted', 'deleted'])
const KW = new Set(['ON', 'WHERE', 'JOIN', 'CROSS', 'LEFT', 'INNER', 'GROUP', 'ORDER', 'OPTION', 'SELECT', 'AND', 'OR', 'WHEN', 'THEN', 'ELSE', 'END', 'AS', 'WITH', 'VALUES', 'UNION', 'TOP', 'SET', 'FROM', 'NOT', 'IN', 'IS', 'NULL', 'OUTER', 'APPLY', 'BEGIN'])
const errors = []

/** Text inside the parentheses that start at `open` (index of '('). */
function balanced(text, open) {
  let depth = 0
  for (let i = open; i < text.length; i++) {
    if (text[i] === '(') depth++
    else if (text[i] === ')' && --depth === 0) return text.slice(open + 1, i)
  }
  return null
}

/** Output column names of a SELECT list, or null when it cannot be known (a star, or an expression with no alias). */
function outputColumns(selectText) {
  const m = selectText.match(/^\s*SELECT\s+(?:DISTINCT\s+)?(?:TOP\s*\(\s*\w+\s*\)\s+)?/i)
  if (!m) return null
  let rest = selectText.slice(m[0].length)
  const from = topLevelIndex(rest, /\bFROM\b/i)
  if (from >= 0) rest = rest.slice(0, from)
  const names = new Set()
  for (const raw of splitTop(rest)) {
    const item = raw.trim()
    if (/(^|\.)\*$/.test(item)) return null
    const asM = item.match(/\bAS\s+(\w+)\s*$/i)
    const tail = item.match(/(?:\)|\w|')\s+(\w+)\s*$/)
    const bare = item.match(/^(?:\w+\.)?(\w+)$/)
    if (asM) names.add(asM[1].toLowerCase())
    else if (bare) names.add(bare[1].toLowerCase())
    else if (tail && !KW.has(tail[1].toUpperCase())) names.add(tail[1].toLowerCase())
    else return null
  }
  return names
}

function topLevelIndex(text, re) {
  let depth = 0
  for (let i = 0; i < text.length; i++) {
    if (text[i] === '(') depth++
    else if (text[i] === ')') depth--
    else if (depth === 0 && re.test(text.slice(i, i + 12)) && text.slice(i).search(re) === 0 && (i === 0 || /\W/.test(text[i - 1]))) return i
  }
  return -1
}

// SQL Server declares one table variable per DECLARE: "DECLARE @a TABLE(..), @b TABLE(..)" does not compile, and every later use then fails too.
const scripts = ['db', 'db/seed'].flatMap((dir) => readdirSync(new URL(`../${dir}`, import.meta.url)).filter((f) => f.endsWith('.sql')).map((f) => `${dir}/${f}`))
for (const path of scripts) {
  for (const st of stripComments(read(path)).split(';')) {
    const at = st.search(/\bDECLARE\s+@/i)
    if (at >= 0 && splitTop(st.slice(at)).slice(1).some((p) => /^\s*@\w+\s+(AS\s+)?TABLE\b/i.test(p))) errors.push(`${path}: a DECLARE holds a second table variable; give each its own DECLARE`)
  }
}

// A reserved word used as a column name or alias is a syntax error ("Incorrect syntax near the keyword 'Off'") that stops a whole batch.
const RESERVED = new Set(('add all alter and any asc backup begin between break browse bulk by cascade case check checkpoint close clustered column commit compute constraint contains continue create cross current cursor database default delete deny desc disk distinct double drop dump else end errlvl escape except exec exists exit external fetch file for foreign freetext from full function goto grant group having holdlock identity if in index inner insert intersect into is join key kill left like lineno load merge national nocheck not null of off offsets on open option or order outer over percent pivot plan precision primary print proc procedure public raiserror read reconfigure references replication restore restrict return revert revoke right rollback rowcount rule save schema select set setuser shutdown some statistics table then to top tran transaction trigger truncate union unique unpivot update use user values varying view waitfor when where while with writetext').split(' '))
for (const path of scripts) {
  const code = stripComments(read(path)).replace(/'(?:[^']|'')*'/g, "''")
  const names = [...code.matchAll(/\bAS\s+([A-Za-z_]\w*)(?=\s*(?:[,)]|\bFROM\b))/gi)].map((m) => m[1])
  for (const m of code.matchAll(/\bDECLARE\s+@\w+\s+TABLE\s*\(/gi)) {
    const body = balanced(code, m.index + m[0].length - 1)
    if (body !== null) names.push(...splitTop(body).map((c) => c.trim().split(/\s+/)[0]).filter((c) => !/^(primary|unique|check|foreign|constraint|index)$/i.test(c.split('(')[0])))
  }
  // CASE ... END and CAST(x AS type) are not names.
  for (const name of new Set(names)) if (RESERVED.has(name.toLowerCase()) && name.toLowerCase() !== 'end') errors.push(`${path}: "${name}" is a reserved word; rename the column or alias`)
}

let statements = 0
for (const st of seed.split(';')) {
  if (!/\b(SELECT|INSERT)\b/i.test(st)) continue
  statements++
  // enc[i] = index of the innermost '(' that contains position i, or -1; parent[open] = the '(' around that one.
  const enc = new Array(st.length).fill(-1)
  const parent = new Map()
  const stack = []
  for (let i = 0; i < st.length; i++) {
    if (st[i] === ')') stack.pop()
    enc[i] = stack.length ? stack[stack.length - 1] : -1
    if (st[i] === '(') { parent.set(i, enc[i]); stack.push(i) }
  }
  const sources = new Map() // alias -> [{ scope, cols }]; cols is a Set of lower-case names, or null when unknown
  const ctes = new Map()
  for (const m of st.matchAll(/(?:\bWITH|,)\s*(\w+)\s+AS\s*\(/gi)) {
    const body = balanced(st, m.index + m[0].length - 1)
    if (body !== null) ctes.set(m[1].toLowerCase(), outputColumns(body))
  }
  // The same alias can be reused in different scopes of one statement (a CTE body and the outer query): a reference uses the nearest scope that defines it.
  const bind = (alias, cols, at) => {
    const key = alias.toLowerCase()
    if (KW.has(alias.toUpperCase())) return
    if (!sources.has(key)) sources.set(key, [])
    sources.get(key).push({ scope: enc[at], cols })
  }
  const resolve = (alias, at) => {
    const list = sources.get(alias)
    for (let sc = enc[at]; ; sc = parent.get(sc) ?? -1) {
      const hit = list.filter((b) => b.scope === sc)
      if (hit.length) return hit.some((b) => b.cols === null) ? null : hit.map((b) => b.cols)
      if (sc === -1) return null
    }
  }
  for (const m of st.matchAll(/\b(?:FROM|JOIN|APPLY)\s+([\w.#@]+)(?:\s+AS)?\s+(\w+)/gi)) {
    const ref = m[1].toLowerCase()
    bind(m[2], tables.get(ref) ?? ctes.get(ref) ?? null, m.index)
  }
  for (const m of st.matchAll(/\b(?:FROM|JOIN|APPLY)\s+([\w.#@]+)\s*(?=\b(?:ON|WHERE|JOIN|CROSS|LEFT|INNER|GROUP|ORDER|OPTION)\b|$)/gi)) {
    const ref = m[1].toLowerCase()
    bind(ref.split('.').pop(), tables.get(ref) ?? ctes.get(ref) ?? null, m.index)
  }
  for (const m of st.matchAll(/\b(?:FROM|JOIN|APPLY)\s*\(/gi)) {
    const open = m.index + m[0].length - 1
    const body = balanced(st, open)
    if (body === null) continue
    const after = st.slice(open + body.length + 2).match(/^\s*(?:AS\s+)?(\w+)(?:\s*\(([^)]*)\))?/i)
    if (!after || KW.has(after[1].toUpperCase())) continue
    let cols = null
    if (after[2]) cols = new Set(after[2].split(',').map((c) => c.trim().toLowerCase()))
    else if (/^\s*SELECT\b/i.test(body)) cols = outputColumns(body)
    bind(after[1], cols, m.index)
  }
  for (const m of st.matchAll(/\bINTO\s+(#?\w+)/gi)) bind(m[1], null, m.index)
  for (const m of st.matchAll(/(?<![\w.'#@])([A-Za-z]\w{0,15})\.([A-Za-z]\w*)\b(?!\()/g)) {
    const a = m[1].toLowerCase()
    if (SCHEMAS.has(a)) continue
    if (!sources.has(a)) { errors.push(`unbound alias ${m[1]}.${m[2]} in: ${st.replace(/\s+/g, ' ').trim().slice(0, 110)}`); continue }
    const sets = resolve(a, m.index)
    if (sets && !sets.some((c) => c.has(m[2].toLowerCase()))) errors.push(`no column ${m[1]}.${m[2]} in: ${st.replace(/\s+/g, ' ').trim().slice(0, 110)}`)
  }
}

// DATEADD with a time part on a DATE value fails at run time ("datepart hour is not supported ... for data type date"). DimDate.DateValue is DATE: cast first.
for (const m of seed.matchAll(/DATEADD\(\s*(?:HOUR|MINUTE|SECOND)\s*,[^,]+,\s*(?:\w+\.DateValue|DATEADD\(\s*DAY)/gi)) errors.push(`time-part DATEADD on a DATE value: ${m[0].slice(0, 100)}`)

if (errors.length) {
  console.error(`db:check (seed binding) failed (${errors.length}):\n${errors.join('\n')}`)
  process.exit(1)
}
console.log(`db:check seed binding passed: ${statements} statements.`)
