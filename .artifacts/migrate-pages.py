from pathlib import Path
import re
r=Path(__file__).resolve().parents[1]
def read(p):return (r/p).read_text(encoding='utf-8-sig')
def write(p,s):(r/p).write_text(s,encoding='utf-8')
p='Views/Home/Index.cshtml';s=read(p)
s=s.replace('<div class="quick-actions">','<div class="section-label">تعمل إيه دلوقتي؟</div>\n<div class="quick-actions">')
for glyph,icon in [('↓','in'),('↻','factory'),('↑','out'),('−','wallet'),('↔','money')]:
 s=s.replace(f'<span aria-hidden="true">{glyph}</span>',f'<span><partial name="_Icon" model=\'@("{icon}")\'/></span>')
s=re.sub(r'(<a href="[^"]+"><span><partial[^>]+/></span>)(<strong>.*?</strong><small>.*?</small>)(</a>)',r'\1<div>\2</div>\3',s)
start=s.index('@foreach(var key in new[]{"قيمة المشتريات"');end=s.index('\n</div>',start)
s=s[:start]+'''@foreach(var stat in new[]{("قيمة المبيعات","trend",""),("قيمة المشتريات","in","tone-teal"),("المصروفات","wallet","tone-amber"),("التحصيلات","money","tone-green")}){
<div class="metric dashboard-stat"><span class="stat-icon @stat.Item3"><partial name="_Icon" model="stat.Item2"/></span><div class="stat-copy"><span>@stat.Item1.Replace("قيمة ","")</span><strong>@m[stat.Item1].ToString("N2") <small>ج.م</small></strong><small>للفترة المختارة</small></div></div>}
'''+s[end:]
start=s.index('<section class="panel"><div class="section-heading"><h2>الحسابات الآن');end=s.index('</section>',start)+len('</section>');s=s[:start]+s[end:]
s=s.replace('<div class="stock-list">','<p class="muted">أكبر خمسة أصناف حسب الكمية المتاحة</p><div class="stock-list">')
s=s.replace('<small>كجم</small></strong></a>}','<small>كجم</small></strong><span class="stock-progress"><i style="width:@((m["المخزون الحالي كجم"] > 0 ? Math.Clamp(s.Quantity / m["المخزون الحالي كجم"] * 100, 0, 100) : 0).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture))%"></i></span></a>}')
start=s.index('<section class="panel"><div class="section-heading"><h2>آخر التعاملات');end=s.index('\n<details class="panel">',start)
s=s[:start]+'''</div>
<section class="balance-strip" aria-label="الحسابات الآن">
<a href="/Accounts"><span class="balance-icon"><partial name="_Icon" model='@("arrow")'/></span><div><small>لينا عند العملاء · صافي الرصيد</small><strong>@m["مستحق على العملاء"].ToString("N2") <small>ج.م</small></strong></div></a>
<a href="/Accounts?tab=suppliers"><span class="balance-icon"><partial name="_Icon" model='@("wallet")'/></span><div><small>علينا للموردين · صافي الرصيد</small><strong>@m["مستحق للموردين"].ToString("N2") <small>ج.م</small></strong></div></a>
<a class="btn btn-outline-secondary" href="/Accounts">فتح الحسابات ←</a>
</section>
<section class="panel activity-panel"><div class="section-heading"><div><h2>آخر ما تم تسجيله</h2><small class="muted">للتأكد إن شغل الفترة المختارة اتسجل</small></div><a href="/Reports">التقارير ←</a></div>
<div class="table-responsive"><table class="table"><thead><tr><th>العملية</th><th>الطرف / المرجع</th><th>القيمة ج.م</th><th>التاريخ</th><th>التفاصيل</th></tr></thead><tbody>
@foreach(var activity in Model.Recent){<tr><td><span class="status-badge">@activity.Title</span></td><td>@activity.Detail</td><td><strong>@activity.Amount.ToString("N2")</strong></td><td>@activity.Date</td><td><a href="@activity.Url">عرض ←</a></td></tr>}
@if(Model.Recent.Count == 0){<tr><td colspan="5" class="empty-state">لا توجد تعاملات في الفترة المختارة.</td></tr>}
</tbody></table></div></section>
'''+s[end:];write(p,s)
p='Views/Operations/Index.cshtml';s=read(p)
start=s.index('<div class="batch-list">@foreach(var row in Model.Batches)');end=s.index('@if(Model.Batches.Count==0)',start)
s=s[:start]+'''<p class="muted">الدفعات المتاحة في صفحة النتائج الحالية · @Model.Batches.Count دفعة</p>
<div class="kanban">
@foreach(var stage in Enum.GetValues<MaterialStage>()){
var rows = Model.Batches.Where(x => x.Item.Stage == stage).ToList();
if(rows.Count == 0 && stage is MaterialStage.SellableWaste or MaterialStage.Other){continue;}
<section class="kanban-column" aria-label="@Labels.Name(stage)"><div class="kanban-heading"><span class="stage-dot stage-@stage"></span><h3>@(stage == MaterialStage.Mixed ? "بانتظار الفرز" : stage == MaterialStage.SortedRaw ? "جاهز للكسارة" : stage == MaterialStage.Crushed ? "جاهز للخرازة" : stage == MaterialStage.Granulated ? "جاهز للبيع" : Labels.Name(stage))</h3><span class="badge status-neutral">@rows.Count</span></div>
@foreach(var row in rows){<article class="panel batch-card"><a href="/Inventory/Details/@row.Id">@row.Number</a><h3>@row.Item.Name</h3><div class="batch-meta"><span><partial name="_Icon" model='@("scale")'/> @row.AvailableKg.ToString("N3") كجم</span><span><partial name="_Icon" model='@("calendar")'/> @row.Date.ToString("dd/MM")</span></div><div class="batch-cost"><span>تكلفة الكيلو المتاح</span><strong>@((row.AvailableKg > 0 ? row.RemainingCost / row.AvailableKg : 0).ToString("N2")) ج.م</strong></div><a class="btn @(stage == MaterialStage.Granulated ? "btn-outline-secondary" : "btn-primary")" href="/Operations?batchId=@row.Id">@(stage == MaterialStage.Granulated ? "عرض الدفعة" : "كمّل التشغيل") ←</a></article>}
@if(rows.Count == 0){<p class="empty-state">لا توجد دفعات في هذه الصفحة</p>}
</section>}
</div>
'''+s[end:];write(p,s)
for folder,title,subtitle in [('Purchases','الوارد','سجّل المشتريات وتابع النقلات والمدفوعات'),('Sales','الصادر','سجّل المبيعات وتابع الكميات والتحصيلات'),('Sorting','سجل الفرز','راجع المدخلات والناتج والهالك لكل عملية'),('Production','سجل التشغيل','تابع عمليات التصنيع وتكاليفها والدفعات الناتجة')]:
 p=f'Views/{folder}/Index.cshtml';s=read(p)
 s=re.sub(r'<h1>.*?</h1><div class="toolbar">(.*?)</div>',f'<div class="page-heading"><div><h1>{title}</h1><p>{subtitle}</p></div><div class="actions">\\1</div></div>',s,count=1)
 s=s.replace('placeholder="رقم المستند أو الطرف"','placeholder="رقم المستند أو الطرف" aria-label="بحث برقم المستند أو الطرف"')
 write(p,s)
