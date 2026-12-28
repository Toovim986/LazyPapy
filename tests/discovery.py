"""Run with python -B tests/discovery.py from project root."""
from pathlib import Path
import runpy, tempfile, struct
from unittest.mock import patch

scan=runpy.run_path(str(Path('Source/discover.py')))['scan']
def string(s):
    return struct.pack('<Q',len(s))+s
header=b'GGUF'+struct.pack('<IQQ',3,1,1)+string(b'general.architecture')+struct.pack('<I',8)+string(b'muse-glimmer')
with tempfile.TemporaryDirectory() as folder:
    root=Path(folder)
    nested=root/'models'/'Модели 1.5'
    nested.mkdir(parents=True)
    (nested/'Muse-Glimmer-IQ3_S.gguf').write_bytes(header)
    (nested/'Muse-Glimmer-RCO-10650M-IQ3_S_RCO.gguf').write_bytes(header)
    (nested/'broken.gguf').write_bytes(b'bad')
    (nested/'mmproj.gguf').write_bytes(header)
    def server(kind,base):
        if base=='http://127.0.0.1:1337/v1':
            return [dict(Name='atomic')]
        return []
    with patch.dict(scan.__globals__,ROOT=root,hardware=dict,server=server),patch.dict('os.environ',APPDATA=folder,LOCALAPPDATA=folder):
        report=scan(dict(Folders=[folder,str(nested)]))
        assert sorted(row['Name'] for row in report['Models'])==['Muse Glimmer · IQ3_S','Muse Glimmer · RCO 10650M IQ3_S','atomic'],report
        assert len(report['Notices'])==1 and 'broken.gguf' in report['Notices'][0]
print('OK: nested folders, unicode, duplicates, variants, invalid GGUF, projector, local endpoint')

