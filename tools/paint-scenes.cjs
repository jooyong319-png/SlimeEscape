// Regenerate the two framings of each landscape with Node + @napi-rs/canvas 0.1.100.
// Unity loads the PNG streams as TextAssets so the WebGL data file keeps PNG compression.
'use strict'
const { createCanvas } = require('@napi-rs/canvas')
const fs = require('node:fs'), path = require('node:path')
const dest = path.join(__dirname, '../game/Assets/Resources/Scenery')
fs.mkdirSync(dest, { recursive: true })
let c, W, H, S, tall, seed
const pi = Math.PI, tau = 2*pi
const rand = () => (seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296
const range = (a,b) => a + (b-a)*rand()
function stops(g, colors) {
  colors.forEach((color,i) => g.addColorStop(i/(colors.length-1),color))
  return g
}
function grad(top,bot,...colors) { return stops(c.createLinearGradient(0,top,0,bot),colors) }
function box(color,x,y,w,h) { c.fillStyle=color; c.fillRect(x,y,w,h) }
function poly(color,...p) {
  c.fillStyle=color; c.beginPath()
  for(let i=0;i<p.length;i+=2) c.lineTo(p[i],p[i+1])
  c.closePath(); c.fill()
}
function stroke(color,width,...p) {
  c.strokeStyle=color; c.lineWidth=width; c.beginPath()
  for(let i=0;i<p.length;i+=2) c.lineTo(p[i],p[i+1])
  c.stroke()
}
function oval(color,x,y,w,h=w,r=0) {
  c.fillStyle=color; c.beginPath(); c.ellipse(x,y,w,h,r,0,tau); c.fill()
}
function light(color,x,y,r) {
  const g=stops(c.createRadialGradient(x,y,0,x,y,r),[color+'99',color+'36',color+'00'])
  box(g,x-r,y-r,2*r,2*r)
}
function local(x,y,s,a,draw) {
  c.save(); c.translate(x,y); c.rotate(a); c.scale(s,s); draw(); c.restore()
}
function sides(draw) {
  draw(0)
  c.save(); c.translate(W,0); c.scale(-1,1); draw(1); c.restore()
}
function shard(x,y,h,w,angle,a,b,d) {
  local(x,y,1,angle,()=>{
    poly(a,-w,0,-w*.75,-h*.73,0,-h,w,-h*.79,w*.84,0)
    poly(b,-w*.75,-h*.73,0,-h,w,-h*.79,w*.16,-h*.61)
    poly(d,w*.16,-h*.61,w,-h*.79,w*.84,0,w*.1,0)
    stroke(b,1.2,w*.16,-h*.62,w*.1,-h*.28)
  })
}
function cluster(x,y,s,ice){
  const colors=ice?['#406a85','#96c4d6','#264762']:['#245163','#558484','#163344']
  light(ice?'#477eaa':'#265256',x,y-20*s,s*88)
  for(let i=-2;i<=2;i++)shard(x+i*s*9,y,s*(i?range(21,54):73),s*range(5,11),i*.32,...colors)
}
// Cut stone rings echo the working portals at architectural scale.
function arch(x,y,r,violet){
  local(x,y,r/100,0,()=>{
    for(let i=0;i<16;i++){
      if(i===3||i===11)continue
      local(0,0,1,i*pi/8,()=>{
        const col=violet?'#514d78':'#73675e'
        poly('#202637',-20,-112,20,-112,15,-79,-15,-79)
        poly(col,-19,-111,19,-111,15,-84,-15,-84)
        poly('#33344b',-16,-107,16,-107,14,-86,-14,-86)
        const rune=violet?'#c2a2ff91':'#ebc8919d'
        stroke(rune,2,-8,-103,0,-90,8,-103)
        if(i%2===0) stroke(rune,2,0,-105,0,-99)
      })
    }
  })
}
function pier(x,y,w,h,ruin,ice){
  local(x,y,w/64,0,()=>{
    const end=h*64/w
    box('#171f30',-30,6,60,end)
    box(ice?'#355872':'#394259',-26,6,52,end)
    box('#182130',-27,6,11,end)
    box('#ffffff18',21,6,4,end)
    for(let i=0;i<3;i++)box('#12192d8a',-13+i*11,22,6,Math.max(0,end-30))
    if(ruin){
      poly('#1a2332',-30,5,-31,-22,-8,-12,1,-19,23,-8,30,14,-30,15)
      stroke('#72798a',3,-31,-22,-8,-12,1,-19,23,-8,30,11)
    }else{
      for(let i=0;i<3;i++) {
        box('#1b2233',-42+i*4,i*9-3,84-i*8,11)
        box('#536178',-41+i*4,i*9-3,82-i*8,3)
      }
    }
    for(let y=60;y<end;y+=range(55,89)) stroke('#171e2c',3,-28,y,8,y,16,y+4,27,y+3)
  })
}
function tendril(x,y,len,clr,leaves) {
  let a=x
  for(let i=0;i<len;i+=9){
    const b=x+5*Math.sin(.035*i+x)
    stroke(clr,2,a,y+i,b,y+i+10)
    if(leaves && rand()>.25){
      const d=rand()>.5?1:-1
      oval(clr,b+4*d,y+i+9,7,2.8,-d*.65)
    }
    a=b
  }
}
function ridges(horizon,amp,phase,color,teeth=false) {
  const pts=[0,H]
  for(let i=0;i<=160;i++){
    const x=i/160
    const y=horizon+amp*(.7*Math.sin(x*10+phase)+.27*Math.cos(x*22+phase)+.15*Math.sin(x*33)+range(-.045,.045))
    pts.push(x*W,y)
    if(teeth && rand()<.65){
      const h=range(.015,.07)*H
      poly(color,x*W-h*.24,y+5,x*W,y-h,x*W+h*.24,y+5)
    }
  }
  poly(color,...pts,W,H)
}
// From darkest to nearest to daylight. The palette of interactive objects is independent.
const strata = {
  depths:['#0a1224','#234252','#112333','#09121d','#111e30'],
  frost:['#162942','#5a9db0','#274963','#0d1f35','#233d56'],
  fault:['#261f2a','#876356','#493846','#171824','#2d2532'],
  shrine:['#19162e','#665887','#302e51','#100e21','#26233d'],
  vault:['#231f31','#98734d','#534554','#171b2a','#383040'],
  garden:['#384961','#a5b8af','#446078','#182433','#2c4050'],
  dawn:['#5c7996','#ffe7ae','#687d92','#253142','#3a485d'],
  night:['#0d1832','#44619c','#2b3457','#0b1227','#1d223f']
}
function cavern(name,id) {
  const [sky,haze,far,ink,rock]=strata[name]
  const ice=name==='frost', rune=name==='shrine'||name==='night', open=name==='garden'||name==='dawn'
  box(grad(0,H,sky,haze,far),0,0,W,H)
  ridges(H*.58,H*.22,1+id,far,true)
  sides(side=>{
    const x=W*(side ? .115 : .075),y=H*(side ? .55 : .43)
    if (open){
      light('#ffe7aa',W*.20,H*.13,S*.51)
      for(let j=0;j<4;j++){
        const dx=range(.05,.4)*W, f=range(.008,.073)*W
        poly(grad(0,H*.8,'#fff2bc62','#fff4bf00'),dx,0,dx+f,0,dx+f-S*.36,H,dx-S*.4,H)
      }
    }
    if (id>=2) {
      if(name==='vault') arch(x + (tall ? .13*W : 0), tall ? (side ? .78 : .20)*H : y-.08*H, S*.153, rune)
      if(open || name==='vault') {
        const z=tall?W*.20:W*.101
        c.beginPath(); c.arc(z*1.4,H*.44,z*.98,pi,2*pi)
        c.strokeStyle='#2733408f';c.lineWidth=S*.044;c.stroke()
        for(const xx of [z*.42,z*2.38]) box('#2733408f',xx-S*.022,H*.439,S*.044,H*.44)
      }
      pier(x*.7, H*(side ? .51 : .38), S*.084,H*.53,name!=='vault',ice)
      pier(x+S*.105,H*(side ? .68 : .63),S*.054,H*.51,true,ice)
    }
    if(id<=1) {
      for(let j=0;j<16;j++){
        const xx=W*rand()*.42, hh=H*range(.18,.68)
        poly(far,xx-46,H,xx-15,H-.7*hh,xx,H-hh,xx+12,H-.86*hh,xx+22,H-.53*hh,xx+44,H)
      }
    }
    // Light mist at the base of the distant columns.
    light(haze, W*.14,H*.68,S*.28)
  })
  if(id<=1) {
    box(grad(H*.72,H*.94,far,ink),0,H*.72,W,H*.28)
    for(let k=0;k<92;k++)box('#b4e7ff1f',W*rand(),H*range(.723,.9),S*range(.005,.065),range(.6,2))
  }
  for(let pass=0;pass<2;pass++){
    const face=pass?ink:rock
    sides(side=>{
      const y0=range(.59,.71)*H+pass*.16*H, x0=range(.095,.21)*W-pass*W*.08
      const points=[0,H,0,y0]
      for(let j=0;j<7;j++){
        const x=x0*j/6,y=y0+j*range(.025,.048)*H
        points.push(x,y,x+W*.028,y+H*range(0,.025))
      }
      poly(face,...points,x0+W*.12,H)
      if(!pass && (ice||!id))cluster(.062*W,y0+H*.096,S/540,ice)
      const cap=H*((open ? .09 : .18)+range(-.04,.05)-.09*pass)
      for(let j=0;j<14;j++){
        const x=j*W/26
        const y=cap+(1-j/13)*H*.10+range(-.02,.015)*H
        const h=S*range(.022,open ? .09 : .17)*(1-j/17)
        const w=W*range(.019,.065)
        poly(face,x-w*1.8,0,x+w*1.45,0,x+w,y-h*.28,x+w*.18,y+h*.69,x-w*.26,y+h*.49,x-w,y)
        if(!pass && ice) shard(x,y+h*.20,h*.99,w*.34,pi+.05,'#335673','#88b5c6','#4e8097')
        if(!pass && open && j<6)tendril(x,y,h+S*range(.12,.31),face,true)
        if(!pass && name==='fault'&&j%3===1) {
          stroke(ink,2,x,y-5,x,y+h*1.5)
          poly(rock,x,y+h*1.5,x+12,y+h*1.6,x-5,y+h*1.75,x-8,y+h*1.55)
        }
      }
      if(pass){
        poly(ink,0,0,.05*W,0,.075*W,.24*H,.041*W,.39*H,.031*W,.62*H,.064*W,.78*H,.13*W,H,0,H)
        if(open) for(let j=0;j<9;j++)tendril(range(0,W*.15),0,range(.22,.50)*H,ink,true)
        if(ice||!id)cluster(W*.044,H*.91,S/800,ice)
        if(rune && tall && side)arch(W*.31,H*.84,S*.17,true)
      }
    })
    ridges((pass ? .965 : .911)*H,.046*H,id+pass,face)
  }
  if (rune) {
    sides(side=>{
      const x = W*(side ? .083 : .116), y=H*(side ? .41 : .31)
      light(name==='night'?'#3e69a8':'#684995',x,y,S*.157)
      arch(x,y,S*.107,true)
    })
  }
  if (open) {
    light('#ffe6a6',W*.89,H*.22,.25*S)
    poly(grad(0,H*.66,'#ffe8ae55','#ffe8ae00'),W*.82,0,W*.93,0,W*.6,H*.78,W*.45,H*.78)
  }
  if (rune) {
    for(let j=0;j<80;j++){
      const x=rand()*W, y=rand()*H
      oval('#e2dcff73',x,y,range(.45,1.6))
    }
  }
  // Keep the margins quieter than food, switches, ice and door rims.
  box(grad(0,H,'#05081881','#0a10243f','#060b176b'),0,0,W,H)
  const v=stops(c.createLinearGradient(0,0,W,0),['#080d1960','#050a1211','#050a1211','#080d1960'])
  box(v,0,0,W,H)
}
function meadow(){
  const sx=W*.68,sy=H*.29
  box(grad(0,H*.63,'#60b5d2','#b5e6dd','#ffe4ad','#ffca93'),0,0,W,H)
  light('#fff4c1',sx,sy,S*.46)
  // The game draws the sun here as a circle at every screen aspect ratio.
  // Flat-bottomed cloud banks, warm edges on the sun side.
  for(let i=0;i<12;i++){
    let x=W*rand(),y=range(.06,.42)*H,r=S*range(.02,.063)
    if(Math.abs(x-sx)<S*.14)continue
    for(let k=-3;k<4;k++){
      const h=r*range(.35,1)*(1-Math.abs(k)*.16)
      oval('#fff4cfab',x+k*r*.61,y-h*.38,r*.88,h*.61)
    }
    oval('#fff2d0',x,y,r*3,.095*r)
    oval('#fff3d895',x+r,y+.27*r,r*1.7,.048*r)
  }
  // Distant backs of the mountains in haze; a small valley opening to water.
  for(let i=0;i<3;i++){
    const shade=['#b8bbc2','#839fa6','#598e91'][i], hi=['#f1d1b1','#c7cfbe','#89b8ab'][i]
    const path=[0,H]
    for(let k=0;k<=30;k++){
      const x=W*k/30, y=H*(.465+.048*i-.21*Math.abs(k/30-.59)+.043*Math.sin(k*.57+2*i)+range(-.028,.016))
      path.push(x,y)
    }
    poly(shade,...path,W,H)
    for(let j=2;j<path.length-4;j+=2){
      let [x0,y0,x1,y1,x2,y2]=path.slice(j,j+6)
      if(y1<y0&&y1<y2)poly(hi,x1,y1,x2,y2,x1+(x2-x1)*.32,y2+H*.013,x1+(x2-x1)*.54,y1+H*.06)
    }
  }
  box(grad(.52*H,.66*H,'#ffe9b5','#9ad7c4','#63989c'),0,H*.52,W,H*.24)
  for(let k=0;k<106;k++) oval('#fffbcc92',W*range(.17,.92),H*range(.522,.635),range(1,S*.06),range(.4,1.6))
  sides(side=>{
    for(let j=0;j<3;j++){
      const tint=['#58877e','#387673','#296560'][j]
      const points=[0,.68*H]
      for(let k=0;k<=30;k++){
        const t=k/30, x=W*t*(.42-j*.023+(side ? .035 : 0)), y=H*(.405+j*.062+t*.135+Math.sin(3*t+side+j)*.029)
        points.push(x,y)
        const h=S*range(.025,.135)
        box(tint,x-.032*h,y-.63*h,.064*h,.70*h)
        for(let a=0;a<3;a++){
          const branch=h*(.245-a*.042)
          poly(tint,x-branch,y-a*h*.245,x,y-h*.55-a*h*.25,x+branch,y-a*h*.245)
        }
      }
      poly(tint,...points,.58*W,H*.68)
    }
  })
  ridges(H*.64,.029*H,2,'#659865')
  ridges(H*.66,.023*H,5,grad(H*.62,H,'#e5e885','#b7d66c','#5aab72','#327564'))
  const field=grad(H*.76,H,'#fff5a850','#faf6c508')
  poly(field,0,H*.74,W,H*.68,W,H*.87,0,H*.9)
  for(let k=0;k<430;k++){
    let x=W*rand(),y=H*range(.68,1),w=S*range(.001,.014)
    oval(rand()>.5?'#326a502e':'#ffffb24a',x,y,w*1.8,w*.26)
  }
  // Left cave mouth with roots and a grassy ledge; on the right an old spreading tree.
  poly('#335455',0,H*.89,0,H*.04,.083*W,.085*H,.161*W,.37*H,.143*W,.58*H,.19*W,.7*H,.216*W,.88*H)
  oval('#1b3036',0,H*.84,.133*W,.285*H)
  poly('#163238',0,H*.89,0,H*.32,.071*W,.4*H,.089*W,.536*H,.047*W,.62*H)
  poly('#213c43',W,H*.87,.92*W,.73*H,.954*W,.48*H,.875*W,.21*H,.76*W,.14*H,.82*W,.124*H,.927*W,.18*H,W,0)
  stroke('#274d4a',S*.026,W,H*.41,.896*W,H*.294,.8*W,H*.315)
  for(let side=0;side<2;side++){
    const x0=side?W:0, d=side?-1:1
    for(let j=0;j<7;j++){
      let x=x0+d*W*range(.01,.22), y=H*range(.04,.24)
      if(side && Math.abs(x-sx)<.19*W)y*=.50
      tendril(x,y,H*range(.047,.21),'#397458',true)
    }
    for(let layer=0;layer<3;layer++){
      const col=['#9dbd53','#508b4a','#24594b'][layer]
      for(let k=0;k<85;k++){
        const a=range(0,pi*.5),r=range(.65,1.1)*(1-.145*layer)
        const x=x0+d*W*(side ? .23 : .325)*Math.cos(a)*r, y=H*(side ? .235 : .295)*Math.sin(a)*r
        const size=S*range(.032,.079)
        oval(col,x,y,size*1.24,size,range(-.6,.6))
        for(let j=0;j<7;j++)oval(col,x+range(-1.5,1.5)*size,y+range(-1,1)*size,size*.34,size*.17,range(-.8,.8))
      }
    }
    if(side) oval('#2a674c',W,H*.807,W*.158,H*.124)
    for(let j=0;j<45;j++){
      let x=x0+d*W*range(0,.17),y=H*range(.675,.85)
      if(!side)y-=.16*H
      else x+=W*.019
      oval(j<25?'#508b52':'#2a674c',x,y,S*range(.012,.054),S*range(.015,.038))
    }
  }
  // Foreground blades and flowers, leaving the gathering space open.
  for(let i=0;i<510;i++){
    const x=W*rand(),edge=1-Math.sin(pi*x/W)
    const y=H*(range(.976,1.04)-edge*.095)
    const h=range(.009,.069)*S,dx=range(-.5,.5)*h
    const cl=['#397552','#245756','#518c55','#87aa52'][i%4]
    poly(cl,x-4,y,x+dx,y-h,x+5,y,x+2,y+h)
    if(i%7)continue
    const a=x+dx,b=y-h, r=S*range(.0035,.009)
    for(let j=0;j<5;j++) oval(i%3?'#ffefb8':'#ffb574',a+r*Math.cos(tau*j/5),b+r*Math.sin(tau*j/5),r*.78)
    oval('#efab43',a,b,r*.69)
  }
  for(let j=0;j<3;j++){
    const x=sx+S*[-.11,-.08,.019][j]
    poly(grad(0,H*.9,'#fff8cf60','#fff9c300'),x,H*.13,x+S*(j===1 ? .07 : .021),H*.13,x-S*.12,H*.86,x-S*.22,H*.86)
  }
  light('#fff9c1',sx,sy,S*.28)
}

for (tall of [false,true]){
  for (const [id,name] of [...Object.keys(strata),'meadow'].entries()){
    seed = 2113 + id*1231
    const large=name==='meadow'
    W=tall?(large?800:576):(large?1440:1024)
    H=tall?(large?1280:1024):(large?900:640)
    S=Math.min(W,H)
    const canvas=createCanvas(W,H)
    c=canvas.getContext('2d')
    if (large) meadow()
    else cavern(name,id)
    fs.writeFileSync(path.join(dest,name+(tall?'-tall':'')+'.bytes'),canvas.toBuffer('image/png'))
  }
}
