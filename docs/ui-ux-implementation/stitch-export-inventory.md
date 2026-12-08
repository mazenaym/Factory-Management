# Stitch export inventory

2026-10-10, Africa/Cairo. Static inventory of every file and directory under `E:/Projects/inventory/docs/design-reference/stitch-export`. No application files changed. The requested top-level `design-reference/stitch-export/` is absent; actual path is under `docs/`.

## Counts and classification

- 13 HTML/PNG screen pairs: seven distinct audited page families, six desktop compositions and seven mobile-style compositions (five narrow and two exported at1600px).
- 14 immediate directories: `_1`–`_12`, `b00_dashboard`, `industrial_ledger`; 27 files total (13 HTML,13 PNG,1 Markdown). No additional nested design directories/files found.
- Six desktop/mobile workflow pairs plus one dashboard composition. These are workflow duplicates/variants, not additional endpoints. No byte-identical HTML or PNG files were found by SHA-256 comparison.
- No separate empty/error/blocked/completed artboards, tablet frame set, desktop dashboard composition, full component gallery, dark theme frame or print frame was found. Hidden dialogs/disclosures and demo feedback within HTML are not additional exported screens.

## Technologies and assets

Standalone Arabic RTL HTML documents, inline CSS/style blocks, inline Tailwind configuration and plain browser JavaScript. All13 use unversioned `https://cdn.tailwindcss.com`, Google Fonts Cairo and Material Symbols Outlined; repeated font/icon links occur within individual files. No exported Razor, React/Vue components, TS/TSX, package.json/build pipeline, compiled local CSS, external local JS or locally bundled font/icon/image assets were found. PNGs are reference screenshots, not implementation assets.

`_6/code.html` alone includes a remote `lh3.googleusercontent.com/aida-public/...` manufacturing image (also used as decorative imagery). It is not locally packaged and its reuse/offline availability is unverified. No remote resource was executed or downloaded during this audit. Existing local Cairo/Bootstrap/icons are the safer compatibility baseline for a future approved adapter.

Inline scripts/events include disclosure toggles, checkbox drawer state, partial invoice row amount calculation (`_3`), number-input selection (`_4`), attendance all-present/partial panels (`_7/_8`), and simulated reversal alert/redirect/toast (`_11/_12`). No real export API/persistence implementation exists. Only source analysis and exported PNG visual review were performed; browser execution was not performed.

## Every directory and screen pair

| Directory | Audit family | Composition | PNG dimensions | HTML bytes | PNG bytes |
|---|---|---|---|---:|---:|
| `_1` | S36 | Desktop | 1600×1339 | 46714 | 477120 |
| `_10` | S50 / P07 | Narrow mobile | 462×1600 | 26366 | 196424 |
| `_11` | S26 Expense | Desktop | 1541×1600 | 27664 | 343275 |
| `_12` | S26 Expense | Narrow mobile | 499×1600 | 19642 | 228093 |
| `_2` | S36 | Mobile composition, wide export | 1600×2297 | 31778 | 289030 |
| `_3` | S47 | Desktop | 1600×1280 | 35145 | 289439 |
| `_4` | S47 | Narrow mobile | 409×1600 | 30658 | 152613 |
| `_5` | S42 | Desktop | 1414×1600 | 41303 | 497118 |
| `_6` | S42 | Narrow mobile | 302×1600 | 33802 | 199006 |
| `_7` | S14 | Desktop | 1600×1430 | 46005 | 377683 |
| `_8` | S14 | Narrow mobile | 328×1600 | 39448 | 135035 |
| `_9` | S50 / P07 | Desktop | 1312×1600 | 45033 | 428688 |
| `b00_dashboard` | S27 | Mobile composition, wide export | 1600×2967 | 46562 | 449991 |
| `industrial_ledger` | Shared candidate system, no page | `DESIGN.md` only; no screen export | — | — | — |

PNG dimensions are decoded image metadata, not proven viewport dimensions. Wide `_2` and dashboard retain mobile drawer/bottom-nav/stacked anatomy; their1600px PNGs must not be counted as independent desktop variants. All pairs were reviewed in a contact sheet; fine-grained controls and hidden states were assessed from HTML. No pixel-perfect runtime claim is made.

## Exact file manifest and duplicate check

| File | Bytes | SHA-256 |
|---|---:|---|
| `docs/design-reference/stitch-export/_1/code.html` | 46714 | `f8f0808870123e598d205a18a0c044187efc2dd46ae7f2d4d323c633aa098837` |
| `docs/design-reference/stitch-export/_1/screen.png` | 477120 | `8f7f943039900ad6d0a5823173a8c9fd5f620141fb40ee2aa80a0d79a21937c5` |
| `docs/design-reference/stitch-export/_10/code.html` | 26366 | `7f892544ec6a3c88f7e9fbf5feb16a3945e9c5a265363888944924ae94406f13` |
| `docs/design-reference/stitch-export/_10/screen.png` | 196424 | `8ddcd2164e534c6b5f0519f7489cbbaa4582caee80562c8038e183649d569fbe` |
| `docs/design-reference/stitch-export/_11/code.html` | 27664 | `f3f47ffde90b2ddd576870b89921ed9c522b57bc701da5eb75c0fabd57eefd86` |
| `docs/design-reference/stitch-export/_11/screen.png` | 343275 | `22a9218c92c79e35b00638fe56465b4e3af92ea932184a028fc1859c9281af45` |
| `docs/design-reference/stitch-export/_12/code.html` | 19642 | `91d7907155402877364fe45ae89cabead1dd0ac506d3edc81d441854978b6c35` |
| `docs/design-reference/stitch-export/_12/screen.png` | 228093 | `52e9ccc64da768df6f2fbe421cfd15a1497009c37de5783457bd47d09eb5a0a7` |
| `docs/design-reference/stitch-export/_2/code.html` | 31778 | `4583cc36b944663d6fa7326224ab3fd09e807ec584b1ea4d61dd9f6dc1e500ea` |
| `docs/design-reference/stitch-export/_2/screen.png` | 289030 | `9d446bc10e1225236eb0298b62f46de060bfe4cee03b63dd193fc11c57cea979` |
| `docs/design-reference/stitch-export/_3/code.html` | 35145 | `cb64b8025591dc60f7c62ebc6e8d80caa900f06d67a91eaa7a2f8cf2efb01a22` |
| `docs/design-reference/stitch-export/_3/screen.png` | 289439 | `4b54b783eb01487d1ca56ac623d047ed7613e0e52ea33b5ff895561d4dde18b8` |
| `docs/design-reference/stitch-export/_4/code.html` | 30658 | `7c3b7bfa4c8587b9db838bcbbedf890220d03dc3d7c7f5f231e59301add23c8d` |
| `docs/design-reference/stitch-export/_4/screen.png` | 152613 | `c424fe9311be87523415f3f8f51ac2323526f1167080d1a41e8791ef24966c4b` |
| `docs/design-reference/stitch-export/_5/code.html` | 41303 | `19fecc93b502b0a8d4d9c8af387265606f3588fe0cdc8b632a796709b1047151` |
| `docs/design-reference/stitch-export/_5/screen.png` | 497118 | `04d6a630968276e5b9079a50f542587bab02d358b3bd96520daaf96a2cd102ae` |
| `docs/design-reference/stitch-export/_6/code.html` | 33802 | `6bd19f5df9b9b61b0394aa61e0a9a50108ba77c42507e2eae5ba2df779f9f3f6` |
| `docs/design-reference/stitch-export/_6/screen.png` | 199006 | `5031d89f80a4c5c5d85710fead4ac6bd41b6c991514397e00cf497903027267d` |
| `docs/design-reference/stitch-export/_7/code.html` | 46005 | `092510d0e8053ce3d0c091801b9658d0db5fd4ae70081de63b5d078bd09a91a7` |
| `docs/design-reference/stitch-export/_7/screen.png` | 377683 | `40c95ab06a942224d7feda2dcc1c70fea2486ace8ce6ce16d2f78600bb3fb78b` |
| `docs/design-reference/stitch-export/_8/code.html` | 39448 | `1c6000a201650e6ecacc5b54325f21a8ae3908ca40efbfa177126b4d0da0a780` |
| `docs/design-reference/stitch-export/_8/screen.png` | 135035 | `ef05a3f79f9a2b3771f2f9cd1540f346aa21a8a608667f93032d8f92cbe02b2a` |
| `docs/design-reference/stitch-export/_9/code.html` | 45033 | `098f845d84d8b9765b081526afaa889f7b3e497a726a62eb3f27f185b2e6c2c5` |
| `docs/design-reference/stitch-export/_9/screen.png` | 428688 | `822374e1bb13a5e2b5e68e2a43bb6dd191984cb7a1557eda218bd240abe2a919` |
| `docs/design-reference/stitch-export/b00_dashboard/code.html` | 46562 | `381ded5c9912130bacccd08eea5cbaa7811f3a91ec144cf7c5a4af32a6d54788` |
| `docs/design-reference/stitch-export/b00_dashboard/screen.png` | 449991 | `d4b0355dacba87652013ffddc30325195a7fb582a472a4367b773b24c9387f1e` |
| `docs/design-reference/stitch-export/industrial_ledger/DESIGN.md` | 11495 | `88040452d02122c341fd7161a9d6a8283847d02b5c86e1bbb6b0aaaa451654be` |

