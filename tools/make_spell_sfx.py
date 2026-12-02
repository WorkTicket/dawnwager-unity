"""Synthesizes the per-spell effect sounds into Assets/Resources/Audio (fx-*.wav). Run: python3 tools/make_spell_sfx.py"""
import numpy as np, wave, os
SR=44100; rng=np.random.default_rng(7)
out=os.path.join(os.path.dirname(__file__),'..','Assets','Resources','Audio')
def t(d): return np.arange(int(SR*d))/SR
def env(n,a=.005,r=.2):
    e=np.ones(n); na=max(1,int(SR*a)); e[:na]=np.linspace(0,1,na); nr=max(1,int(SR*r)); e[-nr:]*=np.linspace(1,0,nr); return e
def noise(n): return rng.standard_normal(n)
def lp(x,k):
    y=np.zeros_like(x); a=np.exp(-2*np.pi*k/SR); s=0
    for i,v in enumerate(x): s=a*s+(1-a)*v; y[i]=s
    return y
def sweep(d,f0,f1):
    tt=t(d); f=f0*(f1/f0)**(tt/d); return np.sin(2*np.pi*np.cumsum(f)/SR)
def save(name,x):
    x=x/ (np.abs(x).max()+1e-9)*.85; x=np.tanh(x*1.2)
    with wave.open(os.path.join(out,name+'.wav'),'wb') as w:
        w.setnchannels(1);w.setsampwidth(2);w.setframerate(SR);w.writeframes((x*32767).astype('<i2').tobytes())
def S(name,x): save('fx-'+name,x)
d=.5; n=int(SR*d); tt=t(d)
S('bolt', (noise(n)*np.exp(-tt*40)*1.0 + sweep(d,2400,120)*np.exp(-tt*9))*env(n,.001,.1))
d=.9; n=int(SR*d); tt=t(d); S('fire', (lp(noise(n),900)*3*(1-np.exp(-tt*8))*np.exp(-tt*3.2)+sweep(d,160,60)*.6*np.exp(-tt*5))*env(n,.01,.3))
d=.7; n=int(SR*d); tt=t(d); S('frost', (sum(np.sin(2*np.pi*f*tt)*np.exp(-tt*(4+i)) for i,f in enumerate([1760,2349,3136,4186]))*.5+ (noise(n)-lp(noise(n),3000))*np.exp(-tt*18)*.5)*env(n,.002,.2))
d=1.0; n=int(SR*d); tt=t(d); S('shadow', (sweep(d,220,45)*np.exp(-tt*2.5)+lp(noise(n),300)*2*np.exp(-tt*3))*env(n,.08,.4))
d=.8; n=int(SR*d); tt=t(d); S('rune', (np.sin(2*np.pi*392*tt)*np.exp(-tt*3)+np.sin(2*np.pi*587*tt)*.6*np.exp(-tt*3.5)+np.sin(2*np.pi*784*tt)*.4*np.exp(-tt*5))*env(n,.01,.3))
d=.9; n=int(SR*d); tt=t(d); S('heal', sum(np.sin(2*np.pi*f*tt)*np.clip(tt*8-i*.8,0,1)*np.exp(-tt*2.6) for i,f in enumerate([523,659,784,1047]))*env(n,.02,.35))
d=.6; n=int(SR*d); tt=t(d); S('ward', (np.sin(2*np.pi*220*tt)*np.exp(-tt*5)+np.sin(2*np.pi*330*tt)*.7*np.exp(-tt*6)+lp(noise(n),1500)*np.exp(-tt*20))*env(n,.003,.25))
d=1.0; n=int(SR*d); tt=t(d); S('summon', (sweep(d,70,220)*np.exp(-tt*2)+lp(noise(n),500)*1.5*np.exp(-((tt-.35)**2)*30)+np.sin(2*np.pi*440*tt)*.3*np.exp(-tt*4))*env(n,.05,.4))
d=.45; n=int(SR*d); tt=t(d); S('slash', ((noise(n)-lp(noise(n),2500))*np.exp(-tt*14)*(1-np.exp(-tt*200))+sweep(d,1800,500)*.3*np.exp(-tt*12))*env(n,.002,.1))
d=1.0; n=int(SR*d); tt=t(d); S('quake', (sweep(d,70,30)*np.exp(-tt*2.2)+lp(noise(n),180)*3*np.exp(-tt*3.5))*env(n,.004,.4))
d=.9; n=int(SR*d); tt=t(d); S('wind', lp(noise(n),700+900*np.sin(np.pi*tt/d)[:1].mean())*4*np.sin(np.pi*tt/d)**1.5*env(n,.1,.3))
d=.9; n=int(SR*d); tt=t(d); S('curse', (np.sin(2*np.pi*(140+6*np.sin(2*np.pi*7*tt))*tt)*np.exp(-tt*2.5)+np.sin(2*np.pi*(147)*tt*1.5)*.5*np.exp(-tt*3)+lp(noise(n),600)*.5*np.exp(-tt*4))*env(n,.03,.3))
d=.5; n=int(SR*d); tt=t(d); S('draw', ((noise(n)-lp(noise(n),1800))*np.sin(np.pi*np.clip(tt/d,0,1))**2*.8+sweep(d,500,1500)*.2*np.exp(-tt*6))*env(n,.01,.15))
print('ok')
