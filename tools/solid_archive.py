"""Create a solid archive of the exact ZIP contents and verify the round trip."""
from pathlib import Path
import hashlib, io, sys, tarfile, zipfile

source, output = map(Path,sys.argv[1:])
with zipfile.ZipFile(source) as z, tarfile.open(output,"x:xz",preset=5) as t:
    expected = {}
    for name in sorted(z.namelist(),key=lambda n:(Path(n).suffix,n)):
        data=z.read(name)
        entry=tarfile.TarInfo(name)
        entry.size=len(data)
        entry.mode=0o755 if name.endswith(".exe") else 0o644
        t.addfile(entry,io.BytesIO(data))
        expected[name]=hashlib.sha256(data).digest()
with tarfile.open(output,"r|xz") as t:
    for entry in t:
        if hashlib.sha256(t.extractfile(entry).read()).digest()!=expected.pop(entry.name):
            raise ValueError(entry.name)
if expected:
    raise ValueError("Incomplete archive")
print(output.stat().st_size,"bytes verified")