## Export-by-export structural evidence

The following control inventory records export attributes with styling removed. Absent names/methods/IDs are substantive: this is not the application payload. Defaults such as omitted form method GET are browser behavior, not an approved contract. Links are decoded HTML attribute values; hardcoded IDs remain fixtures.

### _1 — S36

Files: `docs/design-reference/stitch-export/_1/code.html`, `docs/design-reference/stitch-export/_1/screen.png`.

Technology: 1 inline style block(s), 2 script element(s), responsive utility prefixes: xl. No custom theme.screens found.

Export forms and inputs:

```text
form {'action': '/Operations', 'method': 'GET'}
input {'name': 'q', 'placeholder': 'ابحث بالمورد، نوع الصنف الخام، أو رقم الدفعة (LOT-...)', 'type': 'text'}
```

Destinations (unique):

- `#`
- `/Inventory`
- `/Inventory/Details/LOT-2026-001`
- `/Inventory/Details/LOT-2026-008`
- `/Inventory/Details/LOT-2026-009`
- `/Operations`
- `/Operations?batchId=LOT-2026-002`
- `/Operations?batchId=LOT-2026-003`
- `/Operations?batchId=LOT-2026-004`
- `/Operations?batchId=LOT-2026-005`
- `/Operations?batchId=LOT-2026-006`
- `/Operations?batchId=LOT-2026-007`
- `/Operations?page=2`
- `/Production`
- `/Production/Create?batchId=LOT-2026-001&operation=crushing`
- `/Production/Create?batchId=LOT-2026-001&operation=merge`
- `/Purchases/Create`
- `/Sorting`
- `/Sorting/Create?batchId=LOT-2026-001`

Inline interaction attributes:

```text
```

### _10 — S50 / P07

Files: `docs/design-reference/stitch-export/_10/code.html`, `docs/design-reference/stitch-export/_10/screen.png`.

Technology: 1 inline style block(s), 2 script element(s), responsive utility prefixes: none. No custom theme.screens found.

Export forms and inputs:

```text
form {'id': 'ledgerFilterForm', 'onsubmit': 'event.preventDefault();'}
select {'id': 'rep-type', 'name': 'type'}
input {'id': 'date-from', 'name': 'from', 'type': 'date', 'value': '2026-10-01'}
input {'id': 'date-to', 'name': 'to', 'type': 'date', 'value': '2026-10-09'}
select {'id': 'category', 'name': 'category'}
input {'id': 'q-search', 'name': 'q', 'placeholder': 'كلمة دلالية أو مرجع قيد...', 'type': 'search', 'value': 'سولار ومحروقات'}
input {'disabled': '', 'name': 'itemId', 'type': 'text', 'value': 'ITM-401 (معطل)'}
input {'disabled': '', 'name': 'partyId', 'type': 'text', 'value': 'PRT-098 (معطل)'}
input {'disabled': '', 'name': 'workerId', 'type': 'text', 'value': 'WRK-12 (معطل)'}
input {'disabled': '', 'name': 'status', 'type': 'text', 'value': 'مرحل فقط'}
```

Destinations (unique):

- `#`
- `/Expenses/Details/1042`
- `/Expenses/Details/1045`
- `/Expenses/Details/1049`
- `/Reports/Profitability`

Inline interaction attributes:

```text
onsubmit event.preventDefault();
onclick window.print()
onclick document.getElementById('inactive-filters').classList.toggle('hidden'); document.getElementById('disclosure-icon').classList.toggle('rotate-180');
onclick document.getElementById('evidence-1').classList.toggle('hidden'); document.getElementById('ev-icon-1').classList.toggle('rotate-180');
onclick document.getElementById('evidence-2').classList.toggle('hidden'); document.getElementById('ev-icon-2').classList.toggle('rotate-180');
```

### _11 — S26 Expense

Files: `docs/design-reference/stitch-export/_11/code.html`, `docs/design-reference/stitch-export/_11/screen.png`.

Technology: 1 inline style block(s), 3 script element(s), responsive utility prefixes: md, sm. No custom theme.screens found.

Export forms and inputs:

```text
input {'placeholder': 'بحث برقم القيد، المادة، أو أمر الشغل...', 'type': 'search'}
form {'onsubmit': "event.preventDefault(); document.getElementById('confirmation-modal').classList.remove('hidden');"}
input {'id': 'reversal-date', 'max': '2026-10-09', 'min': '2026-10-03', 'name': 'reversalDate', 'required': '', 'type': 'date', 'value': '2026-10-09'}
textarea {'id': 'reversal-reason', 'maxlength': '1000', 'name': 'reversalReason', 'required': '', 'rows': '3'}
```

Destinations (unique):

- `#`
- `/Expenses`

Inline interaction attributes:

```text
onsubmit event.preventDefault(); document.getElementById('confirmation-modal').classList.remove('hidden');
oninput document.getElementById('char-counter').innerText = this.value.length + ' / 1000 حرف'
onclick document.getElementById('confirmation-modal').classList.add('hidden');
onclick alert('تم ترحيل قيد العكس المالي بنجاح وإدراجه في سجل الحسابات.'); window.location.href='/Expenses';
```

