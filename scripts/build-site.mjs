// Assembles public/ (gitignored build output) from the Fable output in build/, site/index.html, the fonts and solid-js, and stamps the commit.
//
// Adapted from field-laboratory's scripts/build-site.mjs, with these differences, each deliberate:
//   - the page's source is site/index.html (the laboratory's is index.html at the root);
//   - NO data/ directory is shipped (the laboratory's is 133 MB of test captures; a public page reads the relay). The two exceptions are the saved picks, outbox/picks/*.json (a few KB each), copied to public/picks/, and the college football zone maps,
//     site/cfb-map/<ESPN event id>.json (one game each, as field-laboratory's runner printed them), joined into public/cfb-map.json (`src/CfbMap.fs` reads it);
//   - the test modules (Verify, Suite, VerifyMain) are not copied: tests do not belong on the site;
//   - the commit stamp REFUSES anything that is not a 40-hex SHA. The laboratory writes "unknown" when git is unavailable, which would make every
//     later "is the live site on this commit" comparison quietly meaningless.
//
// public/version.txt holds the full commit SHA. The deploy compares it with the live site's copy, and the post-deploy step asserts the live copy equals
// the commit it just published: a 200 alone is not proof (an assets Worker with an empty directory also answers 200).
import { cp, mkdir, rm, readFile, writeFile, readdir } from 'node:fs/promises'
import { createHash } from 'node:crypto'
import { existsSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join, basename } from 'node:path'

const ROOT = join(dirname(fileURLToPath(import.meta.url)), '..') + '/'

export const commitSha = (env = process.env, run = args => execFileSync('git', args, { cwd: ROOT, encoding: 'utf8' })) => {
  const fromEnv = (env.GITHUB_SHA ?? '').trim()
  const sha = fromEnv !== '' ? fromEnv : run(['rev-parse', 'HEAD']).trim()
  if (!/^[0-9a-f]{40}$/.test(sha)) throw new Error(`the commit SHA is not 40 hex characters: ${JSON.stringify(sha)}`)
  return sha
}

/** Cloudflare Assets `_headers`. The bundle and fonts are content-addressed or never change in place, so they are
 *  immutable; the HTML and version stamp must revalidate every time or a deploy would not reach returning visitors. Pure. */
export const headersFile = bundleName => `/app.*.js
  Cache-Control: public, max-age=31536000, immutable
/fonts/*
  Cache-Control: public, max-age=31536000, immutable
/index.html
  Cache-Control: no-cache
/
  Cache-Control: no-cache
/version.txt
  Cache-Control: no-cache
/*
  X-Content-Type-Options: nosniff
  Referrer-Policy: strict-origin-when-cross-origin
`

/** The zone maps (`[{ name, text }]`, one game each) as the one file the page reads, keyed by the game's id. A file whose name is not its game's id, or two files for one
 *  game, is refused: the page would show a map on the wrong card or silently drop one. Pure. */
export const joinZoneMaps = (files, comparisons = []) => {
  const games = {}
  for (const { name, text } of files) {
    const map = JSON.parse(text)
    const id = String(map?.game?.id)
    if (name !== `${id}.json`) throw new Error(`zone map ${name} is for game ${id}`)
    if (id in games) throw new Error(`two zone maps for game ${id}`)
    games[id] = map
  }
  // What each team then did, beside its map (site/cfb-actual/*.json, as field-laboratory's runner printed it). A result is attached only to the exact map it was compared against.
  for (const { name, text } of comparisons) {
    const run = JSON.parse(text)
    if (run?.meta?.synthetic !== false) throw new Error(`comparison ${name} is not stated to be of real plays`)
    for (const result of run.results) {
      const id = String(result?.game?.id)
      if (result.status !== 'COMPARED') throw new Error(`comparison ${name}: game ${id} is ${result.status}, not COMPARED`)
      const map = files.find(f => f.name === `${id}.json`)
      if (map === undefined) throw new Error(`comparison ${name}: no zone map for game ${id}`)
      if (createHash('sha256').update(map.text).digest('hex') !== result.mapSha256) throw new Error(`comparison ${name}: game ${id} was compared against a different map`)
      if (games[id].actual !== undefined) throw new Error(`two comparisons for game ${id}`)
      games[id].actual = result
    }
  }
  return JSON.stringify({ games })
}

