"""Export coordinate review maps from the five saved Unity scenes (stdlib only)."""
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
NAMES = ['换一个方向', '纸能碰到远处', '路由自己铺', '绕过纸背', '看得见的深处', '两次折返', '双帘留路', '反向取色', '纸落成阶', '三折限长']
FIRST = int(sys.argv[1]) if len(sys.argv) > 1 else 1
LAST = int(sys.argv[2]) if len(sys.argv) > 2 else 5
if (FIRST, LAST) not in ((1, 5), (6, 10)): raise SystemExit('Use no arguments, or 6 10')

def objects(path):
    names, transforms = {}, {}
    for part in re.split(r'^--- ', path.read_text(), flags=re.M)[1:]:
        head, _, body = part.partition('\n')
        if head.startswith('!u!1 '):
            ident = int(re.search(r'&(\d+)', head)[1])
            name = re.search(r'^  m_Name: (.*)$', body, re.M)
            if name: names[ident] = name[1]
        elif head.startswith('!u!4 '):
            go = re.search(r'm_GameObject: \{fileID: (\d+)\}', body)
            pos = re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', body)
            scale = re.search(r'm_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', body)
            if go and pos and scale: transforms[int(go[1])] = (tuple(map(float, pos.groups())), tuple(map(float, scale.groups())))
    return [(names[k], *value) for k, value in transforms.items() if k in names]

svg=['<svg xmlns="http://www.w3.org/2000/svg" width="1100" height="3040" viewBox="0 0 1100 3040">', '<rect width="1100" height="3040" fill="#f2efe5"/>', '<g font-family="PingFang SC, Microsoft YaHei, sans-serif" fill="#302f3a">', f'<text x="40" y="45" font-size="28">翻花 · 第{FIRST:02}—{LAST:02}关施工坐标图</text>', '<text x="40" y="76" font-size="16">从已保存场景自动提取初态；X向右，Z向上。黄纸与形变结果在Play时生成。</text>']
for stage in range(FIRST,LAST+1):
    y=100+(stage-FIRST)*580;cell=20 if FIRST==6 else 27
    top=19.5 if FIRST==6 else 12.5
    origin=10.5 if FIRST==6 else 5.5
    svg += [f'<g transform="translate(40,{y})"><rect width="1020" height="560" rx="12" fill="white"/><text x="20" y="35" font-size="22">{stage:02} · {NAMES[stage-1]}</text>']
    def rect(x,z,sx,sz,color,label=''):
        px=60+(x-sx/2+origin)*cell;pz=70+(top-z-sz/2)*cell
        out=f'<rect x="{px:g}" y="{pz:g}" width="{sx*cell:g}" height="{sz*cell:g}" fill="{color}" stroke="white" stroke-width=".6"/>'
        if label: out+=f'<text x="{px+sx*cell/2:g}" y="{pz+sz*cell/2+5:g}" text-anchor="middle" font-size="14" fill="#242531">{label}</text>'
        return out
    objs=objects(ROOT/f'Assets/Level/Learning15/Learning{stage:02}.unity')
    svg.append(f'<defs><clipPath id="room{stage}"><rect x="55" y="70" width="575" height="480"/></clipPath></defs><g clip-path="url(#room{stage})">')
    for name,p,s in objs:
        if name.startswith('Floor '):svg.append(rect(p[0],p[2],s[0],s[2],'#e8e1cb'))
    for name,p,s in objs:
        if name in ('Player','Main Camera','Daylight') or name.startswith('Learning ') or name.startswith('Floor '):continue
        if name.startswith('Exit'):continue
        if name.startswith('Physical paper shutter'):
            # The shutter extends beyond the pictured room; clip its visible extent.
            svg.append(rect(p[0],5,1,14,'#a198b0','D'));continue
        if name=='Contact to shutter link':continue
        color='#568db8' if name.startswith('Blue ') or name=='Pushable reaction source' else '#b56564' if name=='Red reaction cell' else '#e5bb48' if name=='Recessed yellow contact' else '#a198b0'
        svg.append(rect(p[0],p[2],s[0],s[2],color,'B' if name=='Recessed yellow contact' else ''))
    if stage in (2,3,4,6,8,9,10):svg.append(rect(.5,4.5,2,2,'#c3aac9','H'))
    if stage==7:
        svg.append(rect(3,4.5,1,6,'#b56564'))
        svg.append(rect(4,4.5,1,6,'#e5bb48'))
    if stage==7:
        svg.append(rect(8,4.5,1,6,'#b56564'))
        svg.append(rect(9,4.5,1,6,'#e5bb48'))
    for name,p,s in objs:
        if name=='Player':svg.append(rect(p[0],p[2],.72,.72,'#8b7298','S'))
        if name.startswith('Exit'):svg.append(rect(p[0],p[2],.72,.72,'#63a47d','E'))
    svg.append('</g>')
    for x in range(-10 if FIRST==6 else -5,17 if FIRST==6 else 15):svg.append(f'<text x="{60+(x+origin)*cell}" y="62" text-anchor="middle" font-size="11">{x}</text>')
    for z in range(-4 if FIRST==6 else -3,20 if FIRST==6 else 13):svg.append(f'<text x="40" y="{70+(top-z)*cell+4}" text-anchor="end" font-size="11">{z}</text>')
    svg += ['<text x="660" y="100" font-size="17">S 起点　E 出口　H 翻花基部</text>','<text x="660" y="133" font-size="16">米色：2.5D地板，2D中是背景</text>','<text x="660" y="163" font-size="16">灰紫：两视角实体轮廓</text>','<text x="660" y="193" font-size="16">蓝色：可进入蓝块初态</text>','<text x="660" y="223" font-size="16">红色：危险材料　黄色：承托纸体</text>','<text x="660" y="270" font-size="15">空白没有2.5D支撑；不是可走地板。</text>','<text x="660" y="300" font-size="15">无解法箭头；07展示两条已展开纸帘。</text>','</g>']
svg+=['</g></svg>']
output=ROOT/('Design/Learning15/NextFive-Maps.svg' if FIRST==6 else 'Design/Learning15/FirstFive-Maps.svg');output.write_text('\n'.join(svg))
print(output)
