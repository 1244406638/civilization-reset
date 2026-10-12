"""Original deterministic additive synthesis. No samples, external music or credentials.
Run from repository root; writes mono PCM16 at 22050 Hz plus measured provenance.
"""
import array, hashlib, json, math, pathlib, random, sys, wave
ROOT = pathlib.Path(__file__).resolve().parents[1]
OUT = ROOT / 'client/Assets/Resources/OriginalAudio'
RATE = 22050
OUT.mkdir(parents=True, exist_ok=True)
reports = []

def save(name, data, loop=False):
    peak = max(abs(x) for x in data) or 1
    gain = min(1, .65 / peak)
    pcm = array.array('h', (int(max(-1, min(1, x * gain)) * 32767) for x in data))
    if sys.byteorder != 'little': pcm.byteswap()
    path = OUT / (name + '.wav')
    with wave.open(str(path), 'wb') as f:
        f.setparams((1, 2, RATE, len(data), 'NONE', 'not compressed')); f.writeframes(pcm.tobytes())
    assert max(abs(x) for x in pcm) < 32767
    assert abs(pcm[0]) < 10 and abs(pcm[-1]) < 10
    reports.append(dict(file=str(path.relative_to(ROOT)).replace('\\','/'), sha256=hashlib.sha256(path.read_bytes()).hexdigest(), seconds=len(data)/RATE, peak=max(abs(x) for x in pcm)/32767, loop=loop, endpoint_delta=abs(pcm[0]-pcm[-1])))

def tone(data, start, duration, frequency, amplitude=.15, bell=False):
    offset = int(start*RATE); count = int(duration*RATE)
    for j in range(count):
        t=j/RATE; u=j/max(1,count-1)
        envelope=min(1,t/.015)*math.exp(-u*(5 if bell else 2))*min(1,(1-u)*15)
        value=math.sin(2*math.pi*frequency*t)+(.25*math.sin(2*math.pi*frequency*2.01*t) if bell else .12*math.sin(2*math.pi*frequency*2*t))
        if offset+j < len(data): data[offset+j]+=amplitude*envelope*value

for name, notes, beat in [('gallery', [62,69,74,76,69,67,64,69,72,74,67,64,62,67,69,64],.75),('exploration',[50,57,62,64,57,55,52,57,60,62,55,52,50,55,57,52],.6)]:
    data=[0.] * int(RATE*beat*32)
    for k in range(32):
        midi=notes[k%16]; tone(data,k*beat,beat*1.8,440*2**((midi-69)/12),.14,True)
        if k%4==0: tone(data,k*beat,beat*3.5,440*2**((midi-81)/12),.07)
    # Phrase rests at both boundaries: deliberately loop-safe rather than cutting a sustained note.
    for i in range(int(RATE*.1)): data[i]*=i/(RATE*.1); data[-1-i]*=i/(RATE*.1)
    save(name,data,True)
for name, notes in [('pickup',[880,1174.66]),('confirm',[587.33,739.99,880]),('warning',[440,440]),('hit',[110,73.42]),('victory',[587.33,739.99,880,1174.66])]:
    data=[0.] * int(RATE*(len(notes)*.14+.5))
    for k,note in enumerate(notes): tone(data,k*.14,.45,note,.2,True)
    save(name,data)
(ROOT/'docs/art/original-audio-v1.json').write_text(json.dumps({'method':'original additive synthesis; deterministic source tools/generate_original_audio.py','review':'待审核；未进行人工听感验收','assets':reports},ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print('AUDIO PASS:',len(reports),'files; PCM bounds, endpoints and hashes verified')
