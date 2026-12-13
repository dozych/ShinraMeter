"""Summarize a one-second Measure-Meter.ps1 trace. CPU mean is time weighted."""
import csv,math,statistics,sys

with open(sys.argv[1],encoding="utf-8-sig") as f:
    rows=list(csv.DictReader(f))
if not rows: raise ValueError("No samples")
def numbers(key):return [float(r[key]) for r in rows]
times=numbers("seconds")
dt=[b-a for a,b in zip([0]+times,times)]
if min(dt)<=0:raise ValueError("Non-monotonic timestamps")
print(f"{len(rows)} samples / {times[-1]:.2f} s, responding {sum(r['responding']=='True' for r in rows)}/{len(rows)}")
print("|Metric|First|Mean|P95|Peak|Last|")
print("|---|---:|---:|---:|---:|---:|")
for key in ["cpu_machine_pct","cpu_core_pct","working_bytes","private_bytes","threads","handles"]:
    scale=1048576 if key.endswith("_bytes") else 1
    v=[n/scale for n in numbers(key)]
    mean=sum(x*d for x,d in zip(v,dt))/times[-1] if key.startswith("cpu_") else statistics.mean(v)
    print(f"|{key.replace('_bytes',' MiB')}|{v[0]:.2f}|{mean:.2f}|{sorted(v)[math.ceil(.95*len(v))-1]:.2f}|{max(v):.2f}|{v[-1]:.2f}|")
print("Process lifetime peak working set (MiB)",max(numbers("peak_working_bytes"))/1048576)
