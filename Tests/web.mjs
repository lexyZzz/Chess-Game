import assert from 'node:assert/strict'
import {position,after,legal,notation,snapshot,checker,insufficient} from '../docs/rules.js'
import {analyze,grade} from '../docs/analysis.js'
const perft=(pos,d)=>d===1?legal(pos).length:legal(pos).reduce((n,m)=>n+perft(after(pos,m),d-1),0)
assert.equal(perft(position(),4),197281)
assert.equal(perft(position('r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1'),3),97862)
assert.equal(perft(position('8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1'),4),43238)
const play=(h,seq)=>{
  for(const s of seq.split(' ')) {
    const m=h.at(-1).moves.find(m=>notation(m)===s)
    assert.ok(m,s); h.push(snapshot(h,m))
  }
  return h.at(-1)
}
const h=[snapshot()]
assert.ok(play(h,'f2f3 e7e5 g2g4 d8h4').mate)
assert.equal(checker(h[4].pos),31)
assert.equal(grade(h[2].pos,analyze(h[2].pos),h[3].move),'Blunder')
assert.equal(analyze(h[3].pos)[0].move,'d8h4')
const sacrifice=position('5r1k/6pp/4Q2N/8/8/8/8/K7 w - - 0 1')
assert.equal(grade(sacrifice,analyze(sacrifice),legal(sacrifice).find(m=>notation(m)==='e6g8')),'Brilliant')
const repeat=[snapshot()],cycle='g1f3 g8f6 f3g1 f6g8'
play(repeat,cycle)
assert.equal(play(repeat,cycle).claim,'Draw by repetition')
play(repeat,cycle)
assert.equal(play(repeat,cycle).result,'Draw by repetition')
assert.equal(play([snapshot()],'e2e4 a7a6 e4e5 d7d5 e5d6').pos.board[35],'.')
const pawn=position('7k/P7/8/8/8/8/8/K7 w - - 0 1')
assert.equal(legal(pawn).filter(m=>m.promo).length,4)
assert.ok(insufficient(after(pawn,legal(pawn).find(m=>m.promo==='n'))))
console.log('Browser rules, move counts, draws and review checks passed.')
