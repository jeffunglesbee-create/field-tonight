# The self-test of scripts/tonight-archive-brief-probe.mjs, broken on purpose: each mutant below changes one rule of the probe's verdict logic in a copy, and the
# copy's --self-test must then go red. A mutant whose anchor does not occur exactly once, or that changes nothing, stops the run (exit 2): NOT CAUGHT with no
# mutation applied would be worse than no test. Run from the repository root: python3 outbox/tonight-archive-brief-probe-self-test-mutants-2026-12-31.py
import subprocess, sys, pathlib, tempfile
root = pathlib.Path(__file__).resolve().parent.parent
src = (root / 'scripts' / 'tonight-archive-brief-probe.mjs').read_text(encoding='utf-8')
work = pathlib.Path(tempfile.mkdtemp(prefix='brief-probe-mutants-'))
muts = [
 ('judge ignores a cut quote', "  if (quoteState(o.pageClauses) === 'cut') return 'FAIL'\n", "  if (false) return 'FAIL'\n"),
 ('judge ignores drawn-versus-served', "  if (!o.blockPresent || !same(o.pageClauses, o.servedClauses)) return 'FAIL'\n", "  if (!o.blockPresent) return 'FAIL'\n"),
 ('judge ignores how many times the page asked', "  if (o.askedJournalism !== 1 || o.status !== 200) return 'FAIL'\n", "  if (o.status !== 200) return 'FAIL'\n"),
 ('judge ignores the layout', "  if (!o.layout || !o.layout.blockInsideScreen || !o.layout.clausesInsideBlock || !o.layout.firstClauseTappable) return 'FAIL'\n", "  if (!o.layout) return 'FAIL'\n"),
 ('judge ignores the receipt', "  if (!o.receiptOpensOnTap || !o.receiptInsideScreen) return 'FAIL'\n", ""),
 ('judge ignores page errors', "  if (o.pageErrors.length > 0) return 'FAIL'\n", ""),
 ('a lettered name counts as a cut', "export const endsAtLoneCapital = (q) => AN_INITIAL.test(q) && !A_LETTERED_NAME.test(q)", "export const endsAtLoneCapital = (q) => AN_INITIAL.test(q)"),
 ('nothing counts as a cut', "export const endsAtLoneCapital = (q) => AN_INITIAL.test(q) && !A_LETTERED_NAME.test(q)", "export const endsAtLoneCapital = (q) => false"),
 ('same order is not required', "const same = (a, b) => a.length === b.length && a.every((x, i) => x === b[i])", "const same = (a, b) => a.length === b.length && a.every((x) => b.includes(x))"),
 ('an unread page counts as read', "  if (!o.loaded || o.status === null) return 'NOT-READ'\n", "  if (o.status === null) return 'NOT-READ'\n"),
 ('NOT-READ hides nothing but passes', "  if (each.includes('NOT-READ')) return 'NOT-READ'\n", ""),
 ('no game named passes', "  if (observations.length === 0) return 'NOT-READ'\n", ""),
 ('a break counts as caught when not applied', "  const caught = applied && o.verdict === 'FAIL' && o.why.includes(BREAK_REASON[kind])", "  const caught = o.verdict === 'FAIL' && o.why.includes(BREAK_REASON[kind])"),
 ('a break counts as caught for any reason', "  const caught = applied && o.verdict === 'FAIL' && o.why.includes(BREAK_REASON[kind])", "  const caught = applied && o.verdict === 'FAIL'"),
 ('a break reason drifts from the reading wording', "  twice: 'the page asked for the brief 2 times',", "  twice: 'the page asked for the brief twice',"),
 ('a break kind has no self-test case', "  throw: '1 page error(s)',\n}", "  throw: '1 page error(s)',\n  other: 'something else',\n}"),
 ('a bad game string is accepted', "    if (!event) throw new Error(`a game id ends with _e<ESPN event id>, got \"${id}\"`)\n", ""),
 ('an unknown screen size is accepted', "  for (const n of names) if (!Object.hasOwn(VIEWS, n)) throw new Error(", "  for (const n of names) if (false) throw new Error("),
]
caught = 0
for name, old, new in muts:
    n = src.count(old)
    if n != 1:
        print(f'ANCHOR NOT UNIQUE ({n}): {name}'); sys.exit(2)
    mutated = src.replace(old, new)
    if mutated == src:
        print(f'NOT APPLIED: {name}'); sys.exit(2)
    (work / 'mutant.mjs').write_text(mutated, encoding='utf-8')
    r = subprocess.run(['node', str(work / 'mutant.mjs'), '--self-test'], capture_output=True, text=True, timeout=60)
    ok = r.returncode != 0
    caught += ok
    last = (r.stdout.strip().splitlines() or r.stderr.strip().splitlines() or [''])[0][:150]
    print(f"{'CAUGHT    ' if ok else 'NOT CAUGHT'} {name}: {last}")
(work / 'mutant.mjs').unlink(); work.rmdir()
print(f'{caught} of {len(muts)} mutants caught (each anchor unique and applied)')
sys.exit(0 if caught == len(muts) else 1)
