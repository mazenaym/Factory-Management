"""Read-only preservation check against the Git baseline for Task 01.
Usage: python scripts/verify-foundation-contracts.py [baseline-ref]
"""
from collections import Counter
from pathlib import Path
import hashlib
import re
import subprocess
import sys

root = Path(__file__).resolve().parents[1]
baseline = sys.argv[1] if len(sys.argv) > 1 else "HEAD"

def git(*args):
    return subprocess.check_output(["git", *args], cwd=root)

files = git("ls-tree", "-r", "--name-only", baseline).decode().splitlines()
editable = {"Views/Shared/_Layout.cshtml", "Views/Shared/_Sidebar.cshtml", "Views/More/Index.cshtml", "wwwroot/js/figma.js"}
protected_roots = {"Controllers", "Services", "Models", "ViewModels", "Data", "Helpers"}
protected = [f for f in files if f.split('/')[0] in protected_roots or f == "Program.cs"
             or (f.startswith(("Views/", "wwwroot/")) and f not in editable)]
for name in protected:
    # Git's clean filters account for this Windows checkout's CRLF conversion.
    actual = git("hash-object", "--path", name, name).strip()
    expected = git("rev-parse", f"{baseline}:{name}").strip()
    assert actual == expected, name
print(f"PASS: {len(protected)} backend, business-view, assets and workflow files unchanged from {baseline}")

def controls(source):
    result = []
    for tag in re.findall(r'<(?:form|input|select|textarea|button)\b[^>]*>', source):
        attrs = re.findall(r'\b(asp-for|asp-action|asp-controller|asp-route-[\w-]+|name|method|action|type|value|id|data-[\w-]+|min|max|step|maxlength)="([^"]*)"', tag)
        result.append((tag.split()[0], tuple(sorted(attrs))))
    return Counter(result)

for name in sorted(f for f in editable if f.endswith('.cshtml')):
    old = git("show", f"{baseline}:{name}").decode('utf-8-sig')
    new = (root / name).read_text(encoding='utf-8-sig')
    assert controls(old) == controls(new), (name, "form/control contract")
    assert not Counter(re.findall(r'href="([^"]*)"', old)) - Counter(re.findall(r'href="([^"]*)"', new)), (name, "destination removed")
    assert old.count('asp-validation-') == new.count('asp-validation-'), name
    assert old.count('@Html.AntiForgeryToken()') == new.count('@Html.AntiForgeryToken()'), name
    for condition in ['User.IsInRole("Admin") || User.IsInRole("Owner")', 'User.Identity?.IsAuthenticated == true']:
        if condition in old:
            assert old.count(condition) == new.count(condition), (name, "role/auth predicate")
print("PASS: edited Razor form/Logout POST, constraints, destination and auth predicates preserved")

css = (root / 'wwwroot/css/ledger.css').read_text()
assert not re.search(r'(?<!ledger-)--(?:bg|blue|green|surface|text|navy|line|muted)\s*:', css)
assert ':root' not in css
assert "max-width: 1023px" in (root / 'wwwroot/js/figma.js').read_text()
assert 'max-width:1023px' in css
print("PASS: private token namespace and CSS/JS drawer threshold agree")

manifest = (root / 'docs/ui-ux-implementation/stitch-export-inventory.md').read_text(encoding='utf-8')
count = 0
for rel, digest in re.findall(r'\| `(docs/design-reference/stitch-export/[^`]+)` \| \d+ \| `([a-f0-9]{64})`', manifest):
    assert hashlib.sha256((root / rel).read_bytes()).hexdigest() == digest, rel
    count += 1
assert count == 27
print("PASS: all 27 original Stitch export hashes preserved")
