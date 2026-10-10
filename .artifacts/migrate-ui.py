from pathlib import Path
import re
r=Path(__file__).resolve().parents[1]
def write(path,text): (r/path).write_text(text,encoding='utf-8')
source=(r/'.artifacts/figma-reference/src/App.tsx').read_text(encoding='utf-8')
icons=source.split('const iconPaths:')[1].split('function Icon')[0]
out=['@model string','<svg class="ui-icon" width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" focusable="false">','@switch(Model){']
for m in re.finditer(r'^  (\w+): ([\s\S]*?)(?=^  \w+:|^})',icons,re.M):
 shapes=''.join(re.findall(r'<(?:path|circle|rect)\b[^>]+/>',m[2]))
 out.append(f'case "{m[1]}": {shapes} break;')
out+=['}','</svg>'];write('Views/Shared/_Icon.cshtml','\n'.join(out))
layout=(r/'Views/Shared/_Layout.cshtml').read_text(encoding='utf-8-sig')
layout=layout.replace('or "Associations" =>','or "Associations" or "FinancialCorrections" =>').replace('or "Reports" => "more"','=> "more", "Reports" => "reports"')
layout=layout.replace('    };','    };\n    ViewData["NavigationArea"] = area;')
layout=layout.replace('</head>','<link rel="stylesheet" href="~/css/figma.css" asp-append-version="true"/></head>')
start=layout.index('<body>');end=layout.index('<main id="main-content">')
layout=layout[:start]+'''<body class="factory-ui" data-page="@controller">
<a href="#main-content" class="skip-link">انتقل إلى المحتوى</a>
@if(User.Identity?.IsAuthenticated == true){<partial name="_Sidebar"/>}
<div class="factory-main">
<header class="factory-topbar">
<div class="factory-crumb"><button type="button" class="icon-button nav-toggle" aria-controls="main-nav" aria-expanded="false" aria-label="فتح القائمة"><partial name="_Icon" model='@("menu")'/></button><span>دفتر المصنع</span><span aria-hidden="true">/</span><b>@ViewData["Title"]</b></div>
<div class="top-actions"><span class="today"><partial name="_Icon" model='@("calendar")'/>@BusinessClock.Today.ToString("dd MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("ar-EG"))</span>
@if(User.Identity?.IsAuthenticated == true){<form asp-controller="Account" asp-action="Logout" method="post"><button class="btn btn-sm btn-outline-secondary">تسجيل الخروج</button></form>}</div>
</header>
<main id="main-content" tabindex="-1">
'''+layout[end+len('<main id="main-content">'):]
start=layout.index('@if(TempData[');end=layout.index('@RenderBody()')
layout=layout[:start]+'<partial name="_Notifications"/>\n'+layout[end:]
layout=layout.replace('@await RenderSectionAsync','<script src="~/js/figma.js" asp-append-version="true"></script>\n@await RenderSectionAsync')
write('Views/Shared/_Layout.cshtml',layout)
login=(r/'Views/Shared/_LoginLayout.cshtml').read_text(encoding='utf-8-sig').replace('</head>','    <link rel="stylesheet" href="~/css/figma.css" asp-append-version="true"/>\n</head>')
write('Views/Shared/_LoginLayout.cshtml',login)
js=(r/'wwwroot/js/site.js').read_text(encoding='utf-8-sig').replace('if (toggle) {','if (toggle && !document.body.classList.contains("factory-ui")) {')
write('wwwroot/js/site.js',js)
