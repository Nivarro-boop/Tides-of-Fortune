"""Original score for Tides of Fortune. Render from source with numpy, scipy and soundfile."""
from pathlib import Path
import math
import numpy as np
from scipy import signal
import soundfile as sf

OUT=Path(__file__).resolve().parents[1]/"assets"/"audio"
OUT.mkdir(exist_ok=True,parents=True)
rng=np.random.default_rng(814205)
HZ=32000
T=math.tau

def clock(n):
    return np.arange(round(n*HZ),dtype=np.float32)/HZ

def pitch(k):
    return 440*2**((k-69)/12)

def oscillator(f,t):
    return np.sin(T*f*t)

def filter_noise(t,lo=80,hi=3000):
    sos=signal.butter(2,[lo,hi],fs=HZ,btype="bandpass",output="sos")
    out=signal.sosfilt(sos,rng.normal(size=len(t))).astype(np.float32)
    return out/(out.std()+1e-6)

def smooth(t,attack,tail):
    return (np.clip(t/attack,0,1)*np.clip((t[-1]-t)/tail,0,1))**1.25

def store(name,x,vol=.75,music=False):
    x=x-x.mean()
    s=np.max(np.abs(x))
    if music:
        x=np.tanh(x/s*1.6)
        s=np.max(np.abs(x))
    x=x*vol/max(s,1e-7)
    channels=1 if x.ndim==1 else x.shape[1]
    with sf.SoundFile(str(OUT/(name+".ogg")),"w",samplerate=HZ,channels=channels,format="OGG",subtype="VORBIS") as audio:
        for i in range(0,len(x),16384):audio.write(x[i:i+16384])
    print(name,len(x)/HZ,round(float(np.sqrt(np.mean(x*x))),4),flush=True)

def note(k,duration,mode):
    f=pitch(k)
    t=clock(duration)
    a=T*f*t
    if mode=="lute":
        body=np.sin(a)+.55*np.sin(2.002*a+.25)+.36*np.sin(3.008*a)+.17*np.sin(4.012*a)+.05*np.sin(a*7)
        x=body*np.exp(-4.42*t)+.21*np.sin(a*.996)*np.exp(-2.87*t)
        x+=filter_noise(t,1150,6000)*.058*np.exp(-113*t)
        return x*smooth(t,.0024,.084)
    if mode=="bass":
        x=np.sin(a)+.51*np.sin(2.001*a)+.27*np.sin(3*a)+.19*np.sin(4.017*a)+.157*np.sin(5.061*a)
        return x*np.exp(-2.32*t)*smooth(t,.019,.136)
    if mode=="cello":
        a+=.042*np.sin(T*4.86*t)
        x=np.sin(a)+.49*np.sin(a*2.002)+.38*np.sin(a*3.007+.5)+.19*np.sin(a*4.01)+.128*np.sin(a*5.012)+.066*np.sin(a*7.006)
        return x*smooth(t,.146,.24)*(.93+.07*np.sin(T*t*1.65))
    if mode=="bell":
        x=np.sin(a)+.46*np.sin(2.008*a)*np.exp(-1.26*t)+.21*np.sin(4.097*a)*np.exp(-4.28*t)
        return x*np.exp(-2.55*t)*smooth(t,.002,.095)
    if mode=="reed":
        a+=.13*np.sin(T*5.14*t)*np.clip(t*4.2,0,1)
        b=np.sin(a*.998)+.37*np.sin(a*2.005)+.3*np.sin(a*3.001)+.095*np.sin(a*4)+.09*np.sin(a*5)+.039*np.sin(a*7.005)
        x=.56*b+.39*np.sin(a*1.008)+.24*np.sin(2*a*.993)
        return x*smooth(t,.055,.086)
    if mode=="horn":
        phase=a+.19*np.sin(T*4.1*t)*np.clip(t*3,0,1)
        x=np.sin(phase)+.77*np.sin(2*phase)+.34*np.sin(3.001*phase)+.16*np.sin(4.001*phase)
        return x*smooth(t,.095,.15)
    if mode=="flute":
        a+=.2*np.sin(T*5.5*t)*np.clip(t*4,0,1)+.26*np.exp(-90*t)
        x=np.sin(a)+.1*np.sin(2.001*a)+.18*np.sin(a*3)+.038*np.sin(a*5.003)
        x+=filter_noise(t,900,5200)*(.018+.096*np.exp(-31*t))
        return x*smooth(t,.042,.083)*(.92+.08*np.sin(T*5.55*t+.3))
    if mode=="drum":
        x=np.sin(a+12*(1-np.exp(-49*t)))*np.exp(-10*t)+filter_noise(t,164,1880)*.29*np.exp(-25*t)
        return x*smooth(t,.002,.035)
    if mode=="brush":
        return filter_noise(t,4490,13400)*smooth(t,.005,.046)*np.exp(-35*t)
    raise ValueError(mode)

