import json
from pathlib import Path
from compare import load


def report(home, state):
    data = {
        "profile": load(home / "profile.json"),
        "state": {k: v for k, v in state.items() if k != "versions"},
        "versions": {},
    }
    for key, item in state["versions"].items():
        path = home / key
        data["versions"][key] = dict(
            decision=item["decision"],
            score=item["score"],
            base=item["base"],
            plan=load(path / "changes.json"),
            metrics=load(path / "metrics.json"),
            review=load(path / "review.json"),
            recovery=load(path / "recovery.json")
            if (path / "recovery.json").exists()
            else None,
            movement=load(path / "movement.json")
            if (path / "movement.json").exists()
            else None,
            images=[p.name for p in sorted((path / "comparisons").glob("*.png"))],
            shots=load(path / "cameras.json"),
            modes=sorted(
                {
                    p.split("_+00_", 1)[1][:-4]
                    for p in item["files"]
                    if p.startswith("renders/+000_+00_")
                }
            ),
        )
    data["details"] = [p.name for p in home.glob("*_detail.png")]
    html = (Path(__file__).parent.parent / "templates" / "report.html").read_text(
        encoding="utf8"
    )
    (home / "report.html").write_text(
        html.replace(
            "__DATA__", json.dumps(data, ensure_ascii=False).replace("<", "\\u003c")
        ),
        encoding="utf8",
    )
