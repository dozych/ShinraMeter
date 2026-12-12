"""Run prebuilt Stats.dll folders in ABBA order. Use Release and separate output folders."""
import csv, statistics, subprocess, sys
from pathlib import Path
a,b,out=map(Path,sys.argv[1:])
samples={}
with out.open("x",newline="",encoding="utf-8") as f:
    w=csv.writer(f)
    w.writerow(["folder","run","case","pass","ms","bytes"])
    for run,folder in enumerate((a,b,b,a),1):
        output=subprocess.check_output(["dotnet",str(folder/"Stats.dll")],text=True)
        lines=output.strip().splitlines()
        if len(lines)!=16:
            raise ValueError(output)
        for i,line in enumerate(lines):
            case="totals" if i<8 else "received"
            ms,_,size,_=line.split()[-4:]
            ms=float(ms.replace(",","."))
            size=int(size)
            w.writerow([folder.name,run,case,i%8,ms,size])
            if i%8>=2:
                samples.setdefault((folder,case),[]).append((ms,size))
for (folder,case),values in samples.items():
    print(folder.name,case,*(round(statistics.median(col),3) for col in zip(*values)))
