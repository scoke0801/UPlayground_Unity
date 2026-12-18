"""메시나 연출이 변경되면 새 폴더에서 영상 프레임을 렌더링한다."""
from pathlib import Path
import hashlib
def folder(name):
    assert name in ('Orbit','Expression')
    h=hashlib.sha256()
    for p in [Path('ArtSource/Hanbok/FaceLab/Dew/Maehwa.blend')]+[Path(__file__).with_name(n) for n in ('dew_motion.py','dew_studio.py','dew_portraits.py')]:
        h.update(p.read_bytes())
    target=Path('output/dew')/('frames_'+h.hexdigest()[:12])/name
    target.mkdir(exist_ok=True,parents=True)
    return target.resolve()
