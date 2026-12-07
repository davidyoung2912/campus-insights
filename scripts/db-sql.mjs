// Shared reader for db/01-schema.sql: a small, purpose-built parser, not a T-SQL parser. It understands the one shape the schema uses:
//   IF OBJECT_ID(N'schema.Table',N'U') IS NULL CREATE TABLE schema.Table( column definitions and constraints );
// Used by check-schema.mjs, check-seed.mjs and gen-drop-all.mjs. No SQL Server is needed.
import { readFileSync } from 'node:fs'

export const read = (path) => readFileSync(new URL(`../${path}`, import.meta.url), 'utf8')
export const stripComments = (sql) => sql.replace(/\/\*[\s\S]*?\*\//g, '').replace(/--[^\n]*/g, '')

/** Splits on commas that are not inside parentheses. */
export function splitTop(text) {
  const parts = []
  let depth = 0
  let start = 0
  for (let i = 0; i < text.length; i++) {
    const c = text[i]
    if (c === '(') depth++
    else if (c === ')') depth--
    else if (c === ',' && depth === 0) {
      parts.push(text.slice(start, i))
      start = i + 1
    }
  }
  parts.push(text.slice(start))
  return parts.map((p) => p.trim()).filter(Boolean)
}

const norm = (type) => type.replace(/\s+/g, '').toUpperCase()

/** Every table in file order: { schema, name, full, columns: Map(name -> {type, nullable, hasDefault, identity, inlinePk}), pk: string[], fks: [{columns, refTable, refColumns, name}], uniques: [{name, columns}] }. */
export function parseSchema(sqlText) {
  const sql = stripComments(sqlText)
  const tables = []
  const header = /CREATE TABLE (\w+)\.(\w+)\s*\(/g
  for (let m = header.exec(sql); m; m = header.exec(sql)) {
    let depth = 1
    let i = header.lastIndex
    while (depth > 0 && i < sql.length) {
      if (sql[i] === '(') depth++
      else if (sql[i] === ')') depth--
      i++
    }
    const body = sql.slice(header.lastIndex, i - 1)
    const table = { schema: m[1], name: m[2], full: `${m[1]}.${m[2]}`, columns: new Map(), pk: [], fks: [], uniques: [], checks: [] }
    for (const part of splitTop(body)) {
      const cons = /^CONSTRAINT\s+(\w+)\s+([\s\S]*)$/i.exec(part)
      if (cons) {
        const [, name, rest] = cons
        let r
        if ((r = /^PRIMARY KEY\s*(?:CLUSTERED\s*)?\(([^)]*)\)/i.exec(rest))) table.pk = r[1].split(',').map((c) => c.trim().replace(/\s+(ASC|DESC)$/i, ''))
        else if ((r = /^FOREIGN KEY\s*\(([^)]*)\)\s*REFERENCES\s+(\w+\.\w+)\s*\(([^)]*)\)/i.exec(rest))) table.fks.push({ name, columns: r[1].split(',').map((c) => c.trim()), refTable: r[2], refColumns: r[3].split(',').map((c) => c.trim()) })
        else if ((r = /^UNIQUE\s*(?:NONCLUSTERED\s*)?\(([^)]*)\)/i.exec(rest))) table.uniques.push({ name, columns: r[1].split(',').map((c) => c.trim()) })
        else if (/^CHECK/i.test(rest)) table.checks.push(name)
        else table.checks.push(name)
        continue
      }
      const col = /^(\w+)\s+(\w+(?:\s*\([^)]*\))?)([\s\S]*)$/.exec(part)
      if (!col) continue
      const [, cname, ctype, rest] = col
      const inlinePk = /PRIMARY KEY/i.test(rest)
      table.columns.set(cname, { type: norm(ctype), nullable: !/NOT NULL/i.test(rest) && !inlinePk, hasDefault: /\bDEFAULT\b/i.test(rest), identity: /\bIDENTITY\b/i.test(rest), inlinePk })
      if (inlinePk) table.pk = [cname]
    }
    tables.push(table)
  }
  return tables
}

/** Names of the views created with CREATE [OR ALTER] VIEW, in file order. */
export function parseViews(sqlText) {
  return [...stripComments(sqlText).matchAll(/CREATE\s+(?:OR\s+ALTER\s+)?VIEW\s+(\w+\.\w+)/gi)].map((m) => m[1])
}

export function parseIndexNames(sqlText) {
  return [...stripComments(sqlText).matchAll(/CREATE\s+(?:UNIQUE\s+)?(?:NONCLUSTERED\s+)?INDEX\s+(\w+)\s+ON\s+(\w+\.\w+)/gi)].map((m) => ({ name: m[1], table: m[2] }))
}

/** Schemas the script creates, in creation order. */
export function parseSchemas(sqlText) {
  return [...stripComments(sqlText).matchAll(/CREATE SCHEMA (\w+)/gi)].map((m) => m[1])
}

/** Table-valued and scalar functions the script creates (CREATE [OR ALTER] FUNCTION schema.name). */
export function parseFunctions(sqlText) {
  return [...stripComments(sqlText).matchAll(/CREATE\s+(?:OR\s+ALTER\s+)?FUNCTION\s+(\w+\.\w+)/gi)].map((m) => m[1])
}