### _12 — S26 Expense

Files: `docs/design-reference/stitch-export/_12/code.html`, `docs/design-reference/stitch-export/_12/screen.png`.

Technology: 2 inline style block(s), 3 script element(s), responsive utility prefixes: none. No custom theme.screens found.

Export forms and inputs:

```text
form {'id': 'reversalForm', 'onsubmit': 'event.preventDefault(); triggerReversalConfirm();'}
input {'id': 'reversalDate', 'max': '2026-10-09', 'min': '2026-10-03', 'name': 'reversalDate', 'required': '', 'type': 'date', 'value': '2026-10-09'}
textarea {'id': 'reversalReason', 'name': 'reversalReason', 'required': '', 'rows': '3'}
```

Destinations (unique):

- `#`

Inline interaction attributes:

```text
onsubmit event.preventDefault(); triggerReversalConfirm();
onclick document.getElementById('confirmationToast').classList.add('hidden')
```

### _2 — S36

Files: `docs/design-reference/stitch-export/_2/code.html`, `docs/design-reference/stitch-export/_2/screen.png`.

Technology: 2 inline style block(s), 2 script element(s), responsive utility prefixes: none. No custom theme.screens found.

Export forms and inputs:

```text
input {'id': 'drawer-toggle', 'type': 'checkbox'}
input {'placeholder': 'ابحث بالمورد أو الصنف أو الدفعة...', 'type': 'text'}
```

Destinations (unique):

- `#`
- `/Sorting/Create?batchId=LOT-2026-001`

Inline interaction attributes:

```text
```

### _3 — S47

Files: `docs/design-reference/stitch-export/_3/code.html`, `docs/design-reference/stitch-export/_3/screen.png`.

Technology: 1 inline style block(s), 3 script element(s), responsive utility prefixes: lg, md, sm. No custom theme.screens found.

Export forms and inputs:

```text
input {'id': 'purchase-date', 'type': 'date', 'value': '2026-10-09'}
input {'data-filter-select': 'SupplierId', 'placeholder': 'ابحث عن المورد...', 'type': 'text'}
select {'id': 'supplier-select'}
select {}
input {'step': '0.001', 'type': 'number', 'value': '500.000'}
input {'step': '0.0001', 'type': 'number', 'value': '8.2500'}
select {}
input {'step': '0.001', 'type': 'number', 'value': '125.000'}
input {'step': '0.0001', 'type': 'number', 'value': '12.4000'}
select {'id': 'payment-method'}
textarea {'id': 'invoice-notes', 'placeholder': 'أدخل أي ملاحظات فنية، تفريغ، أو أرقام بوالص...', 'rows': '3'}
input {'id': 'amount-paid', 'min': '0', 'step': '0.01', 'type': 'number', 'value': '2000.00'}
form {'onsubmit': "event.preventDefault(); document.getElementById('new-party-modal').classList.add('hidden');"}
input {'id': 'party-name', 'maxlength': '160', 'required': '', 'type': 'text', 'value': 'مؤسسة الأمانة لتجارة الخامات'}
input {'id': 'party-phone', 'maxlength': '50', 'type': 'tel', 'value': '01012345678'}
```

Destinations (unique):

- `#`

Inline interaction attributes:

```text
onclick document.getElementById('new-party-modal').classList.remove('hidden')
onclick document.getElementById('new-party-modal').classList.add('hidden')
onsubmit event.preventDefault(); document.getElementById('new-party-modal').classList.add('hidden');
onclick document.getElementById('new-party-modal').classList.add('hidden')
```

### _4 — S47

Files: `docs/design-reference/stitch-export/_4/code.html`, `docs/design-reference/stitch-export/_4/screen.png`.

Technology: 3 inline style block(s), 3 script element(s), responsive utility prefixes: none. No custom theme.screens found.

Export forms and inputs:

```text
input {'id': 'drawer-toggle', 'type': 'checkbox'}
input {'type': 'date', 'value': '2026-10-09'}
input {'placeholder': 'ابحث عن المورد...', 'type': 'text'}
select {}
select {}
input {'step': '0.001', 'type': 'number', 'value': '500.000'}
input {'step': '0.0001', 'type': 'number', 'value': '8.2500'}
select {}
input {'step': '0.001', 'type': 'number', 'value': '125.000'}
input {'step': '0.0001', 'type': 'number', 'value': '12.4000'}
input {'step': '0.01', 'type': 'number', 'value': '2000.00'}
input {'checked': '', 'name': 'pay-method', 'type': 'radio'}
input {'name': 'pay-method', 'type': 'radio'}
input {'name': 'pay-method', 'type': 'radio'}
textarea {'placeholder': 'اكتب رقم بوليصة الشحن، حالة الرطوبة أو الشوائب إن وجدت...', 'rows': '2'}
input {'placeholder': 'اسم الشركة أو التاجر', 'type': 'text'}
input {'placeholder': 'رقم الهاتف', 'type': 'tel'}
```

Destinations (unique):

- `#`
- `/Purchases`

Inline interaction attributes:

```text
onclick document.getElementById('new-supplier-modal').classList.remove('hidden')
onclick document.getElementById('item-row-1').classList.add('opacity-40')
onclick document.getElementById('item-row-2').classList.add('opacity-40')
onclick document.getElementById('new-supplier-modal').classList.add('hidden')
onclick document.getElementById('new-supplier-modal').classList.add('hidden')
onclick document.getElementById('new-supplier-modal').classList.add('hidden')
```

### _5 — S42

Files: `docs/design-reference/stitch-export/_5/code.html`, `docs/design-reference/stitch-export/_5/screen.png`.

Technology: 1 inline style block(s), 3 script element(s), responsive utility prefixes: lg, md. No custom theme.screens found.

Export forms and inputs:

```text
input {'id': 'operation-date', 'type': 'date', 'value': '2026-10-09'}
select {'id': 'production-stage'}
input {'id': 'input-weight', 'step': '0.001', 'type': 'number', 'value': '1000.000'}
select {'id': 'good-output-sku'}
input {'id': 'output-weight', 'step': '0.001', 'type': 'number', 'value': '920.000'}
select {}
input {'id': 'scrap-weight', 'step': '0.001', 'type': 'number', 'value': '50.000'}
input {'id': 'waste-kg', 'step': '0.001', 'type': 'number', 'value': '30.000'}
input {'id': 'waste-reason', 'type': 'text', 'value': 'شوائب مستبعدة وتبخر رطوبة أثناء الصهر'}
input {'id': 'other-direct-cost', 'step': '0.01', 'type': 'number', 'value': '100.00'}
textarea {'id': 'operation-notes', 'rows': '2'}
```

Destinations (unique):

- `#`
- `/Operations`

Inline interaction attributes:

```text
```

### _6 — S42

Files: `docs/design-reference/stitch-export/_6/code.html`, `docs/design-reference/stitch-export/_6/screen.png`.

Technology: 3 inline style block(s), 3 script element(s), responsive utility prefixes: none. No custom theme.screens found.

Export forms and inputs:

