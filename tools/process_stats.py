"""RSS, aggregate processor time, per-process 3D GPU engine and dedicated video memory via Windows PDH."""
import ctypes as C
import ctypes.wintypes as W
import sys
import time
import psutil

DWORD = W.DWORD

class Value(C.Structure):
    _fields_ = [('status',DWORD),('value',C.c_double)]

class Item(C.Structure):
    _fields_ = [('name',W.LPWSTR),('counter',Value)]

class GPU:
    def __init__(self):
        self.dll=C.WinDLL("pdh") if sys.platform=="win32" else None
        self.query=C.c_void_p()
        self.counters={}
        if not self.dll:return
        if self.dll.PdhOpenQueryW(None,0,C.byref(self.query))!=0:return
        for key,path in [('gpu_3d',r'\GPU Engine(*)\Utilization Percentage'),
                         ('gpu_mem',r'\GPU Process Memory(*)\Dedicated Usage'),
                         ('gpu_shared',r'\GPU Process Memory(*)\Shared Usage')]:
            counter=C.c_void_p()
            if self.dll.PdhAddEnglishCounterW(self.query,path,0,C.byref(counter))==0:self.counters[key]=counter
        self.dll.PdhCollectQueryData(self.query)

    def query_all(self,procs):
        data={pid:{} for pid in procs}
        if not self.query:return data
        self.dll.PdhCollectQueryData(self.query)
        for key,handle in self.counters.items():
            n=DWORD()
            size=DWORD()
            self.dll.PdhGetFormattedCounterArrayW(handle,0x200,C.byref(size),C.byref(n),None)
            if not size.value:continue
            buffer=C.create_string_buffer(size.value)
            status=self.dll.PdhGetFormattedCounterArrayW(handle,0x200,C.byref(size),C.byref(n),buffer)
            if status!=0:continue
            values=C.cast(buffer,C.POINTER(Item))
            for i in range(n.value):
                item=values[i]
                name=item.name or ""
                if item.counter.status>1 or not name.startswith("pid_"):continue
                if key=='gpu_3d' and 'engtype_3D' not in name:continue
                try:pid=int(name.split('_',2)[1])
                except ValueError:continue
                if pid not in data:continue
                if key=='gpu_3d':
                    data[pid][key]=max(data[pid].get(key,0),item.counter.value)
                else:data[pid][key]=data[pid].get(key,0)+item.counter.value
        return data

    def close(self):
        if self.query:self.dll.PdhCloseQuery(self.query)

class Monitor:
    def __init__(self):
        self.gpu=GPU()
        self.zero=time.perf_counter()
        self.measurements={}

    def update(self,procs):
        now=time.perf_counter()-self.zero
        gpu=self.gpu.query_all(procs)
        for pid,tag in procs.items():
            try:
                target=psutil.Process(pid)
                memory=target.memory_info()
                cpu=target.cpu_times()
                t={'time':now,'rss':memory.rss,'private':getattr(memory,'private',0),'cpu':cpu.user+cpu.system}
                t.update(gpu.get(pid,{}))
                self.measurements.setdefault(tag,[]).append(t)
            except psutil.Error:pass

    def summary(self):
        out={}
        for tag,series in self.measurements.items():
            s=[v for v in series if v['time']>=2] or series
            cpu=(s[-1]['cpu']-s[0]['cpu'])/max(.0001,s[-1]['time']-s[0]['time'])
            vals={'cpu_percent_machine':round(100*cpu/psutil.cpu_count(),2),'cpu_core_equivalents':round(cpu,2),'n':len(s)}
            for key in ['rss','private','gpu_mem','gpu_shared','gpu_3d']:
                samples=[v[key] if key=='gpu_3d' else v[key]/1048576 for v in s if key in v]
                if not samples:continue
                vals[key+'_mean']=round(sum(samples)/len(samples),2)
                vals[key+'_max']=round(max(samples),2)
            out[tag]=vals
        return out

if __name__=='__main__':
    sampler=GPU()
    time.sleep(.5)
    results=sampler.query_all(psutil.pids())
    print('GPU counters',list(sampler.counters.keys()),'sample instances',sum(1 for x in results.values() if 'gpu_3d' in x))
    sampler.close()

