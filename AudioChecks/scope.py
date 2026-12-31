"""Fail closed on any unrelated change. Run from repository root after git fetch origin."""
import os
import stat
import subprocess
import sys
from pathlib import Path

BASE = "1019855e4dcb28d12a34e6fb6df653165c28b7b0"
TARGET = "origin/integration/0.4.1"
BRANCH = "feat/genesis-audio"
ROOTS = (b"Assets/Audio/", b"Assets/View/Audio/", b"AudioChecks/", b"Docs/Audio/")
METAS = (b"Assets/Audio.meta", b"Assets/View/Audio.meta")


def git(*args):
    return subprocess.check_output(["git", *args])


def require(ok, message):
    if not ok:
        raise SystemExit("REFUSED: " + str(message))


def path(name):
    require(name.startswith(ROOTS) or name in METAS, name)
    require(b"\\" not in name and not set(name.split(b"/")) & {b"", b".", b".."}, name)
    p = Path(os.fsdecode(name))
    for component in (p, *p.parents):
        require(not component.is_symlink(), name)
    if p.exists():
        require(stat.S_ISREG(p.lstat().st_mode), name)
    return name


def diff(*spec):
    # With rename detection disabled the old path always appears as a separate deletion.
    raw = iter(git("diff", "--no-ext-diff", "--no-renames", "--raw", "-z",
                   "--ignore-submodules=none", *spec).split(b"\0"))
    for entry in raw:
        if not entry:
            continue
        old, new, _, _, change = entry[1:].split()
        name = path(next(raw))
        require(old in (b"000000", b"100644", b"100755") and
                new in (b"000000", b"100644", b"100755") and change in (b"A", b"D", b"M"), name)
        yield name


def main():
    require(git("branch", "--show-current").strip().decode() == BRANCH, BRANCH)
    require(git("remote", "get-url", "origin").strip() ==
            b"https://github.com/Dizzelimon/PROJECT-GENESIS.git", "unexpected origin")
    require(git("merge-base", BASE, "HEAD").strip().decode() == BASE, "base is not an ancestor")
    status = git("status", "--short", "--untracked-files=all", "--no-renames", "-z",
                 "--ignore-submodules=none").split(b"\0")
    names = {path(s[3:]) for s in status if s}
    for ref in (BASE, TARGET):
        common = git("merge-base", ref, "HEAD").decode().strip()
        for spec in ((ref+"...HEAD",), ("--cached", common), (common,)):
            names.update(diff(*spec))
        if ref == TARGET:
            for root in ROOTS + METAS:
                require(not git("diff", "--name-only", "-z", common, TARGET, "--", os.fsdecode(root)),
                        "upstream touched audio area, inspect before publication")
    for spec in [(), ("--cached",)]:
        names.update(diff(*spec))
    for commit in git("rev-list", BASE+"..HEAD").split():
        sha = commit.decode()
        names.update(diff(sha+"^", sha))
    for entry in git("ls-files", "-s", "-z").split(b"\0"):
        if not entry:
            continue
        info, name = entry.split(b"\t", 1)
        if name in names:
            require(info.split()[0] in (b"100644", b"100755"), name)
    if "--publish" in sys.argv:
        require(not any(status), "commit or resolve outstanding files")
    print("PASS scope", len(names), "paths", git("rev-parse", TARGET).decode().strip())


if __name__ == "__main__":
    main()
