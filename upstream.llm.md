# Syncing this fork with upstream

Instructions for an LLM agent (or a person) bringing the DJGosnell fork of ACadSharp up to date
with DomCR. Fork-local: this file lives only on `dev` and is never part of an upstream pull
request.

The process is repeated until upstream has taken every change `dev` carries.

## Layout

| | ACadSharp |
|---|---|
| upstream | `DomCR/ACadSharp` |
| fork | `DJGosnell/ACadSharp` |
| `master` | identical to upstream `master`, fast-forward only |
| `dev` | linear stack of commits on top of `master` |

The remotes are `origin` = DJGosnell and `upstream` = DomCR. If `upstream` is missing, add it
(`git remote add upstream https://github.com/DomCR/ACadSharp.git`).

The submodule at `src/CSUtilities` is `DomCR/CSUtilities` at the commit upstream `master` pins.
`dev` changes neither `.gitmodules` nor the submodule pointer: `git diff master dev -- .gitmodules
src/CSUtilities` is empty. The fork carries no CSUtilities change (see *A CSUtilities change* for
the case where it has to again).

`dev` is always **rebased** onto upstream, never merged with it. `git log master..dev` is the
complete list of what the fork carries.

Commits whose subject starts with `[fork]` are fork-local (build glue, the warning list, this
file) and stay on `dev` permanently. Every other commit is a candidate for an upstream pull
request and should stay self-contained.

## Procedure

1. **Fetch.** `git fetch upstream --no-recurse-submodules` and `git fetch origin`.
2. **`master`.** `git checkout master`, `git merge --ff-only upstream/master`,
   `git submodule sync`, `git submodule update --init`. If the fast-forward is refused, `master`
   has commits upstream lacks: stop and report.
3. **`dev`.** `git checkout dev`, `git rebase master`. Resolve each stop as described under
   *Resolving a commit*. Afterwards `git diff master dev -- .gitmodules src/CSUtilities` must be
   empty.
4. **Verify.** `dotnet build src/ACadSharp.Tests/ACadSharp.Tests.csproj` then
   `dotnet test src/ACadSharp.Tests/ACadSharp.Tests.csproj --no-build`. Every test must pass,
   upstream's included. A failing upstream test that contradicts a `dev` commit is a
   *Decide* case below, not something to edit away.
5. **Supersession check** (see below) on the rebased stack.
6. **Publish** (see below).
7. **Update the sync log** at the end of this file, amending the `[fork]` commit that carries it.

## Resolving a commit

Upstream reformats files (file-scoped namespaces, one indent level less) and moves methods, so
many conflicts are textual only. For each stopped commit:

- Read the commit's own change, ignoring whitespace: `git show -w REBASE_HEAD -- <file>`.
- Take upstream's file (`git checkout --ours -- <file>` during a rebase; "ours" is the upstream
  side) and re-apply the commit's change onto it, at upstream's indentation and in upstream's
  current location. Do not resolve by taking the `dev` side of a hunk wholesale: that reverts
  upstream's edits inside it.
- Do not use `-Xignore-space-change` or similar merge options. They leave the added lines at the
  old indentation.
- A file upstream deleted (`DU`) stays deleted, unless the commit's change still has a home
  elsewhere.
- Tests in a carried commit follow upstream API changes (for example `PlotStyleMode` became an
  enum).
- Comments that refer to position ("below", "above") are corrected when upstream moved the code.

Then classify the commit:

| Situation | Action |
|---|---|
| Upstream does not address it | Carry it unchanged apart from the re-application. |
| Upstream fixes **part** of it | Take upstream's code for the overlap, keep only the remainder, and append a paragraph to the commit message: `Rebased onto DomCR/<repo> <id>: ...` naming the upstream commits and what is no longer carried. |
| Upstream fixes **all** of it | **Decide**: ask the user, per commit, whether its tests are kept as a pin on upstream's behaviour or dropped with it. Recommend one. Until answered, keep the tests so nothing is lost. |
| Upstream chose a **different behaviour** for the same case (an upstream test fails with the commit applied) | **Decide**: ask the user. The default recommendation is to accept upstream and drop the commit. Never delete or weaken an upstream test to keep a `dev` commit without that answer. |

Use the AskUserQuestion tool for *Decide* cases, one question per commit, with a recommended
option, after the rebase is complete and the test results are known. Collect them and ask once.

When a commit is dropped, search the rest of the stack for uses of what it introduced
(`git grep` for its types, members and test class names) and fix the dependent commit with a
fixup, including its message if the message describes the dropped behaviour.

History edits after the rebase are done non-interactively:
`git commit --fixup <id>` for content, an empty commit whose message is
`amend! <subject>` + blank line + the full new message for a reword, then
`GIT_SEQUENCE_EDITOR=true git rebase -i --autosquash master`. Commit messages are written to a
file and passed with `-F`.

## Supersession check

A commit that rebased without conflict can still be redundant. For every non-`[fork]` commit
that changes both `src/ACadSharp` and test files, on the finished `dev`:

1. `git diff <c>~1 <c> -- src/ACadSharp` to a patch file; `git apply -R` it.
2. Build. If the build fails, the commit is needed.
3. Run only the test classes the commit touches
   (`dotnet test --no-build --filter "FullyQualifiedName~.<Class>|..."`).
4. `git checkout -- src/ACadSharp`.

Tests failing without the change means the commit is needed. Tests passing without it means
upstream covers it (or the tests do not exercise it): inspect, then treat as "upstream fixes all
of it". Commits with no tests, or whose reverse patch does not apply, are checked by reading
upstream's current code at the lines they change.

## Publish

Only after the build and the full test run pass.

Pins are dated **branches**, so that every published `dev` state stays reachable after `dev` is
rewritten:

- `pins/dev-<YYYY-MM-DD>` on the new `dev` tip, at every sync.
- If the `dev` tip being replaced has no pin branch, also `pins/dev-<YYYY-MM-DD>-pre` on it.

Push the pin branches, `master` (fast-forward), then
`git push --force-with-lease=dev:<old tip> origin dev`.

Pin branches are never moved or deleted. `dev` is the only branch that is force-pushed, and
only with `--force-with-lease` against the tip that was fetched in step 1.

Pins up to `pins/dev-2026-12-15` set `.gitmodules` to `DJGosnell/CSUtilities` and resolve their
submodule commit from the pin branches of the same name there. Those branches stay.

## A CSUtilities change

Not in use. From 2026-10 to 2026-12-15 `dev` pinned a CSUtilities commit that only
`DJGosnell/CSUtilities` had; DomCR merged it (DomCR/CSUtilities #31, b2e9769) and upstream
ACadSharp 5d92e87f pins the merge.

If the fork needs a CSUtilities change upstream does not have yet:

1. In `DJGosnell/CSUtilities`, keep `master` identical to DomCR `master` and put the change on
   `dev`, rebased onto `master`. Run `dotnet test CSUtilities.Tests`. Open the pull request to
   DomCR from there.
2. In ACadSharp `dev`, add one `[fork] CSUtilities ...` commit that sets the `.gitmodules` URL to
   `https://github.com/DJGosnell/CSUtilities.git` and stages the submodule at that `dev` commit,
   naming its id in the message. Run `git submodule sync` after switching between `master` and
   `dev`.
3. At each sync, rebase CSUtilities `dev` before ACadSharp `dev`, restage the submodule in the
   `[fork]` commit, and publish CSUtilities first (pin branch of the same name, `master`, then
   `dev` with `--force-with-lease`) so the commit ACadSharp points at exists before anything
   refers to it.
4. When DomCR has merged the change and upstream ACadSharp pins a commit containing it, drop the
   `[fork] CSUtilities ...` commit and fast-forward `DJGosnell/CSUtilities` `master` and `dev`.

## Sync log

One entry per sync, newest first.

### 2026-12-18

- ACadSharp `master`: 5d92e87f to ba961f0b (v3.8.95): #1467 (XData layer names in DXF), #1460
  (DIMENSION horizontal direction in DXF), #1534 (`DwgReaderConfiguration.CreateDefaults`), #1511
  (SURFACE in DXF before AC1021). The submodule pointer is unchanged.
- Rebased `dev-12-18-2026`, which is `dev-12-16-2026` plus three commits (`Typed API for
  per-viewport layer overrides`, `New layouts get a paper viewport that shows the paper`,
  `Document the PSLTSCALE values of SpaceLineTypeScaling`). 27 commits before and after, no
  conflicts.
- Supersession check rerun: every commit it could test is still needed. `A POLYGON mesh written to
  DXF keeps its N count` and `A writer never records a color the swatch did not name` touch files
  upstream changed, at other lines.
- Result: 3468 passed, 0 failed, 3 skipped.
- Published by force-pushing `dev-12-18-2026` (old tip d3fee82d, pinned as
  `pins/dev-2026-12-18-pre`), at the user's direction. `dev` was left at 2ad16353.

### 2026-12-16

- ACadSharp `master`: 8389f74c to 5d92e87f, one commit, which moves `src/CSUtilities` to
  DomCR/CSUtilities b2e9769 (merge of #31, `StreamIO reads exactly`; same tree as 3c27c683).
- CSUtilities: the fork carries nothing. `DJGosnell/CSUtilities` `master` and `dev` fast-forwarded
  to b2e9769.
- ACadSharp stack: 24 commits before and after, no conflicts. `[fork] CSUtilities from DJGosnell
  dev; silence third-party warnings` became `[fork] Silence third-party warnings`; its
  `.gitmodules` and submodule pointer changes are dropped. The tree differs from 2ad16353 only in
  `.gitmodules`, the submodule pointer and this file, so the supersession check was not rerun.
- Result: 3417 passed, 0 failed, 3 skipped.
- Published as the branch `dev-12-16-2026`, at the user's direction. `dev` was left at 2ad16353
  and no `pins/dev-2026-12-16` was made.

### 2026-12-15

- ACadSharp `master`: f486af8b (v3.8.41) to 8389f74c (v3.8.91). CSUtilities `master`: 07a173b3 to
  319efd22.
- CSUtilities `dev`: one commit, `StreamIO reads exactly`. Its copy-constructor change was
  dropped (upstream 2b277f8 copies with `Stream.CopyTo`); the `ReadExactly` stand-in and the
  exact reads in `ReadBytes`/`ReadBytesAsync` are still carried.
- ACadSharp `dev`: 25 commits before, 24 after including this file.
  - Dropped, reader change and tests: `A pre-R13 dimension's subtype is read from the type bits
    of its flag word` (upstream 0d49c778, #1331).
  - Dropped, different upstream behaviour: `An angular dimension with no computable measurement
    is not writable as DWG` (upstream d0b32401 returns 0.0 and writes the dimension;
    `WriteDwgZeroLengthVectorTest` asserts it).
  - Reduced to the remainder: the R2000+ DWG header flags commit (CELWEIGHT, LWDISPLAY and
    PSTYLEMODE reads are upstream's), `Read streams exactly` (handle read), `Resolve members
    that hide an inherited one` (`SvgDocumentBuilder` deleted upstream), `A pre-R13 source
    writes a DWG that reads back` (no longer subtracts unmeasurable dimensions).
- Result: 3417 passed, 0 failed, 3 skipped.
- Pins: `pins/dev-2026-12-15-pre` (ACadSharp 504b810a, CSUtilities bc644487) and
  `pins/dev-2026-12-15`.