/** The Fable output files that ship. Test modules do not. Pure. */
export const ships = file => !/^(Verify|VerifyMain|Suite|Fixtures|FixturesNode)\.(js|js\.map)$/.test(basename(file))

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const OUT = `${ROOT}public`
  const required = [
    ['build/Program.js', 'run `dotnet fable src/Tonight.fsproj --outDir build` first: the Fable output is missing'],
    ['node_modules/solid-js/dist/solid.js', 'run `npm ci` first: solid-js is missing'],
    ['site/index.html', 'the page source is missing'],
  ]
  for (const [path, hint] of required) {
    if (!existsSync(`${ROOT}${path}`)) { console.error(`build-site: ${path} not found: ${hint}`); process.exit(1) }
  }

  await rm(OUT, { recursive: true, force: true })
  await mkdir(OUT, { recursive: true })
  await cp(`${ROOT}fonts`, `${OUT}/fonts`, { recursive: true })

  const jsonIn = async dir => Promise.all((await readdir(dir)).filter(f => f.endsWith('.json')).sort().map(async name => ({ name, text: await readFile(`${dir}/${name}`, 'utf8') })))
  await writeFile(`${OUT}/cfb-map.json`, joinZoneMaps(await jsonIn(`${ROOT}site/cfb-map`), await jsonIn(`${ROOT}site/cfb-actual`)))

  // The saved picks (outbox/picks: recorded from the page by picks-record, reconstructed by picks-reconstruct), so the page can show a past day's picks from the SAME origin, no third party and no relay
  // route. Only the per-day JSON files (a few KB each); README.md and latest.json are not shipped. This is the one place the site ships anything out of outbox/ (owner, 2026-12-18: the picks are saved
  // for later retrieval, and the page reads them back).
  for (const [from, to] of [['outbox/picks', 'picks'], ['outbox/picks/reconstructed', 'picks/reconstructed'], ['outbox/picks/reconstructed-v2', 'picks/reconstructed-v2'], ['outbox/picks/reconstructed-v3', 'picks/reconstructed-v3']]) {
    await mkdir(`${OUT}/${to}`, { recursive: true })
    for (const f of (await readdir(`${ROOT}${from}`).catch(() => [])).filter(f => /^\d{4}-\d{2}-\d{2}\.json$/.test(f))) await cp(`${ROOT}${from}/${f}`, `${OUT}/${to}/${f}`)
  }

  // The design tokens are GENERATED from the typed modules, not hand-written in
  // the page: the CSS variables the desk uses ARE `Palette.tokenOf(...)` and
  // `Typography.fontFamily(...)`, so a colour or font on screen cannot drift from
  // the source of truth. index.html carries a `<!--DESIGN-TOKENS-->` marker; the
  // concrete `:root` + `@font-face` block is injected here, at build time.
  const Palette = await import(`${ROOT}build/Palette.js`)
  const Typography = await import(`${ROOT}build/Typography.js`)

  // allSemantics is stakes-descending: Must, Watch, Discovery, Caution, Quiet.
  // Each theme's variables come from `Palette.tokenIn` / `Palette.groundOf`; the
  // page defines them once per theme and never names a hex.
  const themes = Array.from(Palette.allThemes)
  const DAYLIGHT = themes.find(t => Palette.themeAttr(t) === 'light')
  const EVENING = themes.find(t => Palette.themeAttr(t) === 'dark')
  const themeVars = theme => {
    const [must, watch, discovery, caution, quiet] =
      Array.from(Palette.allSemantics).map(s => Palette.cssValue(Palette.tokenIn(theme, s)))
    const g = Palette.groundOf(theme)
    const v = t => Palette.cssValue(t)
    return `--must:${must};--watch:${watch};--discovery:${discovery};--caution:${caution};--quiet:${quiet};` +
      `--bg:${v(g.Bg)};--card:${v(g.Card)};--card2:${v(g.Card2)};--rule:${v(g.Rule)};` +
      `--edge-strong:${v(g.EdgeStrong)};--text:${v(g.Text)};--dim:${v(g.Dim)};--dim-text:${v(g.DimText)};` +
      `--red:${v(g.Red)};--violet:${v(g.Violet)};`
  }
  // allFonts: ChakraPetch (identity), DmSans (body).
  const [identityFont, bodyFont] = Array.from(Typography.allFonts).map(Typography.fontFamily)

  // The score's face comes from the ROLE, not from a position in allFonts. Reading
  // it as `bodyFont` would be true today and wrong the moment either moves, and
  // the whole claim of these tokens is that what is on screen IS what the typed
  // modules say. Role order in `allRoles` is Label, Data, Score, ... — indexed
  // rather than named because Fable gives union cases no stable JS name, which is
  // the same reason scripts/typography-check.mjs identifies roles by their style.
  const SCORE_ROLE_INDEX = 2
  const scoreRole = Array.from(Typography.allRoles)[SCORE_ROLE_INDEX]
  const scoreFont = Typography.fontFamily(Typography.fontOf(scoreRole))
  if (!/DM Sans/.test(scoreFont)) {
    console.error(`build-site: the Score role resolved to ${scoreFont}, not DM Sans — ` +
      `allRoles order changed and SCORE_ROLE_INDEX ${SCORE_ROLE_INDEX} no longer points at Score`)
    process.exit(1)
  }

  const fontFace = (family, weight, file) =>
    `@font-face{font-family:'${family}';font-style:normal;font-weight:${weight};` +
    `font-display:swap;src:url('./fonts/${file}') format('woff2');}`

  // A RANGE, NOT A VALUE, and the two emitters are kept apart on purpose.
  //
  // `font-weight: 100 1000` in an @font-face is what tells the browser the file
  // carries a `wght` axis over that interval. Writing a single value here against
  // a variable file is the quiet failure: the face loads, every weight renders,
  // and the browser synthesises them off one instance instead of interpolating —
  // so `font-variation-settings: 'wght' 420` moves nothing and reports nothing.
  //
  // The bounds come from `Typography.SCORE_WGHT_MIN/MAX` rather than from two
  // literals here, so the range the build DECLARES and the range `scoreAxisCss`
  // CLAMPS to cannot drift apart. They were separate numbers in the first draft of
  // this change, which is exactly the shape of defect this file exists to prevent.
  const variableFontFace = (family, lo, hi, file) =>
    `@font-face{font-family:'${family}';font-style:normal;font-weight:${lo} ${hi};` +
    `font-display:swap;src:url('./fonts/${file}') format('woff2');}`

  // --font-score is a THIRD token that resolves to the same string as --font-body
  // today, because both are DM Sans. They are separate tokens because the ROLES
  // are separate: the score was grouped with --font-identity in index.html until
  // 2026-10-08, and reading it off --font-body instead would make a future
  // divergence between the body voice and the score invisible.
  //
  // Explained HERE rather than as a CSS comment inside `:root`. The first draft
  // put it in the emitted stylesheet, where it shipped in every page byte and sat
  // where `tokenFrom` in design-tokens-check.mjs regexes for `--name:` — a
  // comment mentioning other token names inside the block those names are parsed
  // out of is a trap, even while it happens not to match.
  // The stored theme is applied before first paint by a one-line inline script. The key and the two values come from Palette
  // (themeStorageKey, themeAttr), so this script and the toggle in Program.fs cannot disagree about either.
  const themeBoot = `<script>try{var t=localStorage.getItem(${JSON.stringify(Palette.themeStorageKey)});` +
    `if(t===${JSON.stringify(Palette.themeAttr(DAYLIGHT))}||t===${JSON.stringify(Palette.themeAttr(EVENING))})document.documentElement.setAttribute('data-theme',t)}catch(e){}</script>`
  // One <meta name=theme-color> per scheme, from the same tokens, so the browser chrome matches the page.
  const themeColorMeta =
    `<meta name="theme-color" content="${Palette.cssValue(Palette.groundOf(DAYLIGHT).Bg)}" media="(prefers-color-scheme: light)">\n` +
    `<meta name="theme-color" content="${Palette.cssValue(Palette.groundOf(EVENING).Bg)}" media="(prefers-color-scheme: dark)">`
  const designTokens = `${themeBoot}<style id="design-tokens">
  ${fontFace('Chakra Petch', 600, 'chakra-petch-600.woff2')}
  ${fontFace('Chakra Petch', 700, 'chakra-petch-700.woff2')}
  ${variableFontFace('DM Sans', Typography.SCORE_WGHT_MIN, Typography.SCORE_WGHT_MAX, 'dm-sans-variable.woff2')}
  :root{
    color-scheme:light;
    ${themeVars(DAYLIGHT)}
    --font-identity:${identityFont};--font-body:${bodyFont};--font-score:${scoreFont};
  }
  @media (prefers-color-scheme: dark){
    :root:not([data-theme="light"]){
      color-scheme:dark;
      ${themeVars(EVENING)}
    }
  }
  :root[data-theme="dark"]{
    color-scheme:dark;
    ${themeVars(EVENING)}
  }
  </style>`

  const MARKER = '<!--DESIGN-TOKENS-->'
  const indexSrc = await readFile(`${ROOT}site/index.html`, 'utf8')
  if (!indexSrc.includes(MARKER)) {
    console.error(`build-site: ${MARKER} not found in site/index.html — cannot inject the design tokens`)
    process.exit(1)
  }
  // ONE hashed bundle instead of ~80 unbundled ES modules (45 Fable stdlib + app modules).
  // The entry is the Fable output's Program.js; solid-js resolves through its "browser"
  // export condition, the same build the old vendor/solid.js copy existed to select (the
  // `module` field points at the SSR renderer, which yields a page with no reactivity and
  // no error). Test modules are not imported by Program.js, so they cannot ship.
  // Imported here, not at the top: check-scaffold imports this module for its pure exports (`commitSha`, `ships`,
  // `headersFile`) in CI steps that run before `npm ci`, and a static import would fail them with ERR_MODULE_NOT_FOUND.
  const { build: esbuild } = await import('esbuild')
  const built = await esbuild({
    entryPoints: [`${ROOT}build/Program.js`],
    bundle: true,
    format: 'esm',
    minify: true,
    conditions: ['browser'],
    target: 'es2022',
    write: false,
    logLevel: 'warning',
    outfile: `${OUT}/app.js`,
  })
  const code = built.outputFiles[0].contents
  const hash = createHash('sha256').update(code).digest('hex').slice(0, 10)
  const bundleName = `app.${hash}.js`
  await writeFile(`${OUT}/${bundleName}`, code)

  const THEME_MARKER = '<!--THEME-COLOR-->'
  if (!indexSrc.includes(THEME_MARKER)) {
    console.error(`build-site: ${THEME_MARKER} not found in site/index.html — the browser chrome colour would not follow the theme`)
    process.exit(1)
  }
  let html = indexSrc.replace(MARKER, designTokens).replace(THEME_MARKER, themeColorMeta)
  html = html.replace(/\s*<script type="importmap">[\s\S]*?<\/script>/, '')
  const entryTag = '<script type="module" src="./build/Program.js"></script>'
  if (!html.includes(entryTag)) {
    console.error(`build-site: ${entryTag} not found in site/index.html — cannot point the page at the bundle`)
    process.exit(1)
  }
  html = html.replace(entryTag, `<script type="module" src="./${bundleName}"></script>`)
  await writeFile(`${OUT}/index.html`, html)
  await writeFile(`${OUT}/_headers`, headersFile(bundleName))
  await writeFile(`${OUT}/manifest.json`, JSON.stringify({
    name: 'FIELD Tonight',
    short_name: 'FIELD',
    start_url: '/',
    display: 'standalone',
    background_color: '#101418',
    theme_color: '#101418',
    description: "Today's slate across every sport, with a brief for every game.",
  }, null, 2) + '\n')

  const sha = commitSha()
  await writeFile(`${OUT}/version.txt`, sha + '\n')
  const size = (await readFile(`${OUT}/index.html`, 'utf8')).length
  console.log(`build-site: public/ assembled (index.html ${size} bytes, version ${sha.slice(0, 8)})`)
}
