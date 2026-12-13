"""Unity를 열기 전 Blender --background --factory-startup --python으로 누락된 호수 모델을 복원한다."""
from pathlib import Path
import runpy
import shutil


def restore():
    source = Path(__file__).resolve().parent
    target = source.parents[2] / "Assets/WorldBuilder/LakeIslandArt"
    groups = {
        "author.py": ("CaveRidge", "NetRack", "SluiceWheel"),
        "canal.py": ("CanalSteps", "CanalRevetment", "ShoalStones"),
        "chamber.py": ("CaveChamber",),
        "lantern.py": ("CaveLantern",),
    }
    for script, names in groups.items():
        missing = []
        for name in names:
            model = target / (name + ".fbx")
            meta = target / (name + ".fbx.meta")
            original_meta = source / "ImportSettings" / (meta.name + ".txt")
            if meta.exists():
                def guid(path):
                    return next(line for line in path.read_text(encoding="utf-8-sig").splitlines()
                                if line.startswith("guid:"))
                if guid(meta) != guid(original_meta):
                    raise RuntimeError(f"기존 모델 GUID를 확인하세요: {meta}")
            if not model.exists():
                missing.append(name)
        if any(not (source / "Export" / (name + ".fbx")).exists() for name in missing):
            runpy.run_path(str(source / script))["run"]()
            if script == "author.py":
                ridge = runpy.run_path(str(source / "rebuild_ridge.py"))
                ridge["run"]()
                ridge["promote"]()
        for name in names:
            model = target / (name + ".fbx")
            meta = target / (name + ".fbx.meta")
            if not meta.exists():
                shutil.copyfile(source / "ImportSettings" / (meta.name + ".txt"), meta)
            if not model.exists():
                shutil.copyfile(source / "Export" / model.name, model)


if __name__ == "__main__":
    restore()
