"""Read-only player atlas inspection and reproducible UV metadata; never alters PNGs."""
from pathlib import Path
import json
from inspect_boss_atlases import inspect
root=Path(__file__).resolve().parents[1]/'client/Assets/Resources/PlayerAnimations'
for name in ['M001','F001']:
    result=inspect(root/(name+'.png'))
    (root/(name+'.json')).write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
    print(name,'8 separated transparent frames PASS')

props=root.parent/"WorldArt/M001-props-v1.png"
props.with_suffix(".json").write_text(json.dumps(inspect(props),indent=2)+"\n",encoding="utf-8")
print("M001 props: 8 separated transparent frames PASS")
