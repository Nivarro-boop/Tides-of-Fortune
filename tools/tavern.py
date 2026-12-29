"""Tavern bed for the walkable taproom: lute jig, hand drum, murmur, fire and mugs. Also the dice sound.
Loops without a seam: every tail wraps around to the start. Run: python tools/tavern.py"""
from pathlib import Path
import math
import numpy as np
from scipy import signal
import soundfile as sf

OUT=Path(__file__).resolve().parents[1]/"assets"/"audio"
HZ=32000
T=math.tau
rng=np.random.default_rng(1877)
BEAT=60/112/3*2      # eighth notes of a 6/8 jig
BARS=24
LENGTH=int(BARS*6*BEAT*HZ)

def pitch(k):return 440*2**((k-69)/12)

def add(bed,at,x,gain):
    start=int(at*HZ)%len(bed)
    for piece in range(0,len(x),len(bed)):
        block=x[piece:piece+len(bed)]
        first=min(len(block),len(bed)-start)
        bed[start:start+first]+=block[:first]*gain
        if first<len(block):bed[:len(block)-first]+=block[first:]*gain

def pluck(k,seconds,bright=.5):
    """Karplus-Strong string with a wooden body."""
    f=pitch(k)
    n=int(HZ/f)
    line=rng.uniform(-1,1,n)
    line=signal.lfilter([bright,1-bright],[1],line)
    out=np.zeros(int(seconds*HZ))
    out[:n]=line
    decay=.9965 if k>60 else .9982
    for i in range(n,len(out),n):
        prev=out[i-n:i]
        block=decay*.5*(prev+np.concatenate(([out[i-n-1] if i-n>0 else 0],prev[:-1])))
        end=min(i+n,len(out))
        out[i:end]=block[:end-i]
    body=signal.sosfilt(signal.butter(1,[95,3600],fs=HZ,btype="bandpass",output="sos"),out)
    t=np.arange(len(body))/HZ
    return body*np.clip((seconds-t)/.05,0,1)

def drum(low=True):
    t=np.arange(int(.32*HZ))/HZ
    f=92 if low else 205
    skin=np.sin(T*(f*t+7*np.exp(-t*30)/30*-1))*np.exp(-t*(13 if low else 26))
    slap=signal.sosfilt(signal.butter(2,[600,3800],fs=HZ,btype="bandpass",output="sos"),rng.normal(size=len(t)))*np.exp(-t*75)
    return skin+slap*(.25 if low else .5)

# D dorian jig, 0 = rest. Three phrases of eight bars.
A=[62,65,69,74,72,69, 67,65,67,69,65,62, 60,64,67,72,71,67, 69,67,64,60,62,64,
   62,65,69,74,76,77, 76,74,72,69,67,65, 67,69,67,64,62,60, 62,0,69,62,0,0]
C=[74,0,74,77,76,74, 72,74,72,69,67,65, 67,0,67,72,71,69, 67,65,64,60,0,60,
   74,0,74,77,79,81, 79,77,76,74,72,69, 67,69,71,72,67,64, 62,0,62,62,0,0]
ROOTS=[[50,53,48,48,50,53,48,50],[50,53,48,48,50,58,48,50],[50,45,48,43,50,53,48,50]]
MELODY=A+C+A

