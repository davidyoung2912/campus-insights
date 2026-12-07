// A named home for a check that a later phase fills in. It says so and passes, so the script name and CI step exist from the start.
// Usage: node scripts/not-yet.mjs <script-name> <phase>
const [name = 'check', phase = '?'] = process.argv.slice(2)
console.log(`${name}: nothing to check yet (arrives in Phase ${phase} of docs/implementation-plan.md).`)
