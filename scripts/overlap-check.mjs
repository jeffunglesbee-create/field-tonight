#!/usr/bin/env node
// Does this tree change a file that ANOTHER session has changed on origin/main since the two last shared a commit? (a gate row, owner 2026-12-10: "yes", to the offer to name such files)
//
// WHY. Every session pushes straight to main (no PR, by standing order), so two sessions can edit the same file with neither knowing. Measured 2026-12-08..10: two sessions made the same
// `boro ()` fix in `src/Suite.fs` independently (one of them found it "carried unannounced" by the other's commit), and a session's note described the mutation record as red a day after
// another session's commit had made it green. git already refuses a push that is behind, so what this adds is the EARLY signal: before the gate's minutes are spent and before a commit.
//
// WHAT IT COMPARES. `git fetch` first (a failed fetch is a FAIL, not a skip: a stale origin/main would let any overlap through). Then, with BASE the last commit this tree shares with
// origin/main:
//   upstream = the files that differ between BASE and origin/main                       (what everyone else changed)
//   mine     = the files that differ between BASE and this working tree                 (committed ahead, staged and unstaged) plus untracked files that are not ignored
//   overlap  = upstream AND mine                                                        (FAIL when it is not empty)
// A file both sides changed is named with the upstream commits that touched it and the Claude-Session trailer on each (sessions are told apart by that trailer, not by author name:
// one session committed under two author names). A commit with no trailer is shown as "(no trailer)": the workflows' record commits have none.
//
// WHAT IT DOES NOT SAY. File level, not line level: two sessions editing different functions of one file are still named, because a merge that is clean is not yet a change that is right
// (the `boro ()` fix merged with a conflict on two parenthesisations only). It does not look at origin's other branches. Coverage is printed with the result (Rule 91).
//
// Usage: node scripts/overlap-check.mjs | --self-test
import { spawnSync } from 'node:child_process'
import { mkdtempSync, rmSync, writeFileSync, mkdirSync, unlinkSync } from 'node:fs'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { fileURLToPath } from 'node:url'

const NUL = '\0'
const REC = '\x1e'
const FIELD = '\x1f'

/** Pure. `git ... -z` output to a list of paths. */
export const splitNul = text => String(text ?? '').split(NUL).filter(p => p !== '')

/** Pure. The session id in a `Claude-Session` trailer value ("https://claude.ai/code/session_01XDam..."), or null. */
export const sessionOf = trailer => {
  const m = /session_([A-Za-z0-9]+)/.exec(String(trailer ?? ''))
  return m ? m[1] : null
}

/** Pure. The output of `git log --format=%x1e%H%x1f%an%x1f%s%x1f%(trailers:key=Claude-Session,valueonly,separator=%x2C)` as commits. Only a record's FIRST line is read (the trailer adds blank lines). */
export const parseCommits = text =>
  String(text ?? '').split(REC).filter(r => r.trim() !== '').map(rec => {
    const [hash, author, subject, trailer] = rec.split('\n')[0].split(FIELD)
    return { hash, author, subject, session: sessionOf(trailer) }
  })

/** Pure. Files in both lists, in the order of `a`. */
export const intersect = (a, b) => { const inB = new Set(b); return [...new Set(a)].filter(p => inB.has(p)) }

/** Pure. "01XDamZhBs x3 (Claude); (no trailer) x2 (FIELD CI)": who the upstream commits are by, sessions told apart by trailer. */
export const bySession = commits => {
  const groups = new Map()
  for (const c of commits) {
    const key = c.session ?? '(no trailer)'
    const g = groups.get(key) ?? { n: 0, authors: new Set() }
    g.n += 1; g.authors.add(c.author); groups.set(key, g)
  }
  return [...groups].map(([k, g]) => `${k === '(no trailer)' ? k : k.slice(0, 10)} x${g.n} (${[...g.authors].join(', ')})`).join('; ')
}