for folder,party,label in [('Purchases','SupplierId','المورد'),('Sales','CustomerId','العميل')]:
 p=f'Views/{folder}/Create.cshtml';s=read(p)
 s=re.sub(r'<h1>(.*?)</h1>',f'<div class="page-heading"><div><h1>\\1</h1><p>سجّل الأصناف والكميات والسداد في خطوة واحدة</p></div><a href="/{folder}" class="btn btn-outline-secondary">رجوع للسجل ←</a></div>',s,count=1)
 a=s.index('<label asp-for="Date">');b=s.index('<h2>الأصناف</h2>',a)
 block=s[a:b];cut=block.index('<div class="section-heading">')
 s=s[:a]+'<div class="form-grid document-context"><div>'+block[:cut]+'</div><div>'+block[cut:]+'</div></div>\n'+s[b:]
 write(p,s)
p='Views/Shared/_DocumentList.cshtml';s=read(p)
s=s.replace('<td>@Labels.Name(d.Status)</td>','<td><span class="status-badge @(d.Status == DocumentStatus.Cancelled ? "status-danger" : "status-success")">@Labels.Name(d.Status)</span></td>')
s=s.replace('</tbody>','@if(Model.Count == 0){<tr><td colspan="6" class="empty-state">لا توجد مستندات مطابقة. غيّر البحث أو أضف مستنداً جديداً.</td></tr>}</tbody>');write(p,s)
p='Views/Reports/Profitability.cshtml';s=read(p).replace('<section class="panel" aria-labelledby="profit-totals">','<section class="panel profit-summary" aria-labelledby="profit-totals">');write(p,s)
# Shared styling handles every extended view. Wrap otherwise ungrouped page headings consistently.
for p in (r/'Views').rglob('*.cshtml'):
 if p.parent.name in ('Shared','Account') or p.name.startswith('_'):continue
 s=p.read_text(encoding='utf-8-sig')
 if '<div class="page-heading"' not in s:
  s=re.sub(r'<h1>(.*?)</h1>',r'<div class="page-heading"><div><h1>\1</h1></div></div>',s,count=1,flags=re.S)
 p.write_text(s,encoding='utf-8')
write('Views/Shared/Error.cshtml','''@model ErrorViewModel
@{ ViewData["Title"] = "تعذر إكمال الطلب"; }
<section class="panel empty-state"><span class="stat-icon tone-amber"><partial name="_Icon" model='@("alert")'/></span><h1>تعذر إكمال الطلب</h1><p>حدث خطأ أثناء تنفيذ الطلب. ارجع للسجل وتأكد من حالة العملية قبل إعادة المحاولة.</p>
@if(Model.ShowRequestId){<p>رقم المتابعة: <code dir="ltr">@Model.RequestId</code></p>}
<a class="btn btn-primary" href="/">العودة للرئيسية</a></section>
''')
print('Migrated dashboard, batch board, document lists/forms, report summary and extension headings.')
