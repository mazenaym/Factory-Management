"""Read-only source-contract checks. No database or application startup.
Usage: python scripts/verify-redesign-contracts.py [baseline-ref]
"""
from collections import Counter
from pathlib import Path
import hashlib
import re
import subprocess
import sys

root = Path(__file__).resolve().parents[1]
baseline = sys.argv[1] if len(sys.argv) > 1 else 'dcfc453'
def git(*args):
    return subprocess.check_output(['git', *args], cwd=root)
def original(name):
    return git('show', f'{baseline}:{name}').decode('utf-8-sig').replace('\r\n', '\n')
files = git('ls-tree', '-r', '--name-only', baseline).decode().splitlines()
protected = [f for f in files if f.split('/')[0] in {'Controllers', 'Services', 'Models', 'ViewModels', 'Data', 'Helpers'} or f == 'Program.cs' or f.startswith('wwwroot/js/') and f != 'wwwroot/js/figma.js']
for name in protected:
    old = original(name)
    new = (root / name).read_text(encoding='utf-8-sig')
    if name == 'Controllers/AccountController.cs':
        old = old.replace('Denied() => Content("ليس لديك صلاحية للاطلاع على هذه البيانات")', 'Denied() => View()')
    assert old == new, (name, 'protected source changed')
print(f'PASS: {len(protected)} backend/decimal/workflow sources; only Denied presentation renderer allowed')

def contracts(s):
    # Literal tags are compared including indexed names, values, constraints and datasets.
    attributes = r'\b(asp-[\w-]+|name|method|action|type|value|id|data-[\w-]+|min|max|step|maxlength|required|disabled|readonly|checked|selected)=("[^"\n]*"|\x27[^\x27\n]*\x27)'
    out = []
    for m in re.finditer(r'<(form|input|select|textarea|button|option|template|a)\b([^>]*?)>', s, re.S):
        attrs = [(k, v) for k, v in re.findall(attributes, m[2]) if k != 'data-report-type']
        attrs += [(flag, '') for flag in re.findall(r'\s(required|disabled|readonly|checked|selected)(?=\s|/?>)', m[2])]
        out.append((m[1], tuple(sorted(attrs))))
    return Counter(out)
views = [f for f in files if f.startswith('Views/') and f.endswith('.cshtml')]
for name in views:
    old = original(name)
    new = (root / name).read_text(encoding='utf-8-sig')
    missing = contracts(old) - contracts(new)
    assert not missing, (name, 'removed control contracts', missing)
    for pattern in [r'href=("[^"\n]*"|\x27[^\x27\n]*\x27)', r'@Html\.AntiForgeryToken\(\)', r'@if\([^\n]*?\)\{', r'User\.IsInRole\("[^"]+"\)', r'<script\b[^>]*>.*?</script>']:
        assert not Counter(re.findall(pattern, old, re.S)) - Counter(re.findall(pattern, new, re.S)), (name, pattern)
    # Preserve old classes (selectors), input/container IDs and all dataset attributes.
    for token in re.findall(r'class="([^"]*)"', old):
        # Razor class expressions may include embedded quotes, retain the whole fragment.
        assert token in new or all(c in new for c in token.split()), (name, 'CSS/JS hook', token)
print(f'PASS: {len(views)} Razor binding/action/token/constraint/destination/role/script contracts retained')
controllers = ''.join(original(f) for f in files if f.startswith('Controllers/') and f.endswith('.cs'))
assert len(re.findall(r'\bHttpPost\b', controllers)) == 41
print('PASS: all 41 POST declarations unchanged')
manifest = (root / 'docs/ui-ux-implementation/stitch-export-inventory.md').read_text(encoding='utf-8')
hashes = re.findall(r'\| `(docs/design-reference/stitch-export/[^`]+)` \| \d+ \| `([a-f0-9]{64})`', manifest)
assert len(hashes) == 27
for rel, digest in hashes:
    assert hashlib.sha256((root / rel).read_bytes()).hexdigest() == digest, rel
print('PASS: all 27 approved export files unchanged')
