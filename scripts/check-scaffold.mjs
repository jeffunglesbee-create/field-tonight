// What the scaffold promises, checked: the Worker is named for the repo, the page exists, the build stamps a real commit,
// and the build output is not tracked. Each check below is first proven able to fail (--self-test hands it a deliberately
// broken input, and a wrong expectation that MUST be refused).
//
// Usage: node scripts/check-scaffold.mjs --self-test     (the logic, on synthetic input)
//        node scripts/check-scaffold.mjs                 (the repository; run `npm run build` first)
import { readFileSync, existsSync, statSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { dirname, join, basename } from 'node:path'
import { commitSha } from './build-site.mjs'

const root = join(dirname(fileURLToPath(import.meta.url)), '..')

/** The `name = "..."` of a wrangler.toml, or null. Only a top-level key on its own line counts. Pure. */
export const workerName = toml => (toml.match(/^name\s*=\s*"([^"]+)"\s*$/m) ?? [])[1] ?? null

/** Does .gitignore ignore the build output? Pure. */
export const ignoresPublic = gitignore => gitignore.split('\n').some(l => l.trim() === 'public/' || l.trim() === '/public/' || l.trim() === 'public')

/** Problems with the scaffold, each a sentence. Empty means none. Pure: it is handed the facts. */
export const problems = ({ repoName, toml, gitignore, indexBytes, version }) => {
  const out = []
  const name = workerName(toml)
  if (name !== repoName) out.push(`wrangler.toml names the Worker ${JSON.stringify(name)} but the repository is ${JSON.stringify(repoName)}: in every FIELD repo the Worker name is the repo name`)
  if (!/^compatibility_date\s*=\s*"\d{4}-\d{2}-\d{2}"/m.test(toml)) out.push('wrangler.toml has no compatibility_date')
  if (!/^directory\s*=\s*"\.\/public"/m.test(toml)) out.push('wrangler.toml does not serve ./public')
  if (!ignoresPublic(gitignore)) out.push('.gitignore does not ignore public/: the build output must not be tracked (a copy of the source is not the source)')
  if (!(indexBytes > 0)) out.push('site/index.html is missing or empty')
  if (!/^[0-9a-f]{40}$/.test(version ?? '')) out.push(`public/version.txt is not a 40-hex commit SHA: ${JSON.stringify(version)}`)
  return out
}

const selfTest = () => {
  const bad = []
  const eq = (n, g, w) => { if (JSON.stringify(g) !== JSON.stringify(w)) bad.push(`${n}: got ${JSON.stringify(g)}, want ${JSON.stringify(w)}`) }
  const sha = 'a'.repeat(40)
  const good = { repoName: 'field-tonight', toml: 'name = "field-tonight"\ncompatibility_date = "2026-11-27"\n[assets]\ndirectory = "./public"\n', gitignore: 'node_modules/\npublic/\n', indexBytes: 10, version: sha }
  eq('a good scaffold has no problems', problems(good), [])
  eq('worker name read', workerName('name = "x"\n'), 'x')
  eq('a nested name is not the worker name', workerName('[assets]\n  name = "x"\n'), null)
  eq('a wrong worker name is named', problems({ ...good, toml: good.toml.replace('field-tonight', 'other') }).length, 1)
  eq('a missing compatibility_date is named', problems({ ...good, toml: 'name = "field-tonight"\n[assets]\ndirectory = "./public"\n' }).length, 1)
  eq('a tracked public/ is named', problems({ ...good, gitignore: 'node_modules/\n' }).length, 1)
  eq('an empty index is named', problems({ ...good, indexBytes: 0 }).length, 1)
  eq('a non-SHA version is named', problems({ ...good, version: 'unknown' }).length, 1)
  eq('a commented-out ignore is not an ignore', ignoresPublic('# public/\n'), false)
  eq('commitSha reads GITHUB_SHA', commitSha({ GITHUB_SHA: sha }, () => { throw new Error('git must not be asked') }), sha)
  eq('commitSha falls back to git only when GITHUB_SHA is empty', commitSha({ GITHUB_SHA: '' }, () => sha + '\n'), sha)
  let threw = false; try { commitSha({}, () => 'not a sha') } catch { threw = true }
  eq('commitSha refuses what is not a SHA', threw, true)
  // Rule 90: a wrong expectation must be refused, or this self-test cannot fail.
  const n0 = bad.length; eq('MUST-FAIL', problems({ ...good, version: 'unknown' }).length, 0)
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(bad.join('\n')); process.exit(1) }
  console.log('check-scaffold self-test: ok (the deliberately wrong expectation was refused)')
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  if (process.argv.includes('--self-test')) selfTest()
  else {
    const read = p => existsSync(join(root, p)) ? readFileSync(join(root, p), 'utf8') : ''
    const index = join(root, 'site/index.html')
    const found = problems({ repoName: process.env.GITHUB_REPOSITORY ? process.env.GITHUB_REPOSITORY.split('/')[1] : basename(root),
      toml: read('wrangler.toml'), gitignore: read('.gitignore'), indexBytes: existsSync(index) ? statSync(index).size : 0, version: read('public/version.txt').trim() })
    console.log(`checked 6 properties of the scaffold: ${found.length === 0 ? 'none violated' : found.length + ' violated'}`)
    for (const p of found) console.log('  - ' + p)
    process.exit(found.length === 0 ? 0 : 1)
  }
}
