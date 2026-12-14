// Converts PNG art to WebP for src/assets (npm run art:webp -- <inputDir> <outputDir> [maxSize]). Keeps transparency, never enlarges, 512 px on the long side by default.
import { readdirSync } from 'node:fs'
import { join } from 'node:path'
import sharp from 'sharp'

const [from, to, size = '512'] = process.argv.slice(2)
if (!from || !to) {
  console.error('Usage: npm run art:webp -- <inputDir> <outputDir> [maxSize]')
  process.exit(1)
}
const max = Number(size)
for (const f of readdirSync(from).filter((n) => n.toLowerCase().endsWith('.png'))) {
  const out = join(to, f.replace(/\.png$/i, '.webp'))
  const info = await sharp(join(from, f)).resize({ width: max, height: max, fit: 'inside', withoutEnlargement: true }).webp({ quality: 85, alphaQuality: 100 }).toFile(out)
  console.log(`${f} -> ${out} (${info.width}x${info.height}, ${Math.round(info.size / 1024)} KB)`)
}
