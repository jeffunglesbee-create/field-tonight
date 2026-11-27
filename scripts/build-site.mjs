// Assembles public/ (gitignored build output) from site/, and stamps the commit it was built from.
//
// public/version.txt holds the full commit SHA. The deploy workflow compares it with the live site's copy to know
// whether the site is already on a commit, and the post-deploy step asserts the live copy equals the commit it just
// published: a 200 alone is not proof (an assets Worker with an empty directory also answers 200).
//
// The SHA is GITHUB_SHA in Actions and `git rev-parse HEAD` locally. If neither answers, the build FAILS: a stamp of
// "unknown" would make every later comparison quietly meaningless.
import { cpSync, mkdirSync, rmSync, writeFileSync } from 'node:fs'
import { execFileSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'
import { dirname, join } from 'node:path'

const root = join(dirname(fileURLToPath(import.meta.url)), '..')

export const commitSha = (env = process.env, run = args => execFileSync('git', args, { cwd: root, encoding: 'utf8' })) => {
  const fromEnv = (env.GITHUB_SHA ?? '').trim()
  const sha = fromEnv !== '' ? fromEnv : run(['rev-parse', 'HEAD']).trim()
  if (!/^[0-9a-f]{40}$/.test(sha)) throw new Error(`the commit SHA is not 40 hex characters: ${JSON.stringify(sha)}`)
  return sha
}

if (process.argv[1] === fileURLToPath(import.meta.url)) {
  const out = join(root, 'public')
  rmSync(out, { recursive: true, force: true })
  mkdirSync(out, { recursive: true })
  cpSync(join(root, 'site'), out, { recursive: true })
  writeFileSync(join(out, 'version.txt'), commitSha() + '\n')
  console.log(`build-site: public/ assembled from site/, version ${commitSha().slice(0, 8)}`)
}
