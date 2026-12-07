// Fails when src/shared/api/schema.d.ts is out of date with the OpenAPI file. Fix with `npm run api:gen`.
import { execFileSync } from 'node:child_process'
import { mkdtempSync, readFileSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'

const spec = 'docs/CampusInsights_API_OpenAPI_3.1.yaml'
const committed = 'src/shared/api/schema.d.ts'
const out = join(mkdtempSync(join(tmpdir(), 'ci-api-')), 'schema.d.ts')
execFileSync('npx', ['openapi-typescript', spec, '-o', out], { stdio: 'ignore', shell: process.platform === 'win32' })
const norm = (f) => readFileSync(f, 'utf8').replace(/\r\n/g, '\n')
if (norm(out) !== norm(committed)) {
  console.error(`api:gen:check failed: ${committed} is stale. Run \`npm run api:gen\` and commit the result.`)
  process.exit(1)
}
console.log('api:gen:check passed.')
