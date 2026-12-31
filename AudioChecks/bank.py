"""Validate only the packaged bank, no imports, writes, network or audio device."""
import array
import csv
import hashlib
import json
import math
import re
import subprocess
import sys
from pathlib import Path


def check(ok, *args):
    if not ok:
        raise SystemExit("FAIL " + str(args))


folder = Path("Assets/Audio/Resources/GenesisAudio")
manifest = list(csv.DictReader(Path("Docs/Audio/Clips.csv").open(encoding="utf-8")))
sources = json.loads(Path("Docs/Audio/Sources.json").read_text(encoding="utf-8"))
catalog = Path("Assets/View/Audio/Catalog.cs").read_text(encoding="utf-8")
rules = re.findall(r"case Cue\.(\w+): return new SoundRule\(Channel\.(\w+), Trigger\.(\w+), (\d+),", catalog)
expected = {f"{cue}_{i}." + ("ogg" if trigger=="Bed" else "wav"):group
            for cue, group, trigger, count in rules for i in range(1, int(count)+1)}
check(len(expected)==len(manifest) and expected.keys()=={r["file"] for r in manifest}, "catalog")
check({p.name for p in folder.iterdir() if p.suffix!=".meta"}==expected.keys(), "assets")
ids = set()
for p in Path("Assets").rglob("*"):
    if p.suffix == ".meta":
        m = re.search(r"^guid: (\w{32})$", p.read_text(), re.M)
        check(m and m[1] not in ids, p)
        ids.add(m[1])
    elif p.as_posix().startswith(("Assets/View/Audio", "Assets/Audio")):
        check(Path(str(p)+".meta").is_file(), "meta", p)

hashes = set()
peak, total, mono_min = 0, 0, 1
for row in manifest:
    p = folder / row["file"]
    check(sources[row["source"]]["seed"]==int(row["seed"]) and expected[p.name]==row["group"], p)
    sha = hashlib.sha256(p.read_bytes()).hexdigest()
    check(sha==row["sha256"] and sha not in hashes and p.stat().st_size==int(row["bytes"]), p)
    hashes.add(sha)
    total += p.stat().st_size
    loop = p.suffix==".ogg"
    meta = Path(str(p)+".meta").read_text()
    check(("loadType: 2" if loop else "loadType: 0") in meta, p)
    info = subprocess.check_output(["ffprobe","-v","error","-select_streams","a:0","-show_entries",
                                    "stream=channels,sample_rate","-of","json",str(p)])
    stream = json.loads(info)["streams"][0]
    c = int(row["channels"])
    check(stream["channels"]==c and stream["sample_rate"]=="48000", p)
    data = array.array("f",subprocess.check_output(["ffmpeg","-v","error","-i",str(p),"-f","f32le","-"]))
    if sys.byteorder == "big":
        data.byteswap()
    check(abs(len(data)/c/48000-float(row["seconds"]))<.02, p)
    mx = max(map(abs,data))
    power = sum(v*v for v in data)/len(data)
    check(.01<mx<.65 and power>1e-8, p)
    peak=max(peak,mx)
    if c==2:
        mono=sum((x+y)**2*.25 for x,y in zip(data[::2],data[1::2]))*2/len(data)
        mono_min=min(mono_min,mono/power)
        check(mono/power>.45,"mono",p)
    if loop:
        for i in range(c):
            change=abs(data[i]-data[-c+i])
            check(change<max(.004,math.sqrt(power)*3.5),"seam",p,change)
    else:
        check(abs(data[0])+abs(data[-1])<.0002,"edges",p)
print(f"PASS {len(hashes)} unique clips, {total} B, max {20*math.log10(peak):.2f} dBFS, mono loss ≤ {-10*math.log10(mono_min):.2f} dB")
