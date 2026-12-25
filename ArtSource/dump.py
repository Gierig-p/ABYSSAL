"""dump.py arquivo.dmp — módulo e endereço da exceção de um minidump"""
import struct,sys
d=open(sys.argv[1],'rb').read(); n,rva=struct.unpack_from('<II',d,8); mods=[];exc=None;mem=[]
for i in range(n):
    t,sz,r=struct.unpack_from('<III',d,rva+i*12)
    if t==4:
        c=struct.unpack_from('<I',d,r)[0]
        for k in range(c):
            b,s=struct.unpack_from('<QI',d,r+4+k*108); nr=struct.unpack_from('<I',d,r+4+k*108+20)[0]; l=struct.unpack_from('<I',d,nr)[0]; mods.append((b,s,d[nr+4:nr+4+l].decode('utf-16le')))
    if t==6: exc=r
    if t==5:
        c=struct.unpack_from('<I',d,r)[0]; mem=[struct.unpack_from('<QII',d,r+4+k*16) for k in range(c)]
def where(a):
    for b,s,m in mods:
        if b<=a<b+s: return m.split('\\')[-1]+'+0x%x'%(a-b)
tid,_,code,fl,rec,addr=struct.unpack_from('<IIIIQQ',d,exc); print('codigo 0x%x em'%code,where(addr) or hex(addr),'thread',tid)
cs,cr=struct.unpack_from('<II',d,exc+8+152); rsp=struct.unpack_from('<Q',d,cr+0x98)[0]; out=[]
for a,s,r in mem:
    if a<=rsp<a+s:
        for o in range(rsp-a,min(s,rsp-a+6000)-8,8):
            w=where(struct.unpack_from('<Q',d,r+o)[0])
            if w: out.append(w)
print('\n'.join(out[:28]))
