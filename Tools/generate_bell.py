"""Original additive-synthesis chapel bell; no sampled or external audio."""
from pathlib import Path
import math, random, struct, wave
root=Path(__file__).resolve().parents[1]/'Assets/Room06/Resources/Warden'
root.mkdir(parents=True,exist_ok=True)
rate=44100; length=2.2; random.seed(206)
partials=[(130.81,.55,1.3),(261.62,.34,.85),(353.19,.2,.68),(527.17,.13,.45),(708.99,.10,.32),(1098.8,.06,.22)]
samples=[]; filtered=0
for i in range(int(rate*length)):
    t=i/rate
    tone=sum(amp*math.exp(-t/decay)*math.sin(2*math.pi*freq*t) for freq,amp,decay in partials)
    filtered=.72*filtered+.28*random.uniform(-1,1)
    attack=min(1,t/.003)
    fade=min(1,(length-t)/.2)
    samples.append((tone+filtered*.8*math.exp(-t/.025))*attack*fade)
peak=max(abs(x) for x in samples)
with wave.open(str(root/'BellImpact.wav'),'wb') as out:
    out.setparams((1,2,rate,0,'NONE','not compressed'))
    out.writeframes(b''.join(struct.pack('<h',int(x/peak*24000)) for x in samples))
print('Created original BellImpact.wav',root)