const short = s => String(s ?? '').slice(0, 7)
const git = (cwd, args) => spawnSync('git', ['--literal-pathspecs', ...args], { cwd, encoding: 'utf8', maxBuffer: 256 * 1024 * 1024 })
const firstLine = s => String(s ?? '').trim().split('\n')[0]
const FORMAT = `--format=${REC}%H${FIELD}%an${FIELD}%s${FIELD}%(trailers:key=Claude-Session,valueonly,separator=%x2C)`

/**
 * Impure: runs git in `cwd`. Returns { ok, overlap: [{ file, by: [commit] }], upstream: [commit], lines }.
 * `ok` is false on an overlap AND on anything it could not determine (no fetch, no common commit): an unanswered question is not a pass.
 */
export const check = cwd => {
  const fail = why => ({ ok: false, overlap: [], upstream: [], lines: [`overlap-check: FAIL: ${why}`] })
  // From the work tree's top: `git diff --name-only` names paths from the top, `ls-files --others` from where it is run, and the two must be spelt alike to be compared.
  const topOut = git(cwd, ['rev-parse', '--show-toplevel'])
  if (topOut.status !== 0) return fail(`${cwd} is not inside a git work tree (${firstLine(topOut.stderr) || 'no message'})`)
  cwd = topOut.stdout.trim()
  const fetched = git(cwd, ['fetch', '--quiet', 'origin', '+refs/heads/main:refs/remotes/origin/main'])
  if (fetched.status !== 0) return fail(`git fetch origin main failed (${firstLine(fetched.stderr) || 'no message'}); a stale origin/main would let any overlap through`)
  const tip = git(cwd, ['rev-parse', 'origin/main'])
  const baseOut = git(cwd, ['merge-base', 'HEAD', 'origin/main'])
  if (baseOut.status !== 0) {
    const shallow = git(cwd, ['rev-parse', '--is-shallow-repository']).stdout.trim() === 'true'
    return fail(`this tree and origin/main share no commit${shallow ? ' this clone can see (it is shallow: fetch more history)' : ''}, so what changed upstream cannot be told`)
  }
  const base = baseOut.stdout.trim()
  const theirs = splitNul(git(cwd, ['diff', '--name-only', '-z', '--no-renames', base, 'origin/main']).stdout)
  const tracked = splitNul(git(cwd, ['diff', '--name-only', '-z', '--no-renames', base]).stdout)
  const untracked = splitNul(git(cwd, ['ls-files', '--others', '--exclude-standard', '-z']).stdout)
  const mine = [...new Set([...tracked, ...untracked])]
  const upstream = parseCommits(git(cwd, ['log', FORMAT, `${base}..origin/main`]).stdout)
  const both = intersect(theirs, mine)
  const overlap = both.map(file => ({ file, by: parseCommits(git(cwd, ['log', FORMAT, `${base}..origin/main`, '--', file]).stdout) }))
  const lines = []
  lines.push(upstream.length === 0
    ? `overlap-check: origin/main (${short(tip.stdout.trim())}) has nothing this tree lacks.`
    : `overlap-check: origin/main (${short(tip.stdout.trim())}) is ${upstream.length} commit(s) past the last commit this tree shares with it (${short(base)}), by ${bySession(upstream)}.`)
  lines.push(`  compared ${theirs.length} file(s) changed upstream against ${mine.length} file(s) this tree changes (committed ahead, staged, unstaged and untracked)`)
  for (const o of overlap) for (const c of o.by) lines.push(`  OVERLAP ${o.file}  <- ${short(c.hash)} [${c.session ? c.session.slice(0, 10) : 'no trailer'}] ${c.author}: ${c.subject}`)
  lines.push(overlap.length === 0
    ? 'overlap-check: PASS: nothing this tree changes was changed upstream.'
    : `overlap-check: FAIL: ${overlap.length} file(s) changed both here and on origin/main. Merge origin/main (git pull --rebase, or --ff-only when the tree is clean), read the other change, then run the gate again.`)
  return { ok: overlap.length === 0, overlap, upstream, lines }
}