# Original six-eight melody in D minor. Each pair is one bar.
CHORDS={
    "d":[38,57,62,65,69],"a":[33,52,57,61,64],"f":[41,57,60,65,69],"g":[31,55,58,62,67],
    "b":[34,53,58,62,65],"c":[36,55,60,64,67],"m":[33,52,57,60,64],"e":[40,55,58,62,67]}
VERSE=[
    ("d",[(69,2),(67,1),(65,2),(64,1)]),("b",[(62,3),(58,2),(60,1)]),
    ("f",[(65,3),(69,2),(72,1)]),("c",[(67,4),(64,1),(67,1)]),
    ("g",[(70,2),(69,1),(67,2),(65,1)]),("d",[(69,2),(65,1),(62,3)]),
    ("b",[(65,2),(67,1),(65,2),(62,1)]),("a",[(64,4),(61,2)]),
    ("d",[(62,2),(65,1),(69,1),(72,1),(69,1)]),("c",[(67,3),(64,3)]),
    ("b",[(65,3),(62,2),(65,1)]),("f",[(69,4),(72,2)]),
    ("g",[(70,1),(69,1),(67,1),(62,2),(67,1)]),("b",[(65,2),(62,1),(58,2),(62,1)]),
    ("a",[(61,2),(64,1),(69,2),(67,1)]),("d",[(65,2),(64,1),(62,3)])]
REFRAIN=[
    ("f",[(72,3),(69,2),(65,1)]),("c",[(67,2),(69,1),(72,2),(74,1)]),
    ("b",[(74,3),(70,2),(67,1)]),("d",[(69,3),(65,3)]),
    ("g",[(67,2),(70,1),(74,2),(76,1)]),("d",[(77,2),(76,1),(74,3)]),
    ("c",[(72,3),(67,2),(64,1)]),("a",[(69,4),(67,2)]),
    ("f",[(65,2),(69,1),(72,2),(69,1)]),("c",[(67,3),(64,2),(60,1)]),
    ("g",[(62,1),(65,1),(67,1),(70,3)]),("d",[(69,4),(65,2)]),
    ("b",[(70,3),(65,2),(62,1)]),("c",[(67,2),(64,1),(60,2),(64,1)]),
    ("a",[(61,2),(64,1),(67,2),(64,1)]),("d",[(62,6)])]

