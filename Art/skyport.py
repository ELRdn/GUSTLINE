"""Port 07 | The Orrery. Geometry is authored in right-handed screen coordinates.
X = right, Y = height, Z = toward camera. The FBX importer flips X, World.cs
applies the final 180 degree rotation. All distances below are metres.
"""
from collections import defaultdict
from math import pi, sin, cos, radians, tan, sqrt
from pathlib import Path
import random
import runpy
import bpy
from mathutils import Vector as V

HERE = Path(__file__).resolve().parent
rng = random.Random()
tau = 2*pi
# Each mesh has named material slots. Retain the albedo in the FBX slot name.
cream = 'Stone_D5C399'
bone = 'Stone_F2E2B7'
ash = 'Stone_AE9C80'
clay = 'Stone_8F7E69'
slate = 'Rock_475363'
shale = 'Rock_343E53'
rock = 'Rock_69707B'
abyss = 'Rock_242E42'
brass = 'Metal_DB9B4D'
gold = 'Metal_F7CE7A'
copper = 'Metal_9A552F'
patina = 'Metal_38716C'
steel = 'Metal_495068'
black = 'Metal_202A40'
ocean = 'Enamel_155273'
azure = 'Enamel_258FAC'
aqua = 'Flux_41EBFF'
heat = 'Fire_FFB543'
ice = 'Glass_439FDB'
opal = 'Glass_8AF5FF'
blue = 'Glass_1F608F'
red = 'Silk_EB4B36'
buckets = defaultdict(lambda: [[],[],[]])
part = 'Paving'

def mesh(group, mat, verts, faces):
    vs, fs, ms = buckets[group]
    start = len(vs)
    vs.extend((x,-z,y) for x,y,z in verts)
    for f in faces:
        fs.append(tuple(start+i for i in f))
        ms.append(mat)

def m(mat,verts,faces):
    mesh(part,mat,verts,faces)

