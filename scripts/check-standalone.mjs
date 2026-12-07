// Campus Insights is a standalone product over fictional data: no file in the repo may name a real company.
// The forbidden names are built from pieces so this file does not contain them. Run: `npm run standalone:check`.
import { execFileSync } from 'node:child_process'
import { readFileSync } from 'node:fs'

const FORBIDDEN = [new RegExp(['campus', '[\\s_-]*', 'apartments'].join(''), 'i')]

function findViolations(files, read = (f) => readFileSync(f, 'utf8')) {
  const hits = []
  for (const file of files) {
    for (const re of FORBIDDEN) {
      if (re.test(file)) hits.push(`${file} (file name)`)
    }
    let text
    try { text = read(file) } catch { continue }
    if (text.includes('\u0000')) continue // binary
    text.split('\n').forEach((line, i) => {
      if (FORBIDDEN.some((re) => re.test(line))) hits.push(`${file}:${i + 1}`)
    })
  }
  return hits
}

// Tracked files plus new files that are not ignored: what would be committed.
const listed = execFileSync('git', ['ls-files', '--cached', '--others', '--exclude-standard', '-z'], { encoding: 'utf8' })
const files = listed.split('\0').filter(Boolean)
const hits = findViolations(files)
if (hits.length) {
  console.error(`standalone check failed: a real company name appears in ${hits.length} place(s):\n${hits.slice(0, 40).join('\n')}`)
  process.exit(1)
}
console.log(`standalone check passed (${files.length} files).`)
