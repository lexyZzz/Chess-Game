// Mirrors Position.cs. Index zero is a1, uppercase pieces are white.
export const square = i => 'abcdefgh'[i%8]+(1+(i>>3))
export const notation = m => square(m.a)+square(m.b)+m.promo
export const white = c => c >= 'A' && c <= 'Z'
const rays = [[1,0],[-1,0],[0,1],[0,-1],[1,1],[1,-1],[-1,1],[-1,-1]]
const jumps = [[2,1],[2,-1],[-2,1],[-2,-1],[1,2],[1,-2],[-1,2],[-1,-2]]
function step(i,x,y) {
  x+=i%8; y+=i>>3
  return x>=0 && x<8 && y>=0 && y<8 ? x+8*y : -1
}
export function position(fen='rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1') {
  const [rows,side,rights,target,half]=fen.split(' ')
  const board=rows.split('/').reverse().join('').replace(/[1-8]/g,n=>'.'.repeat(+n)).split('')
  const ep=target==='-' ? -1 : 'abcdefgh'.indexOf(target[0])+8*(target[1]-1)
  return {board,w:side==='w',rights: rights.replace('-',''),ep,half:+half}
}
export function checker({board,w},king=board.indexOf(w?'K':'k'),only=-1) {
  for(const [x,y] of jumps) {
    const j=step(king,x,y)
    if((only<0 || only===j) && board[j]===(w?'n':'N')) return j
  }
  for(const [x,y] of rays) {
    const first=step(king,x,y)
    for(let j=first;j>=0;j=step(j,x,y)) {
      const c=board[j]
      if(c==='.') continue
      if(white(c)===w || (only>=0 && j!==only)) break
      const p=c.toLowerCase()
      if(p==='q' || p===(x*y?'b':'r')) return j
      if(first===j && (p==='k' || (p==='p' && x && y===(w?1:-1)))) return j
      break
    }
  }
  return -1
}
const flags={0:'Q',7:'K',56:'q',63:'k'}
export function after(pos,{a,b,promo}) {
  const {w,ep}=pos, board=pos.board.slice(), p=board[a].toLowerCase()
  let rights=pos.rights, target=-1
  const half=p==='p' || board[b]!=='.' ? 0 : pos.half+1
  if(p==='p') {
    if(b===ep) board[b+(w?-8:8)]='.'
    if(Math.abs(b-a)===16) target=(a+b)/2
  }
  if(p==='k') {
    rights=rights.replace(w?/[KQ]/g:/[kq]/g,'')
    if(Math.abs(b-a)===2) {
      const rook=b>a?a+3:a-4
      board[(a+b)/2]=board[rook]; board[rook]='.'
    }
  }
  if(flags[a]) rights=rights.replace(flags[a],'')
  if(flags[b]) rights=rights.replace(flags[b],'')
  board[b]=promo ? (w?promo.toUpperCase():promo) : board[a]
  board[a]='.'
  return {board,w:!w,rights,ep:target,half}
}
export function legal(pos,firstOnly=false) {
  const {board,w,rights,ep}=pos, result=[]
  const own=i=>board[i]!=='.' && white(board[i])===w
  function add(a,b,promo='') {
    const m={a,b,promo}, next=after(pos,m)
    if(checker({board:next.board,w})<0) result.push(m)
  }
  for(let a=0;a<64;a++) {
    if(firstOnly && result.length) break
    if(!own(a)) continue
    const p=board[a].toLowerCase()
    if(p==='p') {
      const y=w?1:-1
      for(let x=-1;x<=1;x++) {
        const b=step(a,x,y)
        if(b<0 || own(b) || (x===0 ? board[b]!=='.' : board[b]==='.' && b!==ep)) continue
        if(b<8 || b>=56) for(const piece of 'qrbn') add(a,b,piece)
        else add(a,b)
        if(!x && (a>>3)===(w?1:6) && board[b+y*8]==='.') add(a,b+y*8)
      }
      continue
    }
    for(const [x,y] of p==='n'?jumps:rays) {
      if((p==='b' && !(x*y)) || (p==='r' && x*y)) continue
      for(let b=step(a,x,y);b>=0 && !own(b);b=step(b,x,y)) {
        add(a,b)
        if(p==='n' || p==='k' || board[b]!=='.') break
      }
    }
    if(p!=='k' || a!==(w?4:60) || checker(pos)>=0) continue
    for(const s of [1,-1]) {
      const flag=s===1?'K':'Q'
      if(!rights.includes(w?flag:flag.toLowerCase())) continue
      if(board[a+(s===1?3:-4)]!==(w?'R':'r')) continue
      if(board[a+s]!=='.' || board[a+2*s]!=='.' || (s<0 && board[a-3]!=='.')) continue
      if(checker(pos,a+s)<0) add(a,a+2*s)
    }
  }
  return result
}
export function insufficient({board}) {
  let knights=0,bishop=-1
  for(let i=0;i<64;i++) {
    const p=board[i].toLowerCase()
    if(p==='n') knights++
    if('qrp'.includes(p)) return false
    if(p==='b') {
      const color=(i+(i>>3))%2
      if(bishop>=0 && bishop!==color) return false
      bishop=color
    }
  }
  return !knights || (knights===1 && bishop<0)
}
export function snapshot(history=[],move=null) {
  const pos=move?after(history.at(-1).pos,move):position()
  const moves=legal(pos),check=checker(pos)>=0
  const ep=moves.some(m=>m.b===pos.ep && pos.board[m.a].toLowerCase()==='p')?pos.ep:-1
  const key=pos.board.join('')+pos.w+pos.rights+ep
  const repeats=1+history.filter(s=>s.key===key).length
  let result='',claim=''
  const mate=check && !moves.length
  if(!moves.length) result=mate?(pos.w?'Black':'White')+' wins by mate':'Draw by stalemate'
  else if(insufficient(pos)) result='Draw by material'
  else if(repeats>=5) result='Draw by repetition'
  else if(pos.half>=150) result='Draw by 75 moves'
  else if(repeats>=3) claim='Draw by repetition'
  else if(pos.half>=100) claim='Draw by 50 moves'
  return {pos,move,moves,check,key,mate,result,claim}
}
