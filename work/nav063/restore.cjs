const fs=require('fs'),assert=require('assert').strict
let rel='pc-port/user-data/关卡/自由猎杀·全球海域.mission.json',src=fs.readFileSync('work/lake063/before.json','utf8'),old=JSON.parse(src),curr=JSON.parse(fs.readFileSync(rel,'utf8'))
const restore=[1606,1607,1838,644],keep=new Set([...curr.Vessels.map(v=>v.Id),...restore])
let start=src.indexOf('[',src.indexOf('"Vessels"')),end=src.indexOf('\n  ]',start)+4
let arr=src.slice(start,end),entries=arr.split(/(?<=\}),\r?\n(?=    \{)/)
let out=src.slice(0,start)+entries.filter((_,i)=>keep.has(old.Vessels[i].Id)).join(arr.includes('\r\n')?',\r\n':',\n')+src.slice(end)
const next=JSON.parse(out)
assert.deepEqual({...next,Vessels:next.Vessels.filter(x=>!restore.includes(x.Id))},curr)
assert.equal(next.Vessels.length,3642)
fs.copyFileSync(rel,'work/nav063/before.json')
fs.writeFileSync(rel,out)
