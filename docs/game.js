import {snapshot,checker,notation,square,white} from './rules.js'
import {grade} from './analysis.js'

const $=id=>document.getElementById(id)
const on=(id,fn)=>$(id).onclick=fn
const names={p:'pawn',r:'rook',n:'knight',b:'bishop',q:'queen',k:'king'}
const menu=[...document.querySelectorAll('nav button')]
let history=[snapshot()], selected=-1, flipped=false, reviewing=false, index=0, worker, choice=0
const live=()=>history.at(-1)
const active=()=>reviewing?history[index]:live()
let sound
function audioReady() {
  if(!window.AudioContext) return
  sound??=new AudioContext()
  if(sound.state==='suspended') sound.resume().catch(()=>{})
}
function page(id) {
  for(const el of document.querySelectorAll('main')) el.hidden=el.id!==id
  worker?.terminate()
  selected=-1
}
function highlight(i) {
  choice=i
  menu.forEach((el,k)=>el.classList.toggle('active',k===i))
}
menu.forEach((el,i)=>{
  el.onpointerenter=el.onfocus=()=>highlight(i)
})
function title() {
  page('home')
  $('play').classList.toggle('resume',history.length>1)
  $('play').ariaLabel=history.length>1?'Resume':'Local play'
  highlight(0)
}
function showBoard(review=false) {
  page('match')
  reviewing=review
  $('live').hidden=review
  $('report').hidden=!review
  $('heading').textContent=review?'GAME REVIEW':'LOCAL CHESS'
  if(review) go(history.length-1)
  else render()
}
function restart() {
  history=[snapshot()]
  flipped=false
  showBoard()
}
on('play',()=>{showBoard();audioReady()})
on('menu',title)
on('help',()=>$('guide').showModal())
for(const id of ['review','inspect','analyze']) on(id,()=>showBoard(true))
for(const id of ['return','back']) on(id,()=>showBoard())
on('reset',()=>history.length>1&&!live().result?$('confirm').showModal():restart())
on('yes',restart)
on('new',restart)
on('flip',()=>{flipped=!flipped;render()})
on('undo',()=>{
  if(history.length>1) history.pop()
  selected=-1
  render()
})
on('claim',()=>{live().result=live().claim;selected=-1;render()})
function piece(c) {
  const el=document.createElement('i')
  el.className='piece'
  el.style.backgroundPosition=('prnbqk'.indexOf(c.toLowerCase())*20)+'% '+(white(c)?0:100)+'%'
  return el
}
function play(move) {
  history.push(snapshot(history,move))
  selected=-1
  render()
  if(live().mate) finish()
}
function select(i) {
  const {moves,pos,result}=live()
  if(reviewing || result) return
  const options=moves.filter(m=>m.a===selected && m.b===i)
  if(options.length>1) {
    const dialog=$('promotion')
    dialog.querySelector('.row').replaceChildren(...options.map(m=>{
      const btn=document.createElement('button')
      btn.ariaLabel=names[m.promo]
      btn.append(piece(pos.w?m.promo.toUpperCase():m.promo))
      btn.onclick=()=>{dialog.close();play(m)}
      return btn
    }))
    dialog.showModal()
  } else if(options.length) play(options[0])
  else {
    selected=selected!==i && moves.some(m=>m.a===i)?i:-1
    render()
  }
}
function render() {
  const {pos,move,check,mate,result,moves,claim}=active()
  const board=$('board')
  const targets=new Set(moves.filter(m=>m.a===selected).map(m=>m.b))
  board.replaceChildren()
  for(let j=0;j<64;j++) {
    const i=flipped?j^7:j^56,c=pos.board[i],s=square(i),tile=document.createElement('button')
    tile.className='tile'
    tile.dataset.square=s
    tile.ariaLabel=s+(c==='.'?'':(white(c)?' White ':' Black ')+names[c.toLowerCase()])
    tile.onclick=()=>select(i)
    if((i%8+(i>>3))%2===0) tile.classList.add('dark')
    if(move && (move.a===i || move.b===i)) tile.classList.add('last')
    if(i===selected) tile.classList.add('selected')
    if(targets.has(i)) tile.classList.add('target')
    if(check && c===(pos.w?'K':'k')) tile.classList.add('checked')
    if(c!=='.') tile.append(piece(c))
    if(j%8===0) tile.insertAdjacentHTML('beforeend','<small>'+s[1]+'</small>')
    if(j>=56) tile.insertAdjacentHTML('beforeend','<small class="file">'+s[0]+'</small>')
    board.append(tile)
  }
  if(reviewing) return report()
  $('status').textContent=result || (pos.w?'White':'Black')+' to move'
  $('hint').textContent=result?'Game over':check?'Check':selected<0?'Select a piece':'Choose a destination'
  $('claim').hidden=!claim || !!result
  $('replay').hidden=!mate
  $('undo').disabled=history.length===1
  const list=$('history')
  list.textContent=history.length===1?'White plays first':''
  for(let n=1;n<history.length;n+=2) {
    const reply=history[n+1]
    list.insertAdjacentHTML('beforeend','<div><small>'+((n+1)/2)+'.</small><span>'+notation(history[n].move)+'</span><span>'+(reply?notation(reply.move):'')+'</span></div>')
  }
  list.scrollTop=list.scrollHeight
}

