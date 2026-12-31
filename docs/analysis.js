import {after,legal,checker,insufficient,white,notation} from './rules.js'

const value=c=>({p:100,n:320,b:335,r:500,q:900}[c.toLowerCase()]||0)
function evaluate(p) {
  let score=0
  for(let i=0;i<64;i++) {
    const c=p.board[i]
    if(c==='.') continue
    const f=i%8,r=white(c)?i>>3:7-(i>>3)
    const center=14-Math.abs(2*f-7)-Math.abs(2*r-7)
    let v=value(c)
    switch(c.toLowerCase()) {
      case 'p': v+=2*(r*r+center); break
      case 'n': v+=5*center; break
      case 'b': v+=3*center; break
      case 'r': if(r===6) v+=20; break
      case 'k': v+=!r && (f===2 || f===6)?35:-2*center
    }
    score+=white(c)===p.w?v:-v
  }
  return score
}
function search(p,depth,alpha,beta) {
  if(insufficient(p)) return 0
  const check=checker(p)>=0
  const moves=legal(p)
  if(!moves.length) return check?depth-30000:0
  if(p.half>=150) return 0
  if(depth>=3) {
    const stand=evaluate(p)
    if(depth===5 || (!check && stand>=beta)) return stand
    if(!check) alpha=Math.max(alpha,stand)
  }
  for(const m of moves) {
    if(depth>=3 && !check && !m.promo && p.board[m.b]==='.' && m.b!==p.ep) continue
    const score=-search(after(p,m),depth+1,-beta,-alpha)
    if(score>=beta) return score
    alpha=Math.max(alpha,score)
  }
  return alpha
}
export function analyze(p) {
  return legal(p).map(m=>({move:notation(m),score:-search(after(p,m),1,-32000,32000)}))
    .sort((a,b)=>b.score-a.score)
}
export function grade(p,lines,m) {
  if(lines.length===1) return 'Forced'
  const best=lines[0].score, score=lines.find(l=>l.move===notation(m)).score,loss=best-score
  if(!loss) {
    if(score>=0 && score-lines[1].score>=100 && value(p.board[m.a])-value(p.board[m.b])>=300 &&
       legal(after(p,m)).some(reply=>reply.b===m.b)) return 'Brilliant'
    return 'Best'
  }
  if(best>29900 && score<=29900) return 'Missed mate'
  return loss>=200?'Blunder':loss>=100?'Mistake':loss>=50?'Inaccuracy':loss>=20?'Good':'Excellent'
}
if(typeof WorkerGlobalScope!=='undefined' && self instanceof WorkerGlobalScope)
  self.onmessage=({data})=>self.postMessage({index:data.index,lines:analyze(data.pos)})