// ---------------------------------------------------------------------------------------------------------------------------------------------------
// The self-test. The pure parts are checked on strings; `check` is checked against REAL git, in throwaway repositories (a bare origin and clones of it),
// because what it relies on is git's behaviour (what `diff <base>` includes, what a shallow clone can merge-base) and reading that is not running it.
// ---------------------------------------------------------------------------------------------------------------------------------------------------
const selfTest = () => {
  const bad = []
  const eq = (name, got, want) => { if (JSON.stringify(got) !== JSON.stringify(want)) bad.push(`${name}\n    got  ${JSON.stringify(got)}\n    want ${JSON.stringify(want)}`) }
  const root = mkdtempSync(join(tmpdir(), 'overlap-check-'))
  const ID = ['-c', 'user.name=t', '-c', 'user.email=t@example.invalid', '-c', 'commit.gpgsign=false']
  const run = (cwd, ...args) => {
    const r = spawnSync('git', [...ID, ...args], { cwd, encoding: 'utf8' })
    if (r.status !== 0) throw new Error(`git ${args.join(' ')} failed in ${cwd}: ${r.stderr}`)
    return r.stdout
  }
  const put = (dir, file, text) => { const p = join(dir, file); mkdirSync(join(p, '..'), { recursive: true }); writeFileSync(p, text) }
  const trailer = id => `\n\nClaude-Session: https://claude.ai/code/session_${id}\n`
  let n = 0
  // A fresh world: a bare origin with one commit, `me` (the tree under test) and `other` (another session), both clones of it.
  const world = () => {
    n += 1
    const w = join(root, `w${n}`); mkdirSync(w)
    const origin = join(w, 'origin.git'), seed = join(w, 'seed'), me = join(w, 'me'), other = join(w, 'other')
    run(w, 'init', '--bare', '-q', '-b', 'main', origin)
    run(w, 'clone', '-q', origin, seed)
    run(seed, 'checkout', '-q', '-b', 'main')
    put(seed, 'a.txt', 'a\n'); put(seed, 'b.txt', 'b\n'); put(seed, '.gitignore', 'ignored.log\n'); put(seed, 'dir/with space/café.txt', 'c\n')
    run(seed, 'add', '-A'); run(seed, 'commit', '-q', '-m', 'base'); run(seed, 'push', '-q', 'origin', 'main')
    run(w, 'clone', '-q', origin, me); run(w, 'clone', '-q', origin, other)
    return { w, origin, me, other }
  }
  // Another session lands a commit on origin/main.
  const upstream = (x, files, session, subject = 'upstream change') => {
    for (const [f, t] of Object.entries(files)) { if (t === null) { run(x.other, 'rm', '-q', f) } else { put(x.other, f, t); run(x.other, 'add', '-f', f) } }
    run(x.other, 'commit', '-q', '-m', subject + (session ? trailer(session) : '')); run(x.other, 'push', '-q', 'origin', 'main')
  }
  const names = r => r.overlap.map(o => o.file)
  const said = (r, s) => r.lines.join('\n').includes(s)

  // --- the pure parts
  eq('splitNul: NUL-separated, empties dropped', splitNul('a b\0café.txt\0\0'), ['a b', 'café.txt'])
  eq('splitNul: nothing is an empty list', [splitNul(''), splitNul(undefined)], [[], []])
  eq('sessionOf: reads the id out of the trailer URL', sessionOf('https://claude.ai/code/session_01XDamZhBsymwPyQJ5FBdTWt'), '01XDamZhBsymwPyQJ5FBdTWt')
  eq('sessionOf: no trailer and junk are null', [sessionOf(''), sessionOf(undefined), sessionOf('no id here')], [null, null, null])
  eq('intersect: the files in both, in the first list\'s order, once each', intersect(['b', 'a', 'a', 'c'], ['a', 'b', 'z']), ['b', 'a'])
  eq('intersect: disjoint lists share nothing', intersect(['a'], ['b']), [])
  const rec = (h, a, s, t) => `${REC}${h}${FIELD}${a}${FIELD}${s}${FIELD}${t}\n\n`
  const log = rec('h1', 'Claude', 'one', 'https://claude.ai/code/session_AAAAAAAAAAAA') + rec('h2', 'FIELD CI', 'two', '') + rec('h3', 'Claude', 'three', 'https://claude.ai/code/session_AAAAAAAAAAAA')
  eq('parseCommits: hash, author, subject and session of each record', parseCommits(log).map(c => [c.hash, c.author, c.subject, c.session]), [['h1', 'Claude', 'one', 'AAAAAAAAAAAA'], ['h2', 'FIELD CI', 'two', null], ['h3', 'Claude', 'three', 'AAAAAAAAAAAA']])
  eq('parseCommits: nothing is no commits', parseCommits(''), [])
  eq('bySession: grouped by trailer, a commit with none is named as such', bySession(parseCommits(log)), 'AAAAAAAAAA x2 (Claude); (no trailer) x1 (FIELD CI)')

  try {
    // --- real git
    let x = world()
    let r = check(x.me)
    eq('nothing upstream, clean tree: PASS and says there is nothing to lack', [r.ok, r.upstream.length, said(r, 'has nothing this tree lacks')], [true, 0, true])
    put(x.me, 'a.txt', 'changed\n')
    r = check(x.me)
    eq('nothing upstream, a modified file: PASS', [r.ok, names(r)], [true, []])

    x = world(); upstream(x, { 'c.txt': 'new\n' }, 'AAAAAAAAAAAA'); put(x.me, 'a.txt', 'changed\n')
    r = check(x.me)
    eq('upstream changed a DIFFERENT file: PASS, and the report still names the commit and its session', [r.ok, r.upstream.length, said(r, 'AAAAAAAAAA x1'), names(r)], [true, 1, true, []])
    eq('...and prints its coverage (1 upstream file against 1 of mine)', said(r, 'compared 1 file(s) changed upstream against 1 file(s) this tree changes'), true)

    x = world(); upstream(x, { 'a.txt': 'theirs\n' }, 'AAAAAAAAAAAA', 'their edit of a'); put(x.me, 'a.txt', 'mine\n')
    r = check(x.me)
    eq('the SAME file edited on both sides (unstaged): FAIL, naming the file, the commit and the session', [r.ok, names(r), said(r, 'OVERLAP a.txt'), said(r, '[AAAAAAAAAA]'), said(r, 'their edit of a')], [false, ['a.txt'], true, true, true])

    x = world(); upstream(x, { 'a.txt': 'theirs\n' }, 'AAAAAAAAAAAA'); put(x.me, 'a.txt', 'mine\n'); run(x.me, 'add', 'a.txt')
    eq('the same file, my change STAGED: FAIL', names(check(x.me)), ['a.txt'])

    x = world(); upstream(x, { 'a.txt': 'theirs\n' }, 'AAAAAAAAAAAA'); put(x.me, 'a.txt', 'mine\n'); run(x.me, 'add', 'a.txt'); run(x.me, 'commit', '-q', '-m', 'mine, committed and not pushed')
    eq('the same file, my change COMMITTED AHEAD and not pushed: FAIL', names(check(x.me)), ['a.txt'])

    x = world(); upstream(x, { 'new.txt': 'theirs\n' }, 'AAAAAAAAAAAA'); put(x.me, 'new.txt', 'mine\n')
    eq('upstream ADDED a path that this tree has UNTRACKED: FAIL', names(check(x.me)), ['new.txt'])

    x = world(); upstream(x, { 'a.txt': 'theirs\n' }, 'AAAAAAAAAAAA'); unlinkSync(join(x.me, 'a.txt'))
    eq('upstream changed a file this tree DELETED: FAIL', names(check(x.me)), ['a.txt'])

    x = world(); upstream(x, { 'b.txt': null }, 'AAAAAAAAAAAA'); put(x.me, 'a.txt', 'mine\n')
    eq('upstream DELETED a file this tree does not touch: PASS', check(x.me).ok, true)

    x = world(); upstream(x, { 'a.txt': 'theirs\n' }, 'AAAAAAAAAAAA'); put(x.me, 'a.txt', 'theirs\n')
    eq('an IDENTICAL edit on both sides is still named (file level; the merge being clean is not the change being right)', names(check(x.me)), ['a.txt'])

    x = world(); upstream(x, { 'a.txt': 'one\n' }, 'AAAAAAAAAAAA', 'first'); upstream(x, { 'a.txt': 'two\n' }, 'BBBBBBBBBBBB', 'second'); put(x.me, 'a.txt', 'mine\n')
    r = check(x.me)
    eq('two sessions changed the file: both are named', [r.ok, said(r, '[AAAAAAAAAA]'), said(r, '[BBBBBBBBBB]'), r.overlap[0].by.length], [false, true, true, 2])

    x = world(); upstream(x, { 'a.txt': 'theirs\n' }, null, 'no trailer here'); put(x.me, 'a.txt', 'mine\n')
    eq('a commit with no trailer is named "no trailer"', said(check(x.me), '[no trailer]'), true)

    x = world(); upstream(x, { 'dir/with space/café.txt': 'theirs\n' }, 'AAAAAAAAAAAA'); put(x.me, 'dir/with space/café.txt', 'mine\n')
    eq('a path with a space and a non-ASCII letter is matched, not quoted away', names(check(x.me)), ['dir/with space/café.txt'])

    x = world(); upstream(x, { 'ignored.log': 'theirs\n' }, 'AAAAAAAAAAAA'); put(x.me, 'ignored.log', 'mine\n')
    eq('an ignored untracked file is not mine (upstream forced it in: PASS)', check(x.me).ok, true)

    x = world(); upstream(x, { 'c.txt': 'theirs\n' }, 'AAAAAAAAAAAA'); put(x.me, 'a.txt', 'mine\n'); run(x.me, 'add', 'a.txt'); run(x.me, 'commit', '-q', '-m', 'mine, committed and not pushed')
    r = check(x.me)
    eq('my COMMITTED-AHEAD change to a different file than upstream\'s: PASS (my own commit is not "theirs")', [r.ok, names(r), said(r, 'compared 1 file(s) changed upstream against 1 file(s)')], [true, [], true])

    x = world(); upstream(x, { 'c.txt': 'c\n' }, 'BBBBBBBBBBBB', 'unrelated commit'); upstream(x, { 'a.txt': 'theirs\n' }, 'AAAAAAAAAAAA', 'edit of a'); put(x.me, 'a.txt', 'mine\n')
    r = check(x.me)
    eq('the report names only the commits that touched the overlapping file (not the other session\'s unrelated commit)', [r.ok, r.overlap[0].by.length, said(r, '[BBBBBBBBBB]'), said(r, 'unrelated commit')], [false, 1, false, false])

    x = world(); upstream(x, { 'x.txt': 'one\n' }, 'AAAAAAAAAAAA', 'edit of x'); upstream(x, { '[x].txt': 'two\n' }, 'BBBBBBBBBBBB', 'edit of bracket x'); put(x.me, '[x].txt', 'mine\n')
    r = check(x.me)
    eq('a path with glob characters is a literal path (`[x].txt` is not also `x.txt`)', [names(r), r.overlap[0].by.map(c => c.subject)], [['[x].txt'], ['edit of bracket x']])

    x = world(); run(x.other, 'mv', 'a.txt', 'renamed.txt'); run(x.other, 'commit', '-q', '-m', 'upstream renamed a' + trailer('AAAAAAAAAAAA')); run(x.other, 'push', '-q', 'origin', 'main'); put(x.me, 'a.txt', 'mine\n')
    eq('upstream RENAMED a file that this tree edits: FAIL (the old name counts as changed)', names(check(x.me)), ['a.txt'])

    x = world(); upstream(x, { 'a.txt': 'theirs\n' }, 'AAAAAAAAAAAA'); run(x.me, 'mv', 'a.txt', 'moved.txt')
    eq('this tree RENAMED a file that upstream edits: FAIL (the old name counts as changed)', names(check(x.me)), ['a.txt'])

    x = world(); upstream(x, { 'new.txt': 'theirs\n' }, 'AAAAAAAAAAAA'); put(x.me, 'new.txt', 'mine\n')
    r = check(join(x.me, 'dir'))
    eq('run from a SUBDIRECTORY it still compares from the work tree\'s top', names(r), ['new.txt'])

    const plain = join(root, 'not-a-repo'); mkdirSync(plain)
    r = check(plain)
    eq('a directory that is not a git work tree: FAIL, named', [r.ok, said(r, 'not inside a git work tree')], [false, true])

    // The command line itself (exit code and what it prints), not only `check`.
    const cli = cwd => spawnSync(process.execPath, [fileURLToPath(import.meta.url)], { cwd, encoding: 'utf8' })
    x = world(); upstream(x, { 'a.txt': 'theirs\n' }, 'AAAAAAAAAAAA'); put(x.me, 'a.txt', 'mine\n')
    let c = cli(x.me)
    eq('the command line exits 1 and prints the overlap', [c.status, c.stdout.includes('OVERLAP a.txt'), c.stdout.includes('overlap-check: FAIL')], [1, true, true])
    x = world(); put(x.me, 'a.txt', 'mine\n')
    c = cli(x.me)
    eq('the command line exits 0 and prints PASS when there is no overlap', [c.status, c.stdout.includes('overlap-check: PASS')], [0, true])

    x = world(); run(x.me, 'remote', 'set-url', 'origin', join(x.w, 'does-not-exist.git'))
    r = check(x.me)
    eq('a fetch that fails is a FAIL, not a skip', [r.ok, said(r, 'git fetch origin main failed')], [false, true])

    x = world(); const shallow = join(x.w, 'shallow'); run(x.w, 'clone', '-q', '--depth', '1', `file://${x.origin}`, shallow)
    upstream(x, { 'a.txt': 'theirs\n' }, 'AAAAAAAAAAAA'); put(shallow, 'a.txt', 'mine\n')
    r = check(shallow)
    eq('a SHALLOW clone (depth 1, as a runner checks out) behind origin still finds the overlap', [r.ok, names(r)], [false, ['a.txt']])

    x = world(); const sh2 = join(x.w, 'shallow2'); run(x.w, 'clone', '-q', '--depth', '1', `file://${x.origin}`, sh2)
    run(x.other, 'checkout', '-q', '--orphan', 'fresh'); run(x.other, 'commit', '-q', '-m', 'history rewritten'); run(x.other, 'push', '-q', '-f', 'origin', 'fresh:main')
    r = check(sh2)
    eq('a shallow clone whose origin/main shares no commit with it says it is shallow', [r.ok, said(r, 'share no commit'), said(r, 'it is shallow')], [false, true, true])

    x = world(); const lone = join(x.w, 'lone'); run(x.w, 'init', '-q', '-b', 'main', lone); put(lone, 'z.txt', 'z\n'); run(lone, 'add', '-A'); run(lone, 'commit', '-q', '-m', 'unrelated history')
    run(lone, 'remote', 'add', 'origin', x.origin)
    r = check(lone)
    eq('no commit in common with origin/main: FAIL, not a pass, and a full clone is not called shallow', [r.ok, said(r, 'share no commit'), said(r, 'it is shallow')], [false, true, false])
  } finally { rmSync(root, { recursive: true, force: true }) }

  const n0 = bad.length; eq('MUST-FAIL', intersect(['a'], ['a']), [])
  if (bad.length === n0 + 1) bad.pop(); else bad.push('the deliberately wrong expectation was accepted')
  if (bad.length) { console.error(`overlap-check self-test: ${bad.length} failure(s)\n${bad.join('\n')}`); process.exit(1) }
  console.log('overlap-check self-test: ok (the deliberately wrong expectation was refused)')
}

const main = () => {
  const r = check(process.cwd())
  for (const l of r.lines) console.log(l)
  process.exit(r.ok ? 0 : 1)
}

if (process.argv.includes('--self-test')) selfTest()
else main()
