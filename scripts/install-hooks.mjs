// `npm ci` runs this (package.json "prepare"): point git at .githooks so the pre-commit check is in the path. Outside a git checkout (a tarball) it says so and does nothing.
import { execSync } from 'node:child_process'
import { existsSync } from 'node:fs'
if (!existsSync('.git')) { console.log('install-hooks: not a git checkout, nothing to install'); process.exit(0) }
execSync('git config core.hooksPath .githooks', { stdio: 'inherit' })
console.log('install-hooks: core.hooksPath = .githooks')