def score(name,pulse,sequence,styles):
    bar=pulse*6
    song=np.zeros((round(HZ*bar*len(sequence)),2),np.float32)
    def play(offset,k,dur,mode,gain,pan=0):
        left=round((offset*pulse+rng.uniform(-.0038,.0038))*HZ)%len(song)
        x=note(k,dur*pulse,mode)*gain*rng.uniform(.91,1.05)
        for ch,fac in [(0,1-pan),(1,1+pan)]:
            end=left+len(x)
            n=min(len(song),end)-left
            song[left:left+n,ch]+=x[:n]*fac
            if end>len(song):song[:end-len(song),ch]+=x[n:]*fac
    for b,(ch,melody) in enumerate(sequence):
        base=b*6
        chord=CHORDS[ch]
        style=styles[b//16]
        restful=style in ["still","mist"]
        action=style=="storm"
        silent_lead=(style=="intro" and b%16<8) or (style=="still" and b%16<12)
        play(base,chord[0],5 if restful else 3.27,"bass",.49)
        if not restful:
            play(base+3,chord[0]+7 if b%2==0 else chord[0]+12,3.2,"bass",.28)
        if style in ["mist","intro","sails","storm","still"]:
            play(base-.3,chord[0]+12,6.52,"cello",.115,-.34)
            play(base,chord[2],6.42,"cello",.105,.48)
        voice=["lute","bell"][int(restful)]
        phrase=[1,2,3,4,3,2] if b%2==0 else [1,3,4,2,4,3]
        for j,n in enumerate(phrase):
            if restful and j not in (0,2,3,5):continue
            vol=.157 if j%3!=0 else .229
            play(base+j,chord[n]+(12 if restful and j==5 else 0),4.3,voice,vol,-.32+.1*(j%3))
            if action:play(base+j,chord[0]+12,1.12,"cello",.18,.15)
        if style in ["sails","storm","joy"]:
            for j in [1.01,2.51,4.0,5.08]:
                for n in range(1,4):play(base+j+n*.045,chord[n]+(12 if n==1 else 0),1.25,"lute",.105,.45)
        if not restful and not silent_lead:
            for j in ([0,2,3,4.5,5] if action else [0,3]):
                play(base+j,36 if j==0 else 41,1.88,"drum",.57 if j==0 or action else .31)
            for j in range(6):play(base+j,0,.8,"brush",.037 if j%3 else .095,.46)
        if silent_lead:continue
        pos=base
        for k,length in melody:
            mode="reed" if style in ["sails","joy"] else ("horn" if action else "flute")
            shift=-12 if action else 0
            play(pos,k+shift,length*1.06,mode,.32 if not restful else .219,.09)
            if style=="sails" and (length>=2):play(pos,k+12,length+.25,"flute",.123,-.25)
            if action and length>=2:play(pos,k,length,"reed",.224,.28)
            if style in ["joy","intro"] and length>2:play(pos,k+12,length+1.6,"bell",.091,-.36)
            pos+=length
    # Short wooden reflections and a diffuse unbroken loop tail.
    for delay,level in [(.071,.17),(.102,.12),(.135,.119),(.225,.106),(.412,.084),(.543,.05)]:
        song+=np.roll(song[:,::-1],round(HZ*delay),axis=0)*level
    store(name,song,.81,True)

def ambient():
    for name in ["breakers","shower","gale","deep"]:
        t=clock(18)
        stereo=[]
        for i in range(2):
            def n(lo,hi):return filter_noise(t,lo,hi)
            tide=.5+.38*np.sin(T*(3*t/18)+i*.42)+.107*np.sin(T*(5*t/18)+i*.22)
            white=.44+.28*np.sin(T*(3*t/18)-.83+i*.49)+.11*np.sin(T*(9*t/18)+i*.8)
            if name=="breakers":
                y=(n(85,460)*.46+n(160,970)*.32)*(tide+.41)+white*n(660,7080)*.6+n(2350,7100)*.08
            if name=="shower":
                y=n(2500,13700)+n(1200,3050)*.39
                for j in range(720):
                    p=rng.integers(len(t)-3000)
                    d=t[:2300]
                    y[p:p+len(d)]+=np.sin(T*d*rng.uniform(610,2450)*(1.0+d*5))*np.exp(-146*d)*rng.uniform(.5,2.1)
            if name=="gale":
                y=n(44,231)*(.72+tide)+n(336,1850)*.19*(1+white)+.1*np.sin(T*235*t+21*tide)*tide
            if name=="deep":
                y=n(49,122)*(.5+white)+n(206,472)*.15+.09*np.sin(T*146*t+.26*np.sin(T*t))
            y[:240]*=np.linspace(0,1,240)
            y[-240:]*=np.linspace(1,0,240)
            stereo.append(y)
        store(name,np.array(stereo).T,.68)

def sfx():
    for name,melody in {"tap":[74,81],"hover":[77],"back":[69,62],"loot":[76,81,88],"award":[62,69,74,77,81,86],"save":[65,72,77],"chat":[81,79],"pin":[74,76,81]}.items():
        gap=.051 if name in ["tap","hover","back"] else .088
        length=.28 if gap<.06 else .95
        x=clock(length+gap*len(melody)+.05)*0
        for i,k in enumerate(melody):
            start=round(i*gap*HZ)
            body=note(k,length,"bell" if name not in ("tap","back") else "lute")*np.exp(-clock(length)*(8 if gap<.058 else 1))
            x[start:start+len(body)]+=body
        store(name,x,.39 if name=="hover" else .62)
    for name,dt in {"step":.135,"deck":.198,"splash":.79,"block":.64,"strike":.364,"blast":1.93,"sink":2.46,"slash":.368,"wood":.66,"hurt":.35,"heal":.79,"smoke":.6,"gull":2.52,"thunder":4.05,"sail":.96}.items():
        t=clock(dt)
        def n(lo,hi):return filter_noise(t,lo,hi)
        def env(rate):return np.exp(-rate*t)
        if name in ("step","deck"):
            x=.37*n(56,371)*env(36)+n(790,3700)*.18*env(43)
            if name=="deck":x+=.41*oscillator(175,t)*env(25)+.28*oscillator(393,t)*env(32)
        elif name=="blast":
            x=(n(42,292)*.87+n(900,5100)*.43)*env(16)+.56*n(43,151)*env(2.7)+1.4*np.sin(T*54*t+14*(1-env(21)))*env(6.6)
            x=np.tanh(x*1.32)
        elif name in ("strike","hurt","wood","block"):
            f={"strike":411,"block":811,"wood":145,"hurt":108}[name]
            x=n(80,718)*env(22)+.38*n(880,6260)*env(47)+1.4*oscillator(f,t)*env(12)
            if name in ("strike","block"):
                for h in [1.38,1.66,2.14,3.22]:x+=.47*oscillator(f*h,t)*env(7)
        elif name in ("splash","sink"):
            x=(n(110,1200)*.91+n(785,6200)*.34)*env(5.7 if name=="splash" else 1.77)
            for j in range(39):
                p=rng.integers(round(len(t)*.67))
                z=t[:2300]
                x[p:p+len(z)]+=rng.uniform(1,2.1)*np.sin(T*rng.uniform(380,1301)*z*(1+z*9.7))*np.exp(-78*z)*env(3)[p]
        elif name=="gull":
            x=np.zeros_like(t)
            for j,st in enumerate([.027,.69,1.066,1.59]):
                q=t[:int(HZ*(.56 if j==0 else .3))]
                f=1040+340*np.sin(q*7.5+.25)+np.sin(q*102)*24-167*q
                phase=T*np.cumsum(f)/HZ
                y=(np.sin(phase)+.28*np.sin(2*phase)+.12*np.sin(3*phase))*smooth(q,.08,.157)
                x[int(st*HZ):int(st*HZ)+len(q)]+=y*(1-.12*j)
        elif name=="heal":
            x=np.sin(T*(450*t+232*t*t))*smooth(t,.22,.46)
        elif name=="thunder":
            x=n(27,139)*env(.86)*(.42+np.cos(t*7.56)**4)+n(72,540)*env(2.8)
        else:
            x=(n(204,1140)+.21*n(1200,6223))*np.sin(t*math.pi/dt)**(3 if name=="slash" else 1.4)
        store(name,x*smooth(t,.004,dt*.26),.8)
if __name__=="__main__":
    sfx()
    ambient()
    score("morning",.259,VERSE+REFRAIN+VERSE,["intro","sails","joy"])
    score("passage",.235,REFRAIN+VERSE+VERSE+REFRAIN,["mist","joy","still","sails"])
    score("starlight",.33,VERSE+REFRAIN+VERSE,["mist","still","mist"])
    score("corsairs",.191,REFRAIN+VERSE,["storm","storm"])

