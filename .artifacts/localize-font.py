from pathlib import Path
import re, urllib.request
r=Path(__file__).resolve().parents[1]
css=(r/'.artifacts/cairo.css').read_text(encoding='utf-8-sig')
folder=r/'wwwroot/fonts/cairo';folder.mkdir(parents=True,exist_ok=True)
for weight,url in re.findall(r'font-weight: (\d+);.*?url\((https://fonts.gstatic.com/[^)]+)\)',css,re.S):
 name=f'cairo-{weight}.ttf';urllib.request.urlretrieve(url,folder/name);css=css.replace(url,'../fonts/cairo/'+name)
urllib.request.urlretrieve('https://raw.githubusercontent.com/google/fonts/main/ofl/cairo/OFL.txt',folder/'OFL.txt')
(r/'wwwroot/css/cairo.css').write_text(css,encoding='utf-8')
p=r/'wwwroot/css/figma.css';s=p.read_text(encoding='utf-8');s=re.sub(r"@import url\('https://fonts.googleapis.com/[^']+'\);","@import url('./cairo.css');",s);p.write_text(s,encoding='utf-8')
print('Cairo 400–800 fonts and OFL license stored locally.')
