"""Read local metadata only. No imports from model folders, no model loading."""
import ctypes as c
import json, os, re, struct, subprocess, sys, uuid
from pathlib import Path
from urllib.request import build_opener, ProxyHandler, HTTPRedirectHandler
from urllib.parse import urlsplit
from concurrent.futures import ThreadPoolExecutor

ROOT = Path.cwd()
HOME = Path.home()
GiB = 1024**3

def hardware():
    info = dict(Cpu=os.environ.get('PROCESSOR_IDENTIFIER','CPU'), Threads=os.cpu_count() or 1,
                Ram=0, Free=0, Gpu='', Vram=0)
    try:
        import winreg
        with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE,r'HARDWARE\DESCRIPTION\System\CentralProcessor\0') as k:
            info['Cpu']=winreg.QueryValueEx(k,'ProcessorNameString')[0].strip()
    except OSError: pass
    mem=(c.c_uint64*8)()
    mem[0]=c.sizeof(mem)
    if c.windll.kernel32.GlobalMemoryStatusEx(c.byref(mem)):
        info.update(Ram=mem[1],Free=mem[2])
    # DXGI 1.1 uses pointer-sized video memory, including adapters above 4 GiB.
    class Desc(c.Structure):
        _fields_=[('name',c.c_wchar*128),('ids',c.c_uint*4),('vram',c.c_size_t),
                  ('sys',c.c_size_t),('shared',c.c_size_t),('luid',c.c_byte*8),('flags',c.c_uint)]
    ptr=c.c_void_p
    def call(obj,slot,*args):
        table=c.cast(obj,c.POINTER(c.POINTER(ptr))).contents
        return c.WINFUNCTYPE(c.c_long,ptr,*args)(table[slot])
    factory=ptr()
    iid=uuid.UUID('770aae78-f26f-4dba-a829-253c83d1b387').bytes_le
    try:
        if c.windll.dxgi.CreateDXGIFactory1(iid,c.byref(factory))==0:
            for i in range(16):
                a=ptr()
                if call(factory,12,c.c_uint,ptr)(factory,i,c.byref(a))!=0:break
                try:
                    d=Desc()
                    if call(a,10,ptr)(a,c.byref(d))==0 and not d.flags&2 and d.vram>=info['Vram']:
                        info.update(Gpu=d.name,Vram=d.vram)
                finally:call(a,2)(a)
    except (OSError,ValueError):pass
    finally:
        if factory:call(factory,2)(factory)
    return info

def metadata(path):
    with path.open('rb') as f:
        def num(fmt):return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))[0]
        def string():
            n=num('Q')
            if n>65536:raise ValueError('string')
            return f.read(n).decode('utf-8')
        def value(t):
            if t==8:return string()
            if t==9:
                elem,n=num('I'),num('Q')
                if elem==9 or n>1000000:raise ValueError('array')
                if elem==8:
                    for _ in range(n):
                        size=num('Q')
                        if size>16777216:raise ValueError('item')
                        f.seek(size,1)
                else:f.seek(struct.calcsize('<'+formats[elem])*n,1)
                return
            return num(formats[t])
        formats={0:'B',1:'b',2:'H',3:'h',4:'I',5:'i',6:'f',7:'?',10:'Q',11:'q',12:'d'}
        if f.read(4)!=b'GGUF' or num('I') not in (2,3) or num('Q')==0:raise ValueError('header')
        tags={}
        for _ in range(min(num('Q'),4096)):
            key=string()
            if key.startswith('tokenizer.') and 'general.architecture' in tags:break
            tags[key]=value(num('I'))
        if not tags.get('general.architecture') or tags.get('general.type','model')!='model':raise ValueError('type')
        return tags

class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self,*args):return None
local=build_opener(ProxyHandler({}),NoRedirect())
def get(url):
    u=urlsplit(url)
    if u.scheme!='http' or u.hostname not in ('127.0.0.1','localhost') or u.username or u.password or u.query or u.fragment:
        raise ValueError('local endpoints only')
    with local.open(url,timeout=1.1) as r:return json.loads(r.read(2*1024*1024))

def usable(name):
    return bool(name) and not re.search(r'embed|rerank|mmproj|(?:^|[-_/:])cloud(?:$|[-_:])',name,re.I)

def item(kind,model,name,size=0,address='',state='Доступна',candidate=True,stamp=''):
    return dict(Kind=kind,Model=model,Name=name,Bytes=int(size or 0),Address=address,
                State=state,Candidate=candidate,Stamp=str(stamp))

def server(kind,base):
    prefix=base[:-3] if base.endswith('/v1') else base
    rows=[]
    if kind==1:
        data=get(prefix+'/api/tags')['models']
        try:running={m.get('name') for m in get(prefix+'/api/ps')['models']}
        except Exception:running=set()
        for m in data:
            key=m.get('name') or m.get('model')
            if not usable(key) or m.get('remote_host') or m.get('remote_model'):continue
            rows.append(item(1,key,key,m.get('size'),base,'Загружена' if key in running else 'Установлена',stamp=m.get('digest','')))
    elif kind==2:
        try:data=get(prefix+'/api/v1/models')['models']
        except Exception:return compatible(kind,base)
        for m in data:
            key=m.get('key')
            if m.get('type')!='llm' or not usable(key):continue
            loaded=m.get('loaded_instances') or []
            rows.append(item(2,key,m.get('display_name') or key,m.get('size_bytes'),base,'Загружена' if loaded else 'Установлена'))
    else:return compatible(kind,base)
    return rows

def compatible(kind,base):
    return [item(kind,m['id'],m['id'],0,base) for m in get(base+'/models')['data'] if usable(m.get('id'))]

