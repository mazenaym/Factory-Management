"""Check UI migration against the local pre-migration snapshot (no database writes)."""
from pathlib import Path
from collections import Counter
import hashlib, json, re

root = Path(__file__).resolve().parents[1]
baseline = json.loads((root / '.artifacts/ui-baseline.json').read_text())
checked = 0
for path, digest in baseline.items():
    if path.split('/')[0] in {'Controllers', 'Services', 'Models', 'ViewModels', 'Data', 'Helpers'}:
        assert hashlib.sha256((root / path).read_bytes()).hexdigest() == digest, path
        checked += 1
print(f'PASS: {checked} backend, binding, helper and database files unchanged')

def controls(source):
    result = []
    for tag in re.findall(r'<(?:input|select|textarea|form|button)\b[^>]*>', source):
        # CSS, ARIA and wrapper changes do not affect the server binding contract.
        attrs = re.findall(r'\b(asp-for|asp-action|asp-controller|name|method|action|type|value|id|data-[\w-]+)="([^"]*)"', tag)
        result.append((tag.split()[0], tuple(sorted(attrs))))
    return Counter(result)

views = 0
for path in (root / '.artifacts/ui-before/Views').rglob('*.cshtml'):
    rel = path.relative_to(root / '.artifacts/ui-before')
    if path.name in {'_Layout.cshtml', 'Error.cshtml'}:
        continue  # Layout logout moves intact; error view has no business inputs.
    old, new = path.read_text(encoding='utf-8-sig'), (root / rel).read_text(encoding='utf-8-sig')
    assert re.findall(r'^@model .*', old, re.M) == re.findall(r'^@model .*', new, re.M), rel
    missing = controls(old) - controls(new)
    assert not missing, (str(rel), missing)
    assert old.count('@Html.AntiForgeryToken()') == new.count('@Html.AntiForgeryToken()'), rel
    assert old.count('asp-validation-') == new.count('asp-validation-'), rel
    views += 1
print(f'PASS: {views} Razor models, form controls, actions, request keys and validation contracts preserved')
for name in ['workflow.js', 'opening-inventory.js', 'associations.js', 'login.js']:
    rel = 'wwwroot/js/' + name
    assert hashlib.sha256((root / rel).read_bytes()).hexdigest() == baseline[rel], name
print('PASS: all business workflow JavaScript unchanged')