function go(n) {
  index=Math.max(0,Math.min(n,history.length-1))
  worker?.terminate()
  render()
  const todo=[index,index-1].filter(i=>i>=0 && !history[i].lines && !history[i].result)
  if(!todo.length) return
  worker=new Worker('./analysis.js',{type:'module'})
  worker.onmessage=({data,target})=>{
    if(target!==worker || !reviewing || $('match').hidden) return
    history[data.index].lines=data.lines
    report()
    if(todo.every(i=>history[i].lines)) worker.terminate()
  }
  worker.onerror=()=>{$('lines').textContent='Analysis unavailable'}
  for(const i of todo) worker.postMessage({index:i,pos:history[i].pos})
}
on('first',()=>go(0))
on('prev',()=>go(index-1))
on('next',()=>go(index+1))
on('last',()=>go(history.length-1))
function report() {
  const {move,pos,lines,result,mate}=active(), before=history[index-1]
  const display=v=>{
    const whiteScore=pos.w?v:-v
    return (whiteScore>0?'+':whiteScore<0?'−':'')+(Math.abs(v)>29900?'M'+Math.ceil((30000-Math.abs(v))/2):(Math.abs(v)/100).toFixed(2))
  }
  $('ply').textContent=move?index+' / '+(history.length-1)+' · '+notation(move):'Starting position'
  $('grade').textContent='Analyzing…'
  if(!index) $('grade').textContent='Opening'
  else if(before.lines) {
    const label=grade(before.pos,before.lines,move)
    $('grade').textContent=label+(['Forced','Brilliant','Best'].includes(label)?'':' · Best was '+before.lines[0].move)
  }
  $('first').disabled=$('prev').disabled=!index
  $('last').disabled=$('next').disabled=index===history.length-1
  const score=mate?-30000:result?0:lines?.[0]?.score||0
  $('score').textContent=result || (lines?display(score):'…')
  $('bar').firstElementChild.style.width=(50+48*Math.tanh((pos.w?score:-score)/500))+'%'
  $('side').textContent=result?'GAME OVER':'TOP MOVES / '+(pos.w?'WHITE':'BLACK')
  $('lines').textContent=result?'':lines?'':'Analyzing…'
  if(!result && lines) lines.slice(0,3).forEach((l,i)=>{
    $('lines').insertAdjacentHTML('beforeend','<div><small>'+(i+1)+'</small><b>'+l.move+'</b><span>'+display(l.score)+'</span></div>')
  })
}

let timer,voices=[]
function reveal() {
  clearTimeout(timer)
  $('arena').classList.remove('running')
  for(const voice of voices) voice.stop()
  voices=[]
}
function finish() {
  reveal()
  page('finish')
  const {pos,move}=live()
  const direct=checker(pos,undefined,move.b)
  const attacker=pos.board[direct>=0?direct:checker(pos)]
  $('hero').replaceChildren(piece(attacker))
  $('king').replaceChildren()
  $('winner').textContent=pos.w?'BLACK WINS':'WHITE WINS'
  if(matchMedia('(prefers-reduced-motion: reduce)').matches) return
  $('arena').classList.add('running')
  for(let y=0;y<7;y++) for(let x=0;x<7;x++) {
    const bit=piece(pos.w?'K':'k')
    bit.style.clipPath='inset('+[y,6-x,6-y,x].map(n=>n*100/7+'%').join(' ')+')'
    bit.style.transformOrigin=((x+.5)*100/7)+'% '+((y+.5)*100/7)+'%'
    $('king').append(bit)
    const dx=(x-2)*28+Math.random()*60,dy=(y-5)*33
    bit.animate([{transform:'none'},{transform:'translate('+dx+'%,'+dy+'%) rotate(125deg)',opacity:1},
      {transform:'translate('+dx*1.8+'%,'+(dy+210)+'%) rotate(320deg)',opacity:0}],
      {delay:1270,duration:1100,fill:'forwards'})
  }
  timer=setTimeout(()=>$('arena').classList.remove('running'),2400)
  if(sound?.state==='running') {
    for(const [delay,freq,end] of [[0,42,130],[1.25,245,38],[1.3,1580,390],[2.4,115,55]]) {
      const osc=sound.createOscillator(),gain=sound.createGain(),t=sound.currentTime+delay
      osc.frequency.setValueAtTime(freq,t)
      osc.frequency.exponentialRampToValueAtTime(end,t+.38)
      gain.gain.setValueAtTime(freq>500?.045:.19,t)
      gain.gain.exponentialRampToValueAtTime(.001,t+.6)
      osc.connect(gain).connect(sound.destination)
      osc.start(t);osc.stop(t+.62);voices.push(osc)
    }
  }
}
on('skip',reveal)
on('again',finish)
on('replay',finish)
document.addEventListener('keydown',e=>{
  if(document.querySelector('dialog[open]')) return
  if(!$('home').hidden) {
    if(['ArrowDown','ArrowUp','w','s'].includes(e.key)) {
      e.preventDefault()
      menu[(choice+(['ArrowUp','w'].includes(e.key)?2:1))%3].focus()
    } else if(['Enter',' '].includes(e.key)) {e.preventDefault();menu[choice].click()}
  } else if(!$('finish').hidden) {
    if(e.key==='Escape') $('arena').classList.contains('running')?reveal():showBoard()
  } else if(e.key==='Escape') reviewing?showBoard():title()
  else if(reviewing && ['ArrowRight','ArrowLeft'].includes(e.key)) go(index+(e.key==='ArrowRight'?1:-1))
})
title()
