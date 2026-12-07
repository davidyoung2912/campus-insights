// Offline secret scan over the files git tracks (npm run secrets:check). Prints file, line and pattern id, never the matched text. Exit 1 on any finding.
import { execFileSync } from 'node:child_process'
import { readFileSync, statSync } from 'node:fs'
import { scanText } from './lib/secretPatterns.mjs'

const files = execFileSync('git', ['ls-files', '-z'], { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 }).split('\0').filter(Boolean)
const SKIP = /\.(png|webp|jpg|jpeg|gif|ico|woff2?|ttf|pdf|zip)$/i
const findings = []
let scanned = 0
for (const f of files) {
  if (SKIP.test(f)) continue
  let size = 0
  try { size = statSync(f).size } catch { continue }
  if (size > 2 * 1024 * 1024) continue
  const text = readFileSync(f, 'utf8')
  scanned++
  for (const hit of scanText(text)) findings.push(`${f}:${hit.line} ${hit.id}`)
}
if (findings.length > 0) {
  console.error(`secrets:check FAILED: ${findings.length} possible secret${findings.length === 1 ? '' : 's'}\n${findings.join('\n')}\nRemove it and rotate the credential. A known harmless sample can carry the marker "secrets:allow" on its line.`)
  process.exit(1)
}
console.log(`secrets:check passed (${scanned} files).`)
