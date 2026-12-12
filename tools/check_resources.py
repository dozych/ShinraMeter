"""Check extracted trees and compare warm sequential read time of resource data."""
import csv, hashlib, statistics, sys, time
from pathlib import Path
manifest, *folders = sys.argv[1:]
with open(manifest, encoding="utf-8") as f:
    files = {r["path"]:r["sha256"] for r in csv.DictReader(f)}
runs = {}
for root in map(Path,folders):
    paths = {p.relative_to(root).as_posix() for p in root.rglob("*") if p.is_file()}
    if paths != set(files):
        raise ValueError(paths.symmetric_difference(files))
    for name,digest in files.items():
        if hashlib.sha256((root/name).read_bytes()).hexdigest()!=digest:
            raise ValueError(name)
    runs[root] = []
    print(root.name,len(paths),"SHA-256 OK")
buf = bytearray(1024*1024)
names = sorted(k for k in files if k.startswith("resources/data/"))
for i in range(12):
    for folder in list(runs)[::1 if i%2 else -1]:
        t = time.perf_counter()
        for name in names:
            with (folder/name).open("rb",buffering=0) as stream:
                while stream.readinto(buf):
                    pass
        runs[folder].append(round(1000*(time.perf_counter()-t),3))
for folder,times in runs.items():
    print(folder.name,times,"median",statistics.median(times[2:]))