def offline(kind,base):
    rows=[]
    if kind==1:
        manifests=Path(os.environ.get('OLLAMA_MODELS') or HOME/'.ollama/models')/'manifests'
        if manifests.is_dir():
            for f in manifests.glob('*/*/*/*'):
                try:
                    if f.stat().st_size>1048576:continue
                    doc=json.loads(f.read_bytes())
                    name=f.parent.name+':'+f.name
                    if f.parent.parent.name!='library':name=f.parent.parent.name+'/'+name
                    if usable(name) and not doc.get('remote_host'):
                        rows.append(item(1,name,name,sum(x['size'] for x in doc['layers']),base,'Запустите Ollama',False))
                except Exception:continue
    elif kind==2:
        cli=HOME/'.lmstudio/bin/lms.exe'
        if cli.is_file():
            try:
                raw=subprocess.check_output([str(cli),'ls','--llm','--json'],stdin=subprocess.DEVNULL,
                    stderr=subprocess.DEVNULL,timeout=4,creationflags=0x08000000)
                for m in json.loads(raw):
                    key=m.get('modelKey') or m.get('path') or m.get('key')
                    if usable(key):rows.append(item(2,key,m.get('displayName') or key,m.get('sizeBytes'),base,'Запустите сервер LM Studio',False))
            except Exception:pass
        if not rows:
            for folder in (HOME/'.lmstudio/models',HOME/'.cache/lm-studio/models'):
                for path in folder.glob('*/*/*.gguf'):
                    if usable(path.stem):rows.append(item(2,path.stem,path.stem,path.stat().st_size,base,'Запустите сервер LM Studio',False))
    return rows

def model_files(folder,notes):
    # Bound scans of large user-selected folders. Never follow reparse points.
    pending=[(folder,0)]
    remaining=30000
    while pending:
        parent,depth=pending.pop()
        try:
            with os.scandir(parent) as entries:
                for entry in entries:
                    remaining-=1
                    if remaining<0:
                        notes.append('Слишком много файлов. Выберите папку ближе к модели: '+str(folder))
                        return
                    try:
                        if getattr(entry.stat(follow_symlinks=False),'st_file_attributes',0)&0x400 or entry.is_symlink():continue
                        if entry.is_dir(follow_symlinks=False):
                            if depth<6 and entry.name.lower() not in ('.git','node_modules','.venv'):
                                pending.append((Path(entry.path),depth+1))
                        elif entry.name.lower().endswith('.gguf') and entry.is_file(follow_symlinks=False):
                            yield Path(entry.path)
                    except OSError:continue
        except OSError:notes.append('Нет доступа: '+str(parent))

def model_name(file,tags):
    if tags['general.architecture']=='muse-glimmer':
        parts=re.split(r'-(?=RCO-|[IQ]Q?\d)',file.stem,maxsplit=1,flags=re.I)
        if len(parts)==2:
            variant=re.sub('_RCO$','',parts[1],flags=re.I).replace('-',' ')
            return parts[0].replace('-',' ')+' · '+variant
    return tags.get('general.name') or file.stem

def scan(request, notify=None):
    report=hardware()
    report.update(Models=[],Notices=[])
    rows=report['Models'];notes=report['Notices']
    endpoints={(1,'http://127.0.0.1:11434/v1'),(2,'http://127.0.0.1:1234/v1'),(5,'http://127.0.0.1:8080/v1'),(5,'http://127.0.0.1:1337/v1')}
    for entry in request.get('Endpoints') or []:
        if entry['Kind'] in (1,2,5) and entry.get('Address'):endpoints.add((entry['Kind'],entry['Address']))
    with ThreadPoolExecutor(max_workers=5) as pool:
        jobs={pair:pool.submit(server,*pair) for pair in sorted(endpoints)}
        seen=set()
        can_run=any((ROOT/'packs'/d/'llama-server.exe').is_file() for d in ('ai','llama'))
        folders=[ROOT/'packs/ai']+[Path(p) for p in request.get('Folders') or []]
        for env in ('APPDATA','LOCALAPPDATA'):
            if not os.environ.get(env):continue
            for app in ('Atomic Chat','AtomicChat'):
                base=Path(os.environ[env])/app
                folders.extend(f for f in (base/'data/llamacpp/models',base/'models') if f.is_dir())
        def add(model):
            rows.append(model)
            if notify and model['Candidate']:notify(model)
        for folder in dict.fromkeys(folders):
            if not folder.is_dir():
                if folder!=ROOT/'packs/ai':notes.append('Папка недоступна: '+str(folder))
                continue
            for file in sorted(model_files(folder,notes)):
                if file in seen or not usable(file.stem):continue
                seen.add(file)
                try:
                    tags=metadata(file)
                    name=model_name(file,tags)
                    if not usable(str(name)) or 'bert' in tags['general.architecture']:continue
                    stat=file.stat()
                    add(item(3,str(file),str(name)[:160],stat.st_size,'','Установлена' if can_run else 'Нужен llama.cpp',can_run,stat.st_mtime_ns))
                except Exception:notes.append('Не удалось прочитать GGUF: '+file.name)
        for (kind,base),job in jobs.items():
            try:
                for model in job.result():add(model)
            except Exception as exc:
                if getattr(exc,'code',0) in (401,403):notes.append('Нужен ключ: '+base)
                if base in ('http://127.0.0.1:11434/v1','http://127.0.0.1:1234/v1'):
                    try:rows.extend(offline(kind,base))
                    except OSError:pass
    return report

if __name__=='__main__':
    request=json.loads(sys.stdin.buffer.readline().decode('utf-8-sig'))
    def emit(model):print('+'+json.dumps(model,ensure_ascii=True),flush=True)
    print(json.dumps(scan(request,emit if request.get('Stream') else None),ensure_ascii=True))
