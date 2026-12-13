"""Run from the repository root with a fresh publish folder and output zip."""
from pathlib import Path
import csv, hashlib, sys, zipfile

publish, output = map(Path, sys.argv[1:3])
if sys.argv[3:] not in ([], ["--phoenix"]):
    raise ValueError("Expected publish output.zip [--phoenix]")
assert (publish / "ShinraMeter.exe").is_file()
files = {p.relative_to(publish).as_posix():p for p in publish.rglob("*") if p.is_file() and p.suffix.lower() != ".pdb"}
for root in ("resources","lib"):
    for path in Path(root).rglob("*"):
        if path.is_file() and not any(part.startswith(".git") for part in path.parts):
            files[path.as_posix()] = path
if sys.argv[3:]:
    files["resources/config/phoenix-profile.txt"] = Path("docs/PHOENIX.md")
    files["SKILL_BREAKDOWN.md"] = Path("docs/SKILL_BREAKDOWN.md")
files["LICENSE"] = Path("LICENSE")
with zipfile.ZipFile(output, "x", zipfile.ZIP_DEFLATED, compresslevel=9) as z, output.with_suffix(".csv").open("w",newline="",encoding="utf-8") as f:
    writer = csv.writer(f)
    writer.writerow(["path","bytes","compressed","sha256"])
    for name,p in sorted(files.items()):
        data = p.read_bytes()
        z.writestr(name,data)
        writer.writerow([name,len(data),z.getinfo(name).compress_size,hashlib.sha256(data).hexdigest()])
with zipfile.ZipFile(output) as z:
    if z.testzip() is not None:
        raise ValueError("CRC mismatch")
    print(len(files),sum(i.file_size for i in z.infolist()),output.stat().st_size)
output.with_suffix(".sha256").write_text(hashlib.sha256(output.read_bytes()).hexdigest()+"  "+output.name+"\n")