def music():
    bed=np.zeros(LENGTH)
    for i,k in enumerate(MELODY):
        when=i*BEAT+rng.normal(0,.006)
        if k:
            add(bed,max(0,when),pluck(k+12*(i>=96 and i%12<6)*0,1.15,.55),.78 if i%3==0 else .6)
            if i%6==0:add(bed,when+.012,pluck(k-12 if k>66 else k+7,1.1,.4),.33)
    for bar in range(BARS):
        root=ROOTS[bar//8][bar%8]
        for step,shift in [(0,0),(3,7)]:add(bed,(bar*6+step)*BEAT,pluck(root-12+shift,1.5,.35),.95)
        for step in [2,5]:
            for j,n in enumerate([12,15 if root in(50,45) else 16,19]):add(bed,(bar*6+step)*BEAT+j*.011,pluck(root+n,.42,.6),.17)
        for step in range(6):
            if step==0 or step==3:add(bed,(bar*6+step)*BEAT,drum(step==0),.42)
            elif rng.random()<.55:add(bed,(bar*6+step)*BEAT,drum(False),.14)
    return bed/np.max(np.abs(bed))

def murmur():
    """Many overlapping syllables. No words, only the breath of a full room."""
    bed=np.zeros(LENGTH)
    for voice in range(13):
        base=rng.uniform(95,215)
        at=rng.uniform(0,3)
        while at<LENGTH/HZ:
            for _ in range(rng.integers(3,11)):
                d=rng.uniform(.09,.24)
                t=np.arange(int(d*HZ))/HZ
                f=base*rng.uniform(.88,1.2)
                source=signal.sawtooth(T*f*t+.4*np.sin(T*5*t))*.6+rng.normal(size=len(t))*.12
                out=np.zeros(len(t))
                f1,f2=rng.uniform(320,760),rng.uniform(900,2100)
                for c,g in[(f1,1.),(f2,.42)]:
                    b,a=signal.iirpeak(c,5,fs=HZ)
                    out+=signal.lfilter(b,a,source)*g
                add(bed,at,out*np.sin(np.pi*np.clip(t/d,0,1))**.8,rng.uniform(.3,1.))
                at+=d*rng.uniform(.85,1.25)
            at+=rng.uniform(.8,5.)
    room=np.zeros(LENGTH)
    for delay,g in[(0,1.),(.031,.55),(.057,.42),(.093,.3),(.147,.2)]:room+=np.roll(bed,int(delay*HZ))*g
    room=signal.sosfilt(signal.butter(2,[140,1700],fs=HZ,btype="bandpass",output="sos"),np.concatenate((room,room)))[LENGTH:]
    return room/np.max(np.abs(room))

def fire():
    noise=rng.normal(size=LENGTH*2)
    low=signal.sosfilt(signal.butter(2,[60,420],fs=HZ,btype="bandpass",output="sos"),noise)[LENGTH:]
    bed=low/np.std(low)*.05
    for _ in range(int(LENGTH/HZ*7)):
        t=np.arange(int(.02*HZ))/HZ
        snap=rng.normal(size=len(t))*np.exp(-t*rng.uniform(250,900))
        add(bed,rng.uniform(0,LENGTH/HZ),snap,rng.uniform(.05,.45)**1.5)
    return bed

def clinks():
    bed=np.zeros(LENGTH)
    for _ in range(15):
        at=rng.uniform(0,LENGTH/HZ)
        for hit in range(rng.integers(1,3)):
            t=np.arange(int(.22*HZ))/HZ
            f=rng.uniform(900,2100)
            x=sum(np.sin(T*f*r*t)*np.exp(-t*d) for r,d in[(1,24),(2.71,38),(5.2,60)])
            add(bed,at+hit*rng.uniform(.06,.13),x,rng.uniform(.05,.16))
    return bed

def store(name,x,vol):
    x=x*vol/np.max(np.abs(x))
    with sf.SoundFile(str(OUT/(name+".ogg")),"w",samplerate=HZ,channels=1,format="OGG",subtype="VORBIS") as audio:
        for i in range(0,len(x),16384):audio.write(x[i:i+16384])
    print(name,round(len(x)/HZ,2),"s  rms",round(float(np.sqrt(np.mean(x*x))),4))

def dice():
    out=np.zeros(int(1.25*HZ))
    at=0.
    for i in range(9):
        t=np.arange(int(.05*HZ))/HZ
        f=rng.uniform(1500,2600)
        x=(np.sin(T*f*t)*.6+rng.normal(size=len(t))*.4)*np.exp(-t*110)
        add(out,at,x,1.*.82**i)
        at+=.05+.022*i*rng.uniform(.8,1.2)
    return out

if __name__=="__main__":
    store("tavern",music()*.62+murmur()*.40+fire()*.5+clinks()*.6,.82)
    store("dice",dice(),.7)