```text
input {'id': 'drawer-toggle', 'type': 'checkbox'}
input {'id': 'input-batch-weight', 'type': 'text', 'value': '1,000.000'}
input {'id': 'good-output-weight', 'type': 'text', 'value': '920.000'}
input {'type': 'text', 'value': '50.000'}
input {'id': 'waste-rejected-weight', 'type': 'text', 'value': '30.000'}
input {'id': 'waste-reason', 'type': 'text', 'value': 'شوائب مستبعدة وتبخر رطوبة'}
input {'id': 'extra-expenses', 'type': 'text', 'value': '100.00'}
textarea {'id': 'shift-notes', 'placeholder': 'تم استبدال شباك الفلتر بعد أول 400 كجم...', 'rows': '2'}
```

Destinations (unique):

- `#`

Inline interaction attributes:

```text
```

Remote image tag metadata:

```text
{'class': 'w-full h-full object-cover', 'data-alt': 'Close up photograph of pure recycled HDPE translucent polymer granules pellets held in metallic scoop inside warehouse with sharp focus on smooth textures', 'src': 'https://lh3.googleusercontent.com/aida-public/AB6AXuCyBtU6wbIuieJoMtRbQM2ZU78ZySOC2Sc3fU90imtv9Xef1W4MwbQ1E_KgqEFBXo6QxjRq3zRuScKk-Q5p7Z_JJQQ0hjsbM2OLcKI6M-hMEXjNirEDtpttk6wERkyoE9IslYuKgY9CGlGc8xzlB3pTk4gYriuwVpN81Es59DOHw7OpbvdlDJs69RI14Rl0f3Ba_3Hk-2HdFXamrBKz-sEPZXcHQGw0iXy4tZuoRqbEN98VnByDiQQ_eA'}
```

### _7 — S14

Files: `docs/design-reference/stitch-export/_7/code.html`, `docs/design-reference/stitch-export/_7/screen.png`.

Technology: 1 inline style block(s), 3 script element(s), responsive utility prefixes: lg, md. No custom theme.screens found.

Export forms and inputs:

```text
input {'id': 'attendance-date', 'type': 'date', 'value': '2026-10-09'}
form {'id': 'daily-attendance-form', 'onsubmit': 'event.preventDefault(); validateAndCommit();'}
input {'checked': '', 'name': 'status_w104', 'type': 'radio', 'value': 'present'}
input {'name': 'status_w104', 'type': 'radio', 'value': 'absent'}
input {'name': 'status_w104', 'type': 'radio', 'value': 'partial'}
input {'placeholder': '0.000', 'step': '0.001', 'type': 'number', 'value': '1.250'}
input {'step': '0.01', 'type': 'number', 'value': '1.00'}
input {'placeholder': 'اكتب سبباً إن وجد...', 'type': 'text', 'value': 'تم مد الوردية لتغطية عطل الضاغط'}
input {'checked': '', 'name': 'status_w108', 'type': 'radio', 'value': 'present'}
input {'name': 'status_w108', 'type': 'radio', 'value': 'absent'}
input {'name': 'status_w108', 'type': 'radio', 'value': 'partial'}
input {'placeholder': '0.000', 'step': '0.001', 'type': 'number', 'value': '0.000'}
input {'step': '0.01', 'type': 'number', 'value': '1.00'}
input {'placeholder': 'اكتب سبباً إن وجد...', 'type': 'text'}
input {'name': 'status_w112', 'type': 'radio', 'value': 'present'}
input {'checked': '', 'name': 'status_w112', 'type': 'radio', 'value': 'absent'}
input {'name': 'status_w112', 'type': 'radio', 'value': 'partial'}
input {'disabled': '', 'step': '0.001', 'type': 'number', 'value': '0.000'}
input {'step': '0.01', 'type': 'number', 'value': '0.00'}
input {'placeholder': 'اكتب سبب الغياب (بدون إذن مسبق)...', 'type': 'text', 'value': 'غياب غير معلن - لم يرد على المشرف'}
input {'name': 'status_w115', 'type': 'radio', 'value': 'present'}
input {'name': 'status_w115', 'type': 'radio', 'value': 'absent'}
input {'checked': '', 'name': 'status_w115', 'type': 'radio', 'value': 'partial'}
input {'step': '0.001', 'type': 'number', 'value': '0.000'}
input {'step': '0.001', 'type': 'number', 'value': '0.500'}
input {'type': 'text', 'value': 'إذن طبي لمدة ساعتين مع مغادرة مبكرة بعلم الإدارة'}
input {'name': 'status_w120', 'type': 'radio', 'value': 'present'}
input {'name': 'status_w120', 'type': 'radio', 'value': 'absent'}
input {'checked': '', 'name': 'status_w120', 'type': 'radio', 'value': 'partial'}
input {'placeholder': '0.000', 'step': '0.001', 'type': 'number', 'value': '0.000'}
input {'step': '0.001', 'type': 'number', 'value': '0.750'}
input {'type': 'text', 'value': 'تأخر ساعتين صباحاً بعلم المراقب'}
input {'name': 'status_w122', 'type': 'radio', 'value': 'present'}
input {'name': 'status_w122', 'type': 'radio', 'value': 'absent'}
input {'name': 'status_w122', 'type': 'radio', 'value': 'partial'}
input {'placeholder': '0.000', 'step': '0.001', 'type': 'number', 'value': '0.000'}
input {'step': '0.01', 'type': 'number', 'value': '1.00'}
input {'placeholder': 'اكتب سبباً إن وجد...', 'type': 'text'}
```

Destinations (unique):

- `#`
- `#/attendance/edit/102`
- `#/attendance/edit/103`
- `#/payroll/details/84`
- `#/workers`

Inline interaction attributes:

```text
onclick setAllPresent()
onsubmit event.preventDefault(); validateAndCommit();
onchange toggleDisclosure('disc-w104', true)
onclick toggleDisclosure('disc-w104')
onchange toggleDisclosure('disc-w108', true)
onclick toggleDisclosure('disc-w108')
onchange toggleDisclosure('disc-w112', true)
onclick toggleDisclosure('disc-w112')
onchange toggleDisclosure('disc-w120', true)
onclick toggleDisclosure('disc-w120')
onchange toggleDisclosure('disc-w122', true)
onclick toggleDisclosure('disc-w122')
```

### _8 — S14

Files: `docs/design-reference/stitch-export/_8/code.html`, `docs/design-reference/stitch-export/_8/screen.png`.

Technology: 2 inline style block(s), 3 script element(s), responsive utility prefixes: none. No custom theme.screens found.

Export forms and inputs:

```text
input {'id': 'drawer-toggle', 'type': 'checkbox'}
input {'type': 'date', 'value': '2026-10-09'}
form {'id': 'attendance-form'}
input {'checked': '', 'data-worker': 'w1', 'name': 'status_w1', 'type': 'radio', 'value': 'present'}
input {'data-worker': 'w1', 'name': 'status_w1', 'type': 'radio', 'value': 'absent'}
input {'data-worker': 'w1', 'name': 'status_w1', 'type': 'radio', 'value': 'partial'}
input {'max': '12', 'min': '0', 'step': '0.5', 'type': 'number', 'value': '0.0'}
input {'max': '1', 'min': '0', 'step': '0.125', 'type': 'number', 'value': '0.500'}
input {'placeholder': 'مثال: مغادرة بإذن مبكر', 'type': 'text'}
input {'data-worker': 'w2', 'name': 'status_w2', 'type': 'radio', 'value': 'present'}
input {'data-worker': 'w2', 'name': 'status_w2', 'type': 'radio', 'value': 'absent'}
input {'checked': '', 'data-worker': 'w2', 'name': 'status_w2', 'type': 'radio', 'value': 'partial'}
input {'max': '12', 'min': '0', 'step': '0.5', 'type': 'number', 'value': '0.0'}
input {'max': '1', 'min': '0', 'step': '0.125', 'type': 'number', 'value': '0.500'}
input {'type': 'text', 'value': 'إذن طبي ساعتين'}
input {'checked': '', 'data-worker': 'w3', 'name': 'status_w3', 'type': 'radio', 'value': 'present'}
input {'data-worker': 'w3', 'name': 'status_w3', 'type': 'radio', 'value': 'absent'}
input {'data-worker': 'w3', 'name': 'status_w3', 'type': 'radio', 'value': 'partial'}
input {'max': '12', 'min': '0', 'step': '0.5', 'type': 'number', 'value': '2.5'}
input {'max': '1', 'min': '0', 'step': '0.125', 'type': 'number', 'value': '0.500'}
input {'placeholder': 'ملاحظة...', 'type': 'text'}
input {'data-worker': 'w4', 'name': 'status_w4', 'type': 'radio', 'value': 'present'}
input {'checked': '', 'data-worker': 'w4', 'name': 'status_w4', 'type': 'radio', 'value': 'absent'}
input {'data-worker': 'w4', 'name': 'status_w4', 'type': 'radio', 'value': 'partial'}
input {'disabled': '', 'max': '12', 'min': '0', 'step': '0.5', 'type': 'number', 'value': '0.0'}
input {'max': '1', 'min': '0', 'step': '0.125', 'type': 'number', 'value': '0.500'}
input {'placeholder': 'ملاحظة...', 'type': 'text'}
input {'checked': '', 'data-worker': 'w5', 'name': 'status_w5', 'type': 'radio', 'value': 'present'}
input {'data-worker': 'w5', 'name': 'status_w5', 'type': 'radio', 'value': 'absent'}
input {'data-worker': 'w5', 'name': 'status_w5', 'type': 'radio', 'value': 'partial'}
input {'max': '12', 'min': '0', 'step': '0.5', 'type': 'number', 'value': '1.0'}
input {'max': '1', 'min': '0', 'step': '0.125', 'type': 'number', 'value': '0.500'}
input {'placeholder': 'ملاحظة...', 'type': 'text'}
input {'checked': '', 'data-worker': 'w6', 'name': 'status_w6', 'type': 'radio', 'value': 'present'}
input {'data-worker': 'w6', 'name': 'status_w6', 'type': 'radio', 'value': 'absent'}
input {'data-worker': 'w6', 'name': 'status_w6', 'type': 'radio', 'value': 'partial'}
input {'max': '12', 'min': '0', 'step': '0.5', 'type': 'number', 'value': '0.0'}
input {'max': '1', 'min': '0', 'step': '0.125', 'type': 'number', 'value': '0.500'}
input {'placeholder': 'ملاحظة...', 'type': 'text'}
```

Destinations (unique):

- `#`

Inline interaction attributes:

```text
```

### _9 — S50 / P07

Files: `docs/design-reference/stitch-export/_9/code.html`, `docs/design-reference/stitch-export/_9/screen.png`.

Technology: 1 inline style block(s), 3 script element(s), responsive utility prefixes: lg, md. No custom theme.screens found.

Export forms and inputs:

```text
input {'placeholder': 'بحث برقم القيد، المادة، أو أمر الشغل...', 'type': 'search'}
form {'id': 'ledgerFilterForm', 'method': 'GET'}
select {'id': 'reportType', 'name': 'type'}
input {'id': 'fromDate', 'name': 'from', 'type': 'date', 'value': '2026-10-01'}
input {'id': 'toDate', 'name': 'to', 'type': 'date', 'value': '2026-10-09'}
select {'id': 'categoryId', 'name': 'categoryId'}
input {'id': 'searchQuery', 'name': 'q', 'placeholder': 'بيان القيد أو رقم الإيصال...', 'type': 'text', 'value': 'سولار ومحروقات'}
select {'id': 'itemId', 'name': 'itemId'}
select {'id': 'partyId', 'name': 'partyId'}
select {'id': 'workerId', 'name': 'workerId'}
select {'id': 'status', 'name': 'status'}
```

Destinations (unique):

- `#`
- `/Expenses/Details/1042`
- `/Expenses/Details/1045`
- `/Expenses/Details/1047`
- `/Expenses/Details/1049`
- `/Inventory`
- `/Reports/Profitability`
- `?type=Expense&from=2026-10-01&to=2026-10-09&categoryId=maintenance&q=%D8%B3%D9%88%D9%84%D8%A7%D8%B1+%D9%88%D9%85%D8%AD%D8%B1%D9%88%D9%82%D8%A7%D8%AA&itemId=hdpe-white&partyId=al-noor&workerId=all&status=all&page=2`

Inline interaction attributes:

```text
onclick window.print()
```

### b00_dashboard — S27

Files: `docs/design-reference/stitch-export/b00_dashboard/code.html`, `docs/design-reference/stitch-export/b00_dashboard/screen.png`.

Technology: 1 inline style block(s), 2 script element(s), responsive utility prefixes: none. No custom theme.screens found.

Export forms and inputs:

```text
input {'id': 'drawer-toggle', 'type': 'checkbox'}
input {'type': 'date', 'value': '2026-10-01'}
input {'type': 'date', 'value': '2026-10-09'}
```

Destinations (unique):

- `#`
- `/Accounts`
- `/Accounts?customerId=301`
- `/Accounts?customerId=302`
- `/Accounts?customerId=303`
- `/Accounts?tab=suppliers`
- `/Associations?focusId=1#association-1`
- `/Cheques?focusId=1#cheque-1`
- `/Expenses/Create`
- `/Expenses/Details/774`
- `/Inventory`
- `/Inventory?itemId=101`
- `/Inventory?itemId=102`
- `/Inventory?itemId=103`
- `/Inventory?itemId=104`
- `/Inventory?itemId=105`
- `/Operations`
- `/Operations/Details/310`
- `/Payments/Details/521`
- `/Payments/Details/604`
- `/Payments/Pay`
- `/Purchases/Create`
- `/Purchases/Details/842`
- `/Reports`
- `/Sales/Create`
- `/Sales/Details/1088`
- `/Sales/Details/1089`
- `/Wages/Details/128`

Inline interaction attributes:

```text
onclick document.getElementById('custom-date-pane').classList.toggle('hidden')
onclick document.getElementById('advanced-metrics-body').classList.toggle('hidden'); document.getElementById('disclosure-icon').classList.toggle('rotate-180');
```

## Required source controls for the seven mapped families

Extracted from `docs/ui-ux-audit/screens-and-actions.md`. This is the preservation baseline for comparing these designs, not an implementation of it. The full audit/feature-preservation matrix still owns transitive partials, role conditions, all other pages, viewmodel constraints and41POST contracts.

### S27: Home/Index