def prism(points, z, thickness, mat, side=None):
    # Arbitrary CCW profile in XY extruded along Z.
    if sum(x*v-y*u for (x,y),(u,v) in zip(points,points[1:]+points[:1])) < 0:
        points=list(reversed(points))
    n=len(points)
    vs=[(x,y,z+off) for off in (-thickness*.5,thickness*.5) for x,y in points]
    walls=[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    faces=[tuple(reversed(range(n))), tuple(range(n,2*n))]
    if side:
        m(side,vs,walls)
    else:
        faces.extend(walls)
    m(mat,vs,faces)

def box(x,y,z,w,h,d,mat,chamfer=0,angle=0):
    a,b=w*.5,h*.5
    t=min(a*.95,b*.95,chamfer)
    pts=[(-a+t,-b),(a-t,-b),(a,-b+t),(a,b-t),(a-t,b),(-a+t,b),(-a,b-t),(-a,-b+t)] if t else [(-a,-b),(a,-b),(a,b),(-a,b)]
    r=radians(angle)
    prism([(x+u*cos(r)-v*sin(r),y+u*sin(r)+v*cos(r)) for u,v in pts],z,d,mat)

def bar(a,b,z,w,d,mat):
    x,y=a; u,v=b
    dx,dy=u-x,v-y
    k=w*.5/sqrt(dx*dx+dy*dy)
    prism([(x+dy*k,y-dx*k),(u+dy*k,v-dx*k),(u-dy*k,v+dx*k),(x-dy*k,y+dx*k)],z,d,mat)

def layer(outline, y, depth, mat, bevel=.0, inset=.0, chip=.0):
    # Tapered stone lintel. Irregular arrises, sunlit bevel and a dark bottom return.
    cx=sum(x for x,z in outline)/len(outline)
    cz=sum(z for x,z in outline)/len(outline)
    if sum(x*v-z*u for (x,z),(u,v) in zip(outline,outline[1:]+outline[:1])) > 0:
        outline=list(reversed(outline))
    n=len(outline)
    rows=[(-depth,inset+bevel),(-depth+bevel, inset),(-bevel,0),(0,bevel)] if bevel else [(-depth,inset),(0,0)]
    vs=[]
    for j,(h,off) in enumerate(rows):
        for x,z in outline:
            f=off/sqrt((x-cx)**2+(z-cz)**2)
            t=chip*rng.random() if j<len(rows)-1 else 0
            vs.append((x+(cx-x)*f,y+h-t,z+(cz-z)*f))
    fs=[tuple(reversed(range(n))), tuple(range(len(vs)-n,len(vs)))]
    for j in range(len(rows)-1):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n
            fs.append((a,b,b+n,a+n))
    m(mat,vs,fs)

def ledge(edge,y,h,front,back,cut,mat,bevel=.03,inset=0):
    layer([(-edge,front-cut),(-edge+cut,front),(edge-cut,front),(edge,front-cut),
           (edge,back+cut),(edge-cut,back),(-edge+cut,back),(-edge,back+cut)],y,h,mat,bevel,inset)

def arc(x,y,z,ri,ro,depth,mat,a=0,b=360,steps=0,flat=False):
    # Ring assembled from hard edged voussoirs, with planar faces for specular highlights.
    n=steps or max(2,int(abs(b-a)/5))
    vs=[]; fs=[]
    for i in range(n+1):
        ang=radians(a+(b-a)*i/n)
        for radius,w in [(ri,-1),(ro,-1),(ro,1),(ri,1)]:
            p=radius*cos(ang); q=radius*sin(ang); e=w*depth*.5
            vs.append((x+p,y+e,z-q) if flat else (x+p,y+q,z+e))
        if i:
            for k in range(4):
                u=(i-1)*4+k;v=(i-1)*4+(k+1)%4
                fs.append((u,u+4,v+4,v))
    fs.extend([(0,1,2,3),tuple(reversed(range(4*n,4*n+4)))])
    m(mat,vs,fs)

def disc(x,y,z,r,depth,mat,n=16):
    prism([(x+r*cos(i*tau/n),y+r*sin(i*tau/n)) for i in range(n)],z,depth,mat)

def facet(x,y,z,sx,sy,sz,colors,rotation=0,spike=False,n=7):
    # Interlocking broken columnar basalt and calcite inclusions.
    ang=radians(rotation)
    rows=[(-.5,.77),(-.18,1),(.24,.88),(.5,.61)] if not spike else [(-.49,.69),(-.36,.99),(.23,.83)]
    base=[(i+rng.uniform(-.19,.19))*tau/n for i in range(n)]
    vs=[]
    def point(u,v,w):
        return x+u*cos(ang)-v*sin(ang),y+v*cos(ang)+u*sin(ang),z+w
    for j,(k,r) in enumerate(rows):
        for i in range(n):
            a=base[i]
            amp=r*rng.uniform(.78,1.14)*.5
            vs.append(point(amp*sx*cos(a),sy*(k+rng.uniform(-.078,.078)),amp*sz*sin(a)))
        if j:
            for i in range(n):
                t=(j-1)*n+i; h=(j-1)*n+(i+1)%n
                m(rng.choice(colors),[vs[t],vs[t+n],vs[h+n],vs[h]],[(0,1,2,3)])
    m(colors[0],vs[:n],[tuple(range(n))])
    if spike:
        tip=point(sx*rng.uniform(-.18,.18),sy*.56,sz*.05)
        for i in range(n):
            m(rng.choice(colors[-2:]),[vs[i-n],tip,vs[(i+1)%n-n]],[(0,1,2)])
    else:
        m(colors[-1],vs[-n:],[tuple(reversed(range(n)))])

def paving():
    global part
    part='Paving'
    ledge(6.97,-.055,.3,1.91,-2.25,.79,clay)
    # Radial floor with the eight-point compass rose cut into the inlaid enamel.
    for row in range(5):
        z=-2.28+row*.84
        N=12 if row%2 else 13
        for i in range(N):
            a=-7+14*i/N;b=-7+14*(i+1)/N
            t=rng.uniform(.06,.19)
            l=a+.012*(i!=0);r=b-.012*(i!=N-1)
            def top(x): return min(z+.829,1.92-max(abs(x)-6.20,0))
            def bot(x): return max(z+.011,-2.27+max(abs(x)-6.21,0))
            if min(top(l)-bot(l),top(r)-bot(r))<.12:
                if i==0:l+=.18
                if i==N-1:r-=.18
            poly=[(l,bot(l)+.09),(l+t,bot(l+t)),(r-.1,bot(r-.1)),(r,bot(r)+.08),
                  (r,top(r)-.085),(r-.14,top(r-.14)),(l+t,top(l+t)),(l,top(l)-.075)]
            layer(poly,rng.uniform(-.014,-.003),rng.uniform(.31,.42),rng.choice([bone,cream,cream,cream,ash]),.044,.025,.025)
    # Stone bands with a fine joint between each stave.
    for r,w,col in [(1.92,.055,brass),(1.85,.032,ocean),(1.78,.056,brass),(1.72,.188,ocean),
                    (1.515,.076,gold),(1.425,.055,azure),(1.35,.2,brass),(1.14,1.135,ocean)]:
        arc(0,.009,-.085,max(.001,r-w),r,.022,col,flat=True,steps=96)
    for i in range(36):
        a=i*10
        arc(0,.025,-.085,1.54,1.71,.014,heat if i%3==0 else azure,a+1,a+4,2,True)
        arc(0,.024,-.085,1.17,1.34,.019,cream if i%2 else bone,a+.9,a+9.1,2,True)
    for i in range(8):
        a=i*pi/4
        pcs=[(.13,-.15),(1.11 if i%2==0 else .78,0),(.13,.15),(.29,0)]
        for seg,col in [((0,1,3),gold),((1,2,3),copper)]:
            layer([(pcs[j][0]*cos(a)-pcs[j][1]*sin(a),-.085+pcs[j][1]*cos(a)+pcs[j][0]*sin(a)) for j in seg],.031,.012,col)
    arc(0,.042,-.085,.06,.264,.022,heat,flat=True)
    for s in [-1,1]:
        for z in [-1.21,1.165]:
            box(s*4.14,.01,z,4.97,.023,.095,brass)
            box(s*4.16,.011,z+.13,4.98,.018,.04,ocean)
        for j in range(15):
            x=s*(1.98+j*.31)
            box(x,.012,1.53,.18,.023,.29,azure if j%4==0 else ash)
        for i in range(4):
            x=s*(5.94+i*.24)
            for j in [-1,1]:
                layer([(x,j*.016),(x-s*.42,j*.73),(x-s*.28,j*.73),(x+s*.12,j*.016)],.02,.014,brass if i%2 else ocean)
    # Lower coursing of staggered and chipped stone blocks.
    for i in range(16):
        x=-5.625+.75*i
        box(x,-.354,1.83,.738,.178,.25,rng.choice([ash,clay,cream]),.029)
        if i%3==1:
            box(x,-.341,1.978,.087,.087,.056,brass,.009,45)
    for s in [-1,1]:
        for i in range(3):
            x=s*(6.16+i*.275)
            box(x,-.233,1.945-i*.23,.281,.378,.26,copper,.042)
            box(x,-.22,2.085-i*.23,.21,.27,.04,brass,.045)
            disc(x,-.23,2.115-i*.23,.047,.031,heat,8)

def hull():
    global part
    part='Keel'
    # Stone roots are wedged into the metal channels.
    for j in range(3):
        for i in range(23):
            x=(i-11)*.497+rng.uniform(-.22,.22)
            k=1-(abs(x)/6.2)**1.55
            height=.33+k*rng.uniform(1.12,2.56)
            facet(x,-.41-height*.5,(j-1)*1.05,rng.uniform(.56,1.12),height,1.16,
                  [abyss,shale,slate,rock],rng.uniform(-18,18)+x*2.8)
    # Deep blue in the sockets, clear exposed crystal faces near the tips.
    for s in [-1,1]:
        for j in range(9):
            x=s*(.34+j*.30)
            h=(1-abs(x)/4.4)*rng.uniform(1.03,2.41)
            facet(x,-1.77-h*.32+.20*abs(x),rng.uniform(.45,1.18),rng.uniform(.36,.72),h,.75,
                  [blue,ocean,ice,azure,opal],180+x*8+rng.uniform(-12,12),True,6)
        for j in range(7):
            x=s*(1.12+j*.229)
            h=rng.uniform(.67,1.44)
            facet(x,-2.22+j*.109,1.13,.44,h,.5,
                  [blue,ice,azure,opal],180+x*9+rng.uniform(-16,16),True,5)
    for x,shift,h,w in [(-.28,-9,1.07,.42),(.31,15,1.31,.61),(-.8,21,.86,.53)]:
        facet(x,-2.76,1.007,w,h,.69,[ocean,blue,ice,opal],180+shift,True,6)
    part='Gantry'
    ledge(6.83,-.324,.29,1.85,-2.1,.87,black,.057,.22)
    ledge(6.58,-.582,.078,1.8,-2.17,.86,brass,.023,.03)
    ledge(6.44,-.646,.25,1.75,-2.03,.79,shale,.025,.14)
    ledge(6.29,-.899,.084,1.69,-1.95,.77,patina,.017,.05)
    for s in [-1,1]:
        for j,(x0,x1) in enumerate([(1.11,2.69),(2.72,4.46),(4.49,5.91)]):
            dy=.08*j
            prism([(s*x,y+dy) for x,y in [(x0,-.51),(x1,-.51),(x1,-.82),(x1-.22,-1.04),(x0+.17,-1.04),(x0,-.86)]],1.785,.34,steel,black)
            prism([(s*x,y+dy) for x,y in [(x0+.055,-.558),(x1-.062,-.558),(x1-.064,-.78),(x1-.23,-.951),(x0+.215,-.951),(x0+.055,-.816)]],1.973,.046,black)
            for off,w,mat in [(0,.096,brass),(.134,.025,patina)]:
                pts=[(x0-.03,-.725-off),(x0+.19,-.725-off),(x0+.36,-.85-off),(x1-.135,-.85-off),(x1+.03,-.712-off)]
                for (x,y),(u,v) in zip(pts,pts[1:]):
                    for delta,r,col in [(0,w,mat),(.041,w*.39,heat)]:
                        bar((s*x,y+dy),(s*u,v+dy),2.019+delta,r,.049,col)
            for i in range(6):
                box(s*(x0+.45+i*.127),-.658+dy,2.035,.069,.112,.056,copper,.008,-22*s)
        for x in [1.3,2.705,4.48,5.98]:
            z=2.042 if x<5.95 else 1.61
            box(s*x,-.73,z,.26,.646,.39,brass,.085,7*s)
            box(s*x,-.73,z+.203,.175,.542,.05,copper,.046,7*s)
            for y in [-.88,-.58]:
                disc(s*x,y,z+.237,.061,.09,gold,8)
                disc(s*x,y,z+.293,.029,.04,black,6)
        for j in range(6):
            l=1.22+j*.694
            e=l+.58
            y0=-1.94+j*.189;y1=y0+.32
            p=[(s*l,y0),(s*e,y1),(s*(e+.07),-.94),(s*(l-.13),-.86)]
            prism(p,1.38,.58,slate if j%2 else shale,abyss)
            bar(p[0],p[1],1.744,.143,.158,steel)
            bar(p[0],p[1],1.844,.044,.063,brass)
            if j<5:
                bar((s*(l+.11),y0+.17),(s*(l+.3),-.925),1.769,.095,.08,patina)
        # Massive paired diagonal supports converge on the gimbal.
        for i in range(3):
            a=(s*(.52+i*.032),-2.51+i*.195)
            b=(s*(2.74+i*.31),-1.1+i*.06)
            bar(a,b,1.43-i*.18,.25,.27,brass if i==0 else steel)
            bar(a,b,1.585-i*.18,.126,.045,copper if i==0 else black)
        for j in range(11):
            box(s*(.98+j*.127),-2.04+j*.083,1.66,.061,.122,.08,heat if j%4==0 else steel,.006,-s*50)
        for j in range(3):
            x=s*(2.83+j*.804)
            y=-1.345+j*.13
            box(x,y,1.705,.32,.34,.28,black,.04,45)
            box(x,y,1.784,.268,.272,.18,brass,.04,45)
            disc(x,y,1.897,.148,.083,steel,10)
            disc(x,y,1.95,.073,.053,heat,10)

    # Bronze astronomical regulator. Separate polygon rings with bevel lips,
    # inscribed tick marks and six floating pieces of the outer iris.
    part='Orrery'
    y=-1.53
    disc(0,y,1.75,1.19,.75,black,48)
    for r,ri,z,t,col in [(1.27,1.09,2,.25,shale),(1.16,1.07,2.155,.061,brass),
                          (1.062,.97,2.155,.08,steel),(.963,.82,2.17,.115,copper),
                          (.916,.86,2.241,.033,heat),(.806,.52,2.21,.083,black),
                          (.522,.396,2.255,.104,gold),(.46,.42,2.328,.062,copper),
                          (.379,.292,2.35,.083,aqua),(.29,.06,2.34,.082,blue)]:
        arc(0,y,z,ri,r,t,col)
    for i in range(8):
        a=45*i
        arc(0,y,2.18,1.113,1.286,.21,steel if i%2 else patina,a+3,a+41)
        arc(0,y,2.297,1.174,1.229,.041,gold,a+7,a+37)
        arc(0,y,2.224,.987,1.062,.042,ocean,a+.5,a+38)
        arc(0,y,2.263,.591,.785,.15,azure if i%2 else ocean,a+4,a+41)
        arc(0,y,2.36,.675,.729,.048,aqua,a+4,a+33)
        ang=radians(a)
        x1,y1=cos(ang),sin(ang)
        box(x1*1.082,y+y1*1.082,2.34,.255,.181,.188,copper,.049,a)
        disc(x1*1.08,y+y1*1.08,2.46,.063,.07,gold,8)
        box(x1*.565,y+y1*.565,2.362,.215,.113,.042,brass,.03,a)
    for i in range(48):
        a=tau*i/48
        box(.853*cos(a),y+.853*sin(a),2.347,.122 if i%3==0 else .047,.024,.04,gold,.0,i*7.5)
    for i in range(12):
        a=tau*i/12
        def p(r,t,z):
            return (r*cos(t),y+r*sin(t),z)
        m(opal if i%2 else aqua,[p(.365,a,2.395),p(.365,a+tau/12,2.395),p(.153,a+.29,2.57)],[(0,1,2)])
        m(ice if i%2 else opal,[p(.153,a+.29,2.57),p(.153,a+.29+tau/12,2.57),p(.365,a+tau/12,2.395)],[(2,1,0)])
    disc(0,y,2.572,.157,.085,aqua,12)
    box(0,y,2.637,.163,.163,.034,bone,0,45)

    part='Chains'
    for x,z,n in [(-4.43,1.32,14),(4.57,.9,9),(-4.09,.82,7)]:
        disc(x,-1.065,z,.213,.13,brass)
        for j in range(n):
            pos=-1.17-j*.165
            k=x+.031*sin(j*.39)
            for i in range(12):
                u,v=tau*i/12,tau*(i+1)/12
                w=.055 if j%2 else .025
                bar((k+cos(u)*w,pos+.114*sin(u)),(k+cos(v)*w,pos+.114*sin(v)),z,.024,.036,brass if j%3==0 else copper)
        if n!=14:
            box(x,pos-.22,z,.216,.216,.13,brass,.015,45)
            box(x,pos-.22,z+.084,.125,.125,.06,aqua,.012,45)

def temples():
    global part
    part='WestRuin'
    # A fallen solar gate cast into the rock on the far side of the lane.
    for s in [-1,1]:
        for i in range(28):
            x=s*rng.uniform(1.87,6.34)
            size=rng.uniform(.23,.78)
            facet(x,.062,-1.99+rng.uniform(-.15,.48),size,.8*size,.62,
                  [clay,ash,cream,slate],rng.uniform(-47,47))
    x,y,z=-4.1,-.09,-2.35
    for i in range(18):
        a=14+i*8.76
        r=1.55+rng.uniform(-.056,.067)
        if i in (4,5,6,13):continue
        arc(x,y,z,1.05,r,.76,rng.choice([cream,ash,bone]),a+.53,a+8.5,4)
        arc(x,y,z+.39,1.14,1.45,.076,clay,a+1,a+8,4)
        arc(x,y,z+.455,1.17,1.415,.094,cream,a+1.8,a+7.4,4)
    arc(x,y,z+.21,.97,1.07,.32,copper,4,129)
    arc(x,y,z+.395,.976,1.02,.076,heat,14,129)
    for i in range(7):
        s=.65+.087*i
        a=(-5.59+i*.22,.16+i*.194)
        box(*a,-2.06,s,.358,.66,cream if i%2==0 else ash,.042,-41)
        box(*a,-1.703,s*.78,.275,.059,clay,.033,-41)
        box(*a,-1.662,s*.62,.25,.038,ash,.022,-41)
    for dx in [-.168,.168]:
        bar((-5.361+dx,.282-dx),(-4.182+dx,1.346-dx),-1.613,.046,.036,copper)
    for j in range(4):
        dx,dy=-5.26+j*.301,.36+j*.266
        box(dx,dy,-1.586,.25,.25,.079,brass,.012,42)
        box(dx,dy,-1.533,.181,.181,.051,ocean,.009,42)
        box(dx,dy,-1.501,.102,.102,.036,gold,.007)
    for j in range(3):
        h=.64-j*.155
        box(-6+.129*j,h*.5,-1.81,.649,h,.62,ash,.065)
    part='EastSpring'
    for i in range(5):
        x=4.58+i*.31
        h=[.86,1.91,1.76,1.4,.46][i]
        box(x,h*.5,-2.17,.317,h,.53,ash,.034,-9)
        box(x+.066,h*.5+.05,-1.886,.197,h*.87,.081,cream,.013,-9)
        if i in [1,2,3]:
            box(x+.082,h*.5+.15,-1.811,.045,h*.72,.052,gold,.012,-9)
    # Kyanite seams, never in front of a fighter.
    for j in range(25):
        x=rng.uniform(2.6,4.84)
        h=rng.uniform(.53,1.94)*(1-.32*abs(x-3.71))
        facet(x,h*.385,-1.79+rng.uniform(-.29,.12),rng.uniform(.2,.43),h,.42,
              [blue,azure,ice,opal],rng.uniform(-41,20),True,6)
    for j in range(12):
        x=rng.uniform(2.19,4.0)
        facet(x,.098,-1.51,.247,rng.uniform(.23,.69),.31,[blue,ice,opal],rng.uniform(-42,33),True,6)
    # Two red wind pennants fixed to a finial. Wind applied in the URP shader.
    for i in range(2):
        part='Pennants'
        x=5.61+i*.32
        h=2.12-i*.39
        box(x,h/2,-2.07,.044,h,.056,copper)
        box(x,h,-2.07,.142,.142,.135,gold,.009,45)
        for j in range(16):
            def pos(k,v):
                u=k/16
                return (x+(.893-i*.235)*u,h-.126-v*(.373-i*.083)*(1-u*.7)-.13*sin(u*5)-u*.238,
                        -2.069+.124*sin(u*7)*u)
            for t,b,col in [(0,.111,gold),(.111,.901,red),(.901,1,brass)]:
                m(col,[pos(j,b),pos(j+1,b),pos(j+1,t),pos(j,t)],[(0,1,2,3)])

def platforms():
    global part
    for s in (-1,1):
        part='Balcony_L' if s<0 else 'Balcony_R'
        x=s*3.7;z=-1.39;y=3.1+z*tan(radians(10))
        pts=[(x+u,y+v) for u,v in [(-1.6,0),(1.6,0),(1.56,-.125),(1.08,-.282),(.61,-.282),
            (.32,-.404),(-.32,-.404),(-.61,-.282),(-1.08,-.282),(-1.56,-.125)]]
        prism(pts,z,1.2,black,slate)
        box(x,y-.018,z,3.2,.057,1.31,cream,.016)
        box(x,y-.071,z+.609,3.18,.039,.077,brass,.008)
        box(x,y-.066,z+.66,3.10,.013,.018,heat)
        for side in (-1,1):
            j=x+side*.87
            bar((j-side*.43,y-.222),(j+side*.29,y-.222),z+.662,.051,.09,gold)
            bar((j+side*.29,y-.222),(j+side*.524,y-.137),z+.662,.05,.09,gold)
            for k in range(6):
                box(x+side*(.423+k*.114),y-.147,z+.682,.062,.063,.062,aqua if k%3==0 else patina,0,36)
            for k in range(3):
                box(x+side*(1.27+k*.124),y+.009,z,.053,.02,1.33,copper)
        for r,col,t in [(.258,brass,.67),(.213,ocean,.702),(.172,gold,.738),(.133,blue,.762)]:
            arc(x,y-.164,z+t,r*.54,r,.068,col,180,360,24)
        box(x,y-.213,z+.84,.142,.142,.085,aqua,.009,45)

def build():
    buckets.clear()
    rng.seed(77062)
    paving()
    hull()
    platforms()
    temples()
    runpy.run_path(str(HERE/'garden.py'))['dress'](mesh)

def material(name):
    kind,hexcode=name.split('_')
    col=[((int(hexcode[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4)]+[1]
    mat=bpy.data.materials.new(name)
    mat.diffuse_color=col
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    links=mat.node_tree.links
    bsdf=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
    bsdf.inputs['Base Color'].default_value=col
    bsdf.inputs['Roughness'].default_value={'Metal':.31,'Glass':.18,'Enamel':.26}.get(kind,.72)
    if kind in ['Metal','Glass','Enamel']:
        bsdf.inputs['Metallic'].default_value={'Metal':.66,'Glass':.19,'Enamel':.27}[kind]
    if kind in ['Flux','Fire','Glass']:
        bsdf.inputs['Emission Color'].default_value=col
        bsdf.inputs['Emission Strength'].default_value=.285 if kind=='Glass' else 3.8
    if kind in ['Rock','Stone','Metal','Enamel']:
        noise=nodes.new('ShaderNodeTexNoise')
        tex=nodes.new('ShaderNodeTexCoord')
        noise.location=(-620,40);tex.location=(-840,40)
        links.new(tex.outputs['Object'],noise.inputs['Vector'])
        noise.inputs['Scale'].default_value=4.4 if kind=='Rock' else 9
        noise.inputs['Detail'].default_value=6
        noise.inputs['Roughness'].default_value=.67
        ramp=nodes.new('ShaderNodeValToRGB')
        ramp.location=(-359,190)
        for element,factor,pos in zip(ramp.color_ramp.elements,[.41,1.24],[.26,.71]):
            element.position=pos
            element.color=[c*factor for c in col[:3]]+[1]
        links.new(noise.outputs['Fac'],ramp.inputs[0])
        links.new(ramp.outputs[0],bsdf.inputs['Base Color'])
        bump=nodes.new('ShaderNodeBump')
        bump.location=(-305,-159)
        bump.inputs['Strength'].default_value=.35
        bump.inputs['Distance'].default_value=.017 if kind in ('Metal','Enamel') else .055
        links.new(noise.outputs['Fac'],bump.inputs['Height'])
        links.new(bump.outputs[0],bsdf.inputs['Normal'])
    return mat

def layout(scene,out,objects):
    # Pack the sky into the .blend, never into an FBX.
    sky=bpy.data.meshes.new("Sky canvas")
    sky.from_pydata([(-11.2,0,-6.3),(11.2,0,-6.3),(11.2,0,6.3),(-11.2,0,6.3)],[],[(0,1,2,3)])
    uv=sky.uv_layers.new(name="UVMap")
    for i,v in enumerate([(0,0),(1,0),(1,1),(0,1)]):uv.data[i].uv=v
    obj=bpy.data.objects.new('Distant waterfalls',sky)
    scene.collection.objects.link(obj)
    obj.visible_shadow=False
    obj.visible_diffuse=False
    objects.append(obj)
    bg=bpy.data.materials.new('Cataracts')
    bg.use_nodes=True
    n=bg.node_tree.nodes; l=bg.node_tree.links
    tex=n.new('ShaderNodeTexImage')
    tex.image=bpy.data.images.load(str(Path(out).parent/'Caldera'/'Cataracts.png'),check_existing=False)
    tex.image.pack()
    emit=n.new('ShaderNodeEmission')
    emit.inputs['Strength'].default_value=1.51
    l.new(tex.outputs['Color'],emit.inputs[0])
    l.new(emit.outputs[0],next(node for node in n if node.type=='OUTPUT_MATERIAL').inputs['Surface'])
    sky.materials.append(bg)
    cam=bpy.data.cameras.new('Stage camera')
    cam.type='ORTHO'
    cam.ortho_scale=21.13
    scene.camera=bpy.data.objects.new('Stage camera',cam)
    objects.append(scene.camera)
    scene.collection.objects.link(scene.camera)
    scene.camera.location=(0,-28,5.28)
    scene.camera.rotation_euler=(radians(80),0,0)
    obj.parent=scene.camera
    obj.location=(0,0,-48)
    obj.rotation_euler=(-pi/2,0,0)
    scene.world=bpy.data.worlds.new('High noon')
    scene.world.color=(.43,.57,.83)
    for name,sun,pos,power,color in [('Afternoon',True,(-9,-6,13),3.7,(1,.862,.65)),('Rim',False,(5,2,5),980,(.42,.77,1)),('Bounce',False,(-1,-4,-4),164,(.24,.65,1))]:
        light=bpy.data.lights.new(name,'SUN' if sun else 'AREA')
        light.energy=power; light.color=color
        if sun: light.angle=radians(8)
        else: light.size=5
        lamp=bpy.data.objects.new(name,light)
        scene.collection.objects.link(lamp)
        objects.append(lamp)
        lamp.location=pos
        lamp.rotation_euler=(-V(pos)).to_track_quat('-Z','Y').to_euler()
    scene.render.engine='CYCLES'
    scene.cycles.samples=24
    scene.cycles.use_denoising=True
    scene.cycles.max_bounces=3
    scene.render.resolution_x=1920
    scene.render.resolution_y=1080
    scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG'
    scene.render.filepath='//../docs/port07/Blender.png'
    return tex.image,bg

def export_port(output_dir,save=False):
    build()
    scene=bpy.data.scenes.new('Caldera | The Orrery')
    old=bpy.context.window.scene if bpy.context.window else None
    if old: bpy.context.window.scene=scene
    objects=[]; materials={}
    try:
        with bpy.context.temp_override(scene=scene,view_layer=scene.view_layers[0]):
            for group,(vs,fs,ms) in buckets.items():
                data=bpy.data.meshes.new(group)
                data.from_pydata(vs,[],fs)
                slots={}
                for name in dict.fromkeys(ms):
                    if name not in materials:
                        materials[name]=material(name)
                    slots[name]=len(slots)
                    data.materials.append(materials[name])
                data.polygons.foreach_set('material_index',[slots[name] for name in ms])
                data.validate()
                data.update()
                obj=bpy.data.objects.new(group,data)
                scene.collection.objects.link(obj)
                objects.append(obj)
            scene.view_layers[0].update()
            for file in ['Port','Horizon']:
                for obj in objects:
                    behind=obj.name in ['WestRuin','EastSpring','Pennants']
                    obj.select_set(behind==(file=='Horizon'))
                path=str(Path(output_dir)/(file+'.fbx'))
                status=bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_UNITS',add_leaf_bones=False,bake_anim=False)
                if 'FINISHED' not in status:raise RuntimeError(status)
            print("Port 07",len(objects),"groups",len(materials),"materials",sum(len(f)-2 for _,fs,_ in buckets.values() for f in fs),"triangles")
            if save:
                # Standalone background process only, never save the user's working file.
                assert bpy.app.background and bpy.context.window
                for other in list(bpy.data.scenes):
                    if other!=scene:bpy.data.scenes.remove(other)
                layout(scene,output_dir,objects)
                for area in bpy.context.screen.areas:
                    if area.type=='VIEW_3D':
                        area.spaces.active.region_3d.view_perspective='CAMERA'
                        area.spaces.active.overlay.show_overlays=False
                        area.spaces.active.shading.color_type='MATERIAL'
                bpy.context.preferences.filepaths.save_version=0
                bpy.ops.wm.save_as_mainfile(filepath=str(HERE/'Port07.blend'))
                if '--render-stage' in __import__('sys').argv:
                    bpy.ops.render.render(write_still=True)
                    # Inspection angle is an additional still only. The saved
                    # Blender file always opens on the main gameplay view.
                    cam=scene.camera
                    cam.location=(11,-25,11.25)
                    cam.rotation_euler=(V((0,0,-.16))-cam.location).to_track_quat('-Z','Y').to_euler()
                    cam.data.ortho_scale=16.72
                    scene.render.filepath='//../docs/port07/Structure.png'
                    bpy.ops.render.render(write_still=True)
    finally:
        if not save:
            if old:bpy.context.window.scene=old
            for o in objects:
                d=o.data
                bpy.data.objects.remove(o,do_unlink=True)
                if not d.users:bpy.data.meshes.remove(d)
            bpy.data.scenes.remove(scene)
            for mat in materials.values():
                if not mat.users:bpy.data.materials.remove(mat)

if __name__=='__main__' and bpy.app.background:
    export_port(HERE.parent/'Assets'/'Resources'/'Models',save=True)
