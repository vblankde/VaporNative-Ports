"""Extract complete production bodies for focused gameplay-work regressions.

Only namespace/imports/type access are adapted. Engine behavior is modeled in
GameplayPerformanceFixture.cs; these counters are not native latency or FPS.
"""
import argparse
import hashlib
import json
from pathlib import Path
from generate_ss_shell_fixture import member


def generate(root, output):
    bodies = []
    identity = []
    def record(path, label, text):
        source = root / path
        identity.append(dict(source=path, member=label,
            source_sha256=hashlib.sha256(source.read_bytes()).hexdigest(),
            selected_utf8_lf_sha256=hashlib.sha256(text.encode()).hexdigest(),
            body_unchanged=True))
        bodies.append(text)
    path = 'ShermaDual/hollow-knight/src/dualscreen/HKDualScreen.cs'
    record(path, 'RouteHealParticles', member((root / path).read_text(encoding='utf-8'), 'RouteHealParticles'))
    path = 'ShermaDual/hollow-knight/src/dualscreen/HKDualScreen.Util.cs'
    util = (root / path).read_text(encoding='utf-8')
    for name in ('SetLayerRecursive', 'RouteToLayer', 'RestoreRoutedLayers'):
        record(path, name, member(util, name))
    output.mkdir(parents=True, exist_ok=False)
    generated = 'using System;\nusing System.Collections.Generic;\nusing UnityEngine;\npartial class HKDualScreen {\n' + '\n'.join(bodies) + '\n}\n'
    (output / 'Production.cs').write_text(generated, encoding='utf-8')
    (output / 'source-manifest.json').write_text(json.dumps(dict(
        source_root=str(root), selected=identity,
        generated_sha256=hashlib.sha256(generated.encode()).hexdigest(),
        limits='Exact selected bodies with modeled engine boundaries; no native timing, rendering or FPS proof.'), indent=2), encoding='utf-8')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('output', type=Path)
    parser.add_argument('--source-root', type=Path, default=Path(__file__).resolve().parents[1])
    args = parser.parse_args()
    generate(args.source_root, args.output)