- Route: /Home/Index; arguments: DateOnly? from, DateOnly? to. ID may be path segment or query.
- Purpose, interactions, states and preservation: Today/7 days/current month/custom from/to. Five quick actions: purchase, operations, sale, expense, payment. Top five current stock/top three positive debts; eight recent activity; near/overdue cheque and installment focusId/hash links; expandable operations/payroll. Date filters do not time-travel current balances. Non-Finance redirects Inventory.
- Views/partials: [Views/Home/Index.cshtml](../../Views/Home/Index.cshtml), [Views/Shared/_Icon.cshtml](../../Views/Shared/_Icon.cshtml).
- Table columns: العملية; الطرف / المرجع; القيمة ج.م; التاريخ; التفاصيل
- Disclosures: فترة أخرى; تفاصيل التشغيل والأجور للفترة

Required literal form/input tags:

```html
<form class="toolbar" method="get">
<input name="from" aria-label="من" type="date" value="@Model.From.ToString("yyyy-MM-dd")" class="form-control"/>
<input name="to" aria-label="إلى" type="date" value="@Model.To.ToString("yyyy-MM-dd")" class="form-control"/>
```

Required actions and destinations:

| Source | Control text | Exact attributes |
|---|---|---|
| Views/Home/Index.cshtml:6 | + إضافة واردنقلة جديدة أو شراء خام |  href="/Purchases/Create" |
| Views/Home/Index.cshtml:7 | + تشغيل دفعةفرز، كسارة أو خرازة |  href="/Operations" |
| Views/Home/Index.cshtml:8 | + إضافة صادربيع وتحصيل في خطوة |  href="/Sales/Create" |
| Views/Home/Index.cshtml:9 | + تسجيل مصروفسجل مصروفك بسرعة |  href="/Expenses/Create" |
| Views/Home/Index.cshtml:10 | + تحصيل / سدادقبض من عميل أو دفع لمورد |  href="/Payments/Pay" |
| Views/Home/Index.cshtml:12 | اليوم |  href="/" |
| Views/Home/Index.cshtml:12 | ٧ أيام |  href="/?from=@today.AddDays(-6).ToString("yyyy-MM-dd")&to=@today.ToString("yyyy-MM-dd")" |
| Views/Home/Index.cshtml:12 | الشهر |  href="/?from=@(new DateOnly(today.Year,today.Month,1).ToString("yyyy-MM-dd"))&to=@today.ToString("yyyy-MM-dd")" |
| Views/Home/Index.cshtml:12 | عرض |  class="btn btn-primary" |
| Views/Home/Index.cshtml:20 | عرض المخزون ← |  href="/Inventory" |
| Views/Home/Index.cshtml:20 | @s.Name@s.Quantity.ToDisplayNumber() كجم 0 ? Math.Clamp(s.Quantity / m["المخزون الحالي كجم"] * 100, 0, 100) : 0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))%"> |  href="/Inventory?itemId=@s.ItemId" |
| Views/Home/Index.cshtml:22 | شيك @c.Amount.ToDisplayNumber() ج.م @c.Party.Name · @c.DueDate.ToString("dd/MM") · @(c.DueDate← |  class="activity-row" href="/Cheques?focusId=@c.Id#cheque-@c.Id" |
| Views/Home/Index.cshtml:23 | @i.SavingAssociation.Name · @((i.Amount-i.Payments.Where(p => p.Correction == null).Sum(p => p.Amount)).ToDisplayNumber()) ج.م مستحق @i.DueDate.ToString("dd/MM")← |  class="activity-row" href="/Associations?focusId=@i.SavingAssociationId#association-@i.SavingAssociationId" |
| Views/Home/Index.cshtml:25 | @p.Name @(p.Kind==PartyKind.Customer?"لينا عنده":"له عندنا")@p.Balance.ToDisplayNumber() |  class="activity-row" href="/@(p.Kind==PartyKind.Customer?"Customers":"Suppliers")/Details/@p.Id" |
| Views/Home/Index.cshtml:28 | لينا عند العملاء · صافي الرصيد@m["مستحق على العملاء"].ToDisplayNumber() ج.م |  href="/Accounts" |
| Views/Home/Index.cshtml:29 | علينا للموردين · صافي الرصيد@m["مستحق للموردين"].ToDisplayNumber() ج.م |  href="/Accounts?tab=suppliers" |
| Views/Home/Index.cshtml:30 | فتح الحسابات ← |  class="btn btn-outline-secondary" href="/Accounts" |
| Views/Home/Index.cshtml:32 | التقارير ← |  href="/Reports" |
| Views/Home/Index.cshtml:34 | عرض ← |  href="@activity.Url" |
### S36: Operations/Index

- Route: /Operations/Index; arguments: int? batchId, string? q, int page = 1. ID may be path segment or query.
- Purpose, interactions, states and preservation: q batch/item/origin supplier; 30/page grouped by MaterialStage with page-local counts. batchId selected even consumed; origins/children and alternate sorting/manufacturing/merge links. Mixed suggests sorting, SortedRaw/Crushed suggests configurable stage by Arabic name, others sale. Sale passes itemId not batch allocation/reservation. Suggestions are not enforced process rules.
- Views/partials: [Views/Operations/Index.cshtml](../../Views/Operations/Index.cshtml), [Views/Shared/_Icon.cshtml](../../Views/Shared/_Icon.cshtml).
- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: السجلات والمخزون; تشغيل آخر / دمج دفعات; عرض مصدر الدفعة

Required literal form/input tags:

```html
<form class="toolbar" method="get">
<input name="q" value="@Model.Query" class="form-control" placeholder="ابحث بالمورد أو الصنف أو رقم الدفعة" aria-label="بحث الدفعات"/>
```

Required actions and destinations:

| Source | Control text | Exact attributes |
|---|---|---|
| Views/Operations/Index.cshtml:3 | المخزون |  href="/Inventory" |
| Views/Operations/Index.cshtml:3 | سجل الفرز |  href="/Sorting" |
| Views/Operations/Index.cshtml:3 | سجل التشغيل |  href="/Production" |
| Views/Operations/Index.cshtml:8 | ابدأ الفرز ← |  class="btn btn-primary btn-lg" href="/Sorting/Create?batchId=@b.Id" |
| Views/Operations/Index.cshtml:8 | @(b.Item.Stage==MaterialStage.SortedRaw?"إرسال للكسارة":"إرسال للخرازة") ← |  class="btn btn-primary btn-lg" href="/Production/Create?batchId=@b.Id&stageId=@Model.SuggestedStageId" |
| Views/Operations/Index.cshtml:8 | إضافة صادر من هذا الصنف ← |  class="btn btn-primary btn-lg" href="/Sales/Create?itemId=@b.ItemId" |
| Views/Operations/Index.cshtml:8 | فرز |  href="/Sorting/Create?batchId=@b.Id" |
| Views/Operations/Index.cshtml:8 | مرحلة تصنيع أخرى أو دمج |  href="/Production/Create?batchId=@b.Id" |
| Views/Operations/Index.cshtml:9 | التتبع والحركة بالتفصيل ← |  href="/Inventory/Details/@b.Id" |
| Views/Operations/Index.cshtml:10 | @child.ChildBatch.Item.Name@child.ChildBatch.Number@child.ChildBatch.AvailableKg.ToDisplayNumber() كجم متاح ← |  class="batch-choice" href="/Operations?batchId=@child.ChildBatchId" |
| Views/Operations/Index.cshtml:12 | + إضافة وارد |  href="/Purchases/Create" |
| Views/Operations/Index.cshtml:13 | بحث |  class="btn btn-outline-primary" |
| Views/Operations/Index.cshtml:20 | @row.Number |  href="/Inventory/Details/@row.Id" |
| Views/Operations/Index.cshtml:20 | @(stage == MaterialStage.Granulated ? "عرض الدفعة" : "كمّل التشغيل") ← |  class="btn @(stage == MaterialStage.Granulated ? "btn-outline-secondary" : "btn-primary")" href="/Operations?batchId=@row.Id" |
| Views/Operations/Index.cshtml:25 | السابق |  class="btn btn-light" asp-action="Index" asp-route-page="@(Model.Page-1)" asp-route-q="@Model.Query" |
| Views/Operations/Index.cshtml:25 | التالي |  class="btn btn-light" asp-action="Index" asp-route-page="@(Model.Page+1)" asp-route-q="@Model.Query" |
### S47: Purchases/Create

- Route: /Purchases/Create; arguments: none. ID may be path segment or query.
- Purpose, interactions, states and preservation: Atomic finalized invoice: Date, active supplier/customer, indexed Lines ItemId/Quantity/UnitPrice, initial Paid<=total, PaymentMethod Cash/BankTransfer/Other, Notes,RequestKey. Add/remove rows/live totals; create-party AJAX modal. Each line creates source lot/origin and supplier debt.
- Views/partials: [Views/Purchases/Create.cshtml](../../Views/Purchases/Create.cshtml).
- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: طريقة الدفع وملاحظات

Required literal form/input tags:

```html
<form id="workflow" method="post" class="panel">
<input asp-for="RequestKey" type="hidden"/>
<input asp-for="Date" type="date" class="form-control" />
<input type="search" class="form-control mb-2" data-filter-select="SupplierId" placeholder="ابحث عن المورد" aria-label="ابحث عن المورد"/>
<select asp-for="SupplierId" class="form-select" required>
<select asp-for="Lines[i].ItemId" class="form-select">
<input asp-for="Lines[i].Quantity" type="number" step=".001" min=".001" class="form-control quantity" required/>
<input asp-for="Lines[i].UnitPrice" type="number" step=".0001" min="0" class="form-control price" required/>
<input asp-for="Paid" type="number" class="form-control" min="0" step=".01"/>
<select asp-for="PaymentMethod" class="form-select">
<textarea asp-for="Notes" class="form-control">
<form action="/Suppliers/CreateInline" method="post" data-inline-party data-target-select="SupplierId">
<input id="new-party-name" name="Name" class="form-control" maxlength="160" required/>
<input id="new-party-phone" name="Phone" class="form-control" maxlength="50"/>
```

Required actions and destinations:

| Source | Control text | Exact attributes |
|---|---|---|
| Views/Purchases/Create.cshtml:3 | رجوع للسجل ← |  href="/Purchases" class="btn btn-outline-secondary" |
| Views/Purchases/Create.cshtml:9 | + مورد جديد |  type="button" class="btn btn-sm btn-outline-primary" data-bs-toggle="modal" data-bs-target="#new-party" |
| Views/Purchases/Create.cshtml:20 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Purchases/Create.cshtml:22 | + إضافة صنف |  type="button" id="add-line" class="btn btn-outline-secondary mt-3" |
| Views/Purchases/Create.cshtml:25 | حفظ الوارد |  class="btn btn-primary btn-lg" |
| Views/Purchases/Create.cshtml:25 | رجوع |  href="/Purchases" |
| Views/Purchases/Create.cshtml:27 | Icon/conditional |  type="button" class="btn-close" data-bs-dismiss="modal" aria-label="إغلاق" |
| Views/Purchases/Create.cshtml:27 | حفظ واختيار المورد |  class="btn btn-primary" |
| Views/Purchases/Create.cshtml:27 | رجوع للفاتورة |  type="button" class="btn btn-light" data-bs-dismiss="modal" |
### S42: Production/Create

- Route: /Production/Create; arguments: int? batchId, int? stageId. ID may be path segment or query.
- Purpose, interactions, states and preservation: Atomic finalized transformation: Date, batchId prefilled available quantity, Inputs BatchId/Quantity, Lines ItemId/Quantity with separate sellable waste UI, WasteKg/WasteReason,CostPerKg,OtherDirectCost,Notes,RequestKey. Add/merge/split/live mass/yield/waste/cost. ProductionStageId active required; stageId prefill. Exact input=output+discarded; discarded reason required, active positive output; no enforced recipe or stage sequence. Six-decimal historical cost/lineage.
- Views/partials: [Views/Production/Create.cshtml](../../Views/Production/Create.cshtml).
- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: دمج كمية من دفعة أخرى; تكلفة إضافية وملاحظات

Required literal form/input tags:

```html
<form id="workflow" method="post" class="panel" data-transformation>
<input asp-for="RequestKey" type="hidden"/>
<input asp-for="Date" type="date" class="form-control"/>
<select asp-for="ProductionStageId" class="form-select" required>
<select asp-for="Inputs[i].BatchId" class="form-select batch-select">
<input asp-for="Inputs[i].Quantity" type="number" step=".001" min=".001" class="form-control input-quantity" required/>
<select asp-for="Lines[i].ItemId" class="form-select">
<input asp-for="Lines[i].Quantity" type="number" step=".001" min=".001" class="form-control quantity" required/>
<select asp-for="Lines[i].ItemId" class="form-select">
<input asp-for="Lines[i].Quantity" type="number" min=".001" step=".001" class="form-control quantity" required/>
<input asp-for="WasteKg" type="number" class="form-control" step=".001" min="0"/>
<input asp-for="WasteReason" class="form-control"/>
<input asp-for="CostPerKg" type="number" class="form-control" step=".0001" min="0"/>
<input asp-for="OtherDirectCost" type="number" class="form-control" step=".01" min="0"/>
<textarea asp-for="Notes" class="form-control">
<select name="Lines[0].ItemId" class="form-select" required>
<input name="Lines[0].Quantity" type="number" min=".001" step=".001" class="form-control quantity" required/>
<select name="Lines[0].ItemId" class="form-select" required>
<input name="Lines[0].Quantity" type="number" step=".001" min=".001" class="form-control quantity" required/>
```

Required actions and destinations:

| Source | Control text | Exact attributes |
|---|---|---|
| Views/Production/Create.cshtml:3 | اختيار دفعة أخرى ← |  href="/Operations" |
| Views/Production/Create.cshtml:9 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Production/Create.cshtml:10 | + إضافة دفعة داخلة |  type="button" id="add-input" class="btn btn-outline-secondary mt-2" |
| Views/Production/Create.cshtml:14 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Production/Create.cshtml:15 | + إضافة ناتج |  type="button" id="add-line" class="btn btn-outline-secondary mt-3" |
| Views/Production/Create.cshtml:19 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Production/Create.cshtml:20 | + تسجيل هالك قابل للبيع |  type="button" id="add-waste" class="btn btn-sm btn-outline-secondary" |
| Views/Production/Create.cshtml:25 | تأكيد التشغيل |  class="btn btn-primary btn-lg" id="confirm-transformation" |
| Views/Production/Create.cshtml:25 | رجوع |  href="/Operations" |
| Views/Production/Create.cshtml:27 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
| Views/Production/Create.cshtml:28 | حذف |  type="button" class="btn btn-outline-danger remove-row" |
### S14: Attendance/Day

- Route: /Attendance/Day; arguments: DateOnly? date. ID may be path segment or query.
- Purpose, interactions, states and preservation: date GET; atomic indexed Rows WorkerId/nullable required Status/OvertimeHours/DayFraction/Notes, all-present button. Exact eligible unrecorded worker set required; recorded and finalized/paid locked workers shown separately; no partial save. Errors retain rows and reload context.
- Views/partials: [Views/Attendance/Day.cshtml](../../Views/Attendance/Day.cshtml).
- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: جزء يوم / ملاحظة

Required literal form/input tags:

```html
<form method="get" class="toolbar">
<input id="attendance-date" type="date" name="date" value="@Model.Date.ToString("yyyy-MM-dd")" class="form-control"/>
<form method="post" class="panel">
<input asp-for="Date" type="hidden"/>
<input asp-for="Rows[i].WorkerId" type="hidden"/>
<input type="radio" asp-for="Rows[i].Status" value="@status" id="status-@i-@status" required/>
<input asp-for="Rows[i].OvertimeHours" id="overtime-@i" type="number" min="0" max="24" step=".001" class="form-control"/>
<input asp-for="Rows[i].DayFraction" type="number" min=".001" max=".999" step=".001" class="form-control"/>
<input asp-for="Rows[i].Notes" class="form-control"/>
```

Required actions and destinations:

| Source | Control text | Exact attributes |
|---|---|---|
| Views/Attendance/Day.cshtml:3 | العمال ← |  href="/Workers" |
| Views/Attendance/Day.cshtml:4 | عرض اليوم |  class="btn btn-outline-primary" |
| Views/Attendance/Day.cshtml:6 | تحديد الكل حاضر |  type="button" class="btn btn-outline-primary" id="all-present" |
| Views/Attendance/Day.cshtml:8 | حفظ حضور اليوم |  class="btn btn-primary btn-lg" |
| Views/Attendance/Day.cshtml:11 | عرض أجور الفترة |  href="/Payroll/Details/@line.PayrollId" |
| Views/Attendance/Day.cshtml:12 | تصحيح / السجل |  href="/Attendance/Edit/@a.Id" |
### S50: Reports/Index

- Route: /Reports/Index; arguments: string type = "Inventory", DateOnly? from = null, DateOnly? to = null, int page = 1, string? q = null, int? itemId = null, int? partyId = null, int? workerId = null, int? categoryId = null, string? status = null. ID may be path segment or query.
- Purpose, interactions, states and preservation: Fourteen type modes; all filters always visible: from/to, itemId, partyId, workerId, categoryId,status,q,page. Mode-specific effective filters documented separately. 50/page, print current DOM, inventory trace link, sale totals all matching lines, selective row actions. Invalid general filters lack controller ModelState handling.
- Views/partials: [Views/Reports/Index.cshtml](../../Views/Reports/Index.cshtml), [Views/Shared/_SaleCostSummary.cshtml](../../Views/Shared/_SaleCostSummary.cshtml), [Views/Shared/_ReportTable.cshtml](../../Views/Shared/_ReportTable.cshtml), [Views/Shared/_Pagination.cshtml](../../Views/Shared/_Pagination.cshtml).
- Table columns: @c; الإجراءات
- Disclosures: None in page/partials.

Required literal form/input tags:

```html
<form method="get" class="panel">
<select name="type" class="form-select">
<input name="from" type="date" value="@Context.Request.Query["from"]" class="form-control"/>
<input name="to" type="date" value="@Context.Request.Query["to"]" class="form-control"/>
<select name="itemId" class="form-select">
<select name="partyId" class="form-select">
<select name="workerId" class="form-select">
<select name="categoryId" class="form-select">
<select name="status" class="form-select">
<input name="q" value="@Context.Request.Query["q"]" class="form-control"/>
```

Required actions and destinations:

| Source | Control text | Exact attributes |
|---|---|---|
| Views/Reports/Index.cshtml:3 | ربحية الشغل والأصناف والدفعات · فرق الأسعار · قيمة المخزون · مصاريف المصنع |  href="/Reports/Profitability" class="btn btn-primary" |
| Views/Reports/Index.cshtml:6 | عرض التقرير |  class="btn btn-primary mt-3" |
| Views/Reports/Index.cshtml:6 | طباعة |  type="button" onclick="window.print()" class="btn btn-light mt-3" |
| Views/Reports/Index.cshtml:6 | تتبع الدفعات |  href="/Inventory" class="btn btn-light mt-3" |
| Views/Shared/_ReportTable.cshtml:3 | @Model.ActionLabel |  href="@url" |
| Views/Shared/_Pagination.cshtml:2 | السابق |  href="@Link(page-1)" class="btn btn-light" |
| Views/Shared/_Pagination.cshtml:2 | التالي |  href="@Link(page+1)" class="btn btn-light" |
### S26: FinancialCorrections/Reverse

- Route: /FinancialCorrections/Reverse; arguments: FinancialCorrectionKind kind, int id. ID may be path segment or query.
- Purpose, interactions, states and preservation: kind Expense/WorkerAdvance/AssociationPayment, id. Completed evidence or blocking reason or full-reversal form Date/Reason<=1000/Version/RequestKey. Date original..today; negative full correction retains original. Advance deduction/draft ties block reversal. Expense reversal does not revalue operation/COGS.
- Views/partials: [Views/FinancialCorrections/Reverse.cshtml](../../Views/FinancialCorrections/Reverse.cshtml).
- Table columns: No literal headers; report mode columns in report appendix.
- Disclosures: None in page/partials.

Required literal form/input tags:

```html
<form method="post">
<input asp-for="RequestKey" type="hidden"/>
<input asp-for="Kind" type="hidden"/>
<input asp-for="Id" type="hidden"/>
<input asp-for="Version" type="hidden"/>
<input asp-for="Date" type="date" min="@Model.OriginalDate.ToString("yyyy-MM-dd")" max="@BusinessClock.Today.ToString("yyyy-MM-dd")" class="form-control" required/>
<textarea asp-for="Reason" class="form-control" rows="3" maxlength="1000" required>
```

Required actions and destinations:

| Source | Control text | Exact attributes |
|---|---|---|
| Views/FinancialCorrections/Reverse.cshtml:3 | رجوع للسجل |  href="@back" |
| Views/FinancialCorrections/Reverse.cshtml:16 | عكس الأثر المالي بالكامل |  class="btn btn-danger mt-3" |

## Incompleteness summary

Every pair is structurally complete as an HTML file plus screenshot, but functionally incomplete as an application design. The shared system is specification-only. Six pairs cover one happy-path composition per device rather than all existing states. Seven S families and only Expense P07 have visible bodies; existing report selector options are not additional report exports. See `design-to-view-mapping.md`, `design-system-extraction.md`, `missing-features-and-conflicts.md`, and `implementation-readiness.md` for exact gaps and decisions.
